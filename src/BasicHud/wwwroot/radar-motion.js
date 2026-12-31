/* Blazor owns targets and keyed discontinuities. One display clock translates
   active markers toward the newest sample without buffering or prediction. */
(() => {
    "use strict";
    const instances = new Map();
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    const maximumInterval = 1000 / 30;

    function point(marker, now) {
        const progress = marker.duration ? Math.max(0, Math.min(1, (now - marker.started) / marker.duration)) : 1;
        return { x: marker.from.x + (marker.target.x - marker.from.x) * progress,
            y: marker.from.y + (marker.target.y - marker.from.y) * progress, done: progress === 1 };
    }
    function paint(marker, position) {
        if (marker.svg) {
            // SVG transforms use the radar's 100 x 100 user space, even when scaled.
            marker.layer.style.transform = `translate3d(${position.x}px,${position.y}px,0)`;
            return;
        }
        if (!marker.size.width || !marker.size.height) return;
        // Resolve percentages once against the untransformed content box. Direct
        // pixel transforms avoid re-rasterizing container-relative text on HiDPI.
        marker.layer.style.transform = `translate3d(${position.x * marker.size.width / 100}px,${position.y * marker.size.height / 100}px,0)`;
        marker.layer.style.visibility = "visible";
    }

    class RadarMotion {
        constructor(element) {
            this.element = element;
            this.markers = new Map();
            this.moving = new Set();
            this.sample = null;
            this.received = null;
            this.interval = 1000 / 60;
            this.frame = 0;
            this.size = { width: 0, height: 0 };
            this.resize = new ResizeObserver(entries => {
                const { width, height } = entries[0].contentRect;
                this.size.width = width; this.size.height = height;
                const now = performance.now();
                for (const marker of this.markers.values()) if (!marker.svg) paint(marker, point(marker, now));
            });
            this.resize.observe(element);
            this.observer = new MutationObserver(records => this.update(false, records));
            this.observer.observe(element, { subtree: true, childList: true, attributes: true,
                attributeFilter: ["data-radar-sample", "data-radar-x", "data-radar-y"] });
            this.update(true);
        }
        update(reset, records = []) {
            const now = performance.now();
            const sample = this.element.dataset.radarSample;
            let gap = 0;
            if (!sample || sample !== this.sample) {
                gap = this.received === null ? 0 : now - this.received;
                if (gap >= 4 && gap <= 100) this.interval = Math.min(maximumInterval, gap);
                this.received = now;
                this.sample = sample;
            }
            const immediate = reset || document.hidden || reduced.matches;
            const dirty = new Set();
            if (immediate || gap > 150 || records.some(record => record.type === "childList")) {
                for (const layer of this.element.querySelectorAll(".radar-player, .radar-marker[data-radar-x]")) dirty.add(layer);
                for (const [layer, marker] of this.markers) {
                    if (dirty.has(layer)) continue;
                    this.moving.delete(marker);
                    this.markers.delete(layer);
                }
            } else {
                for (const { target } of records) if (target !== this.element) dirty.add(target);
            }
            for (const element of dirty) {
                const target = { x: Number.parseFloat(element.dataset.radarX),
                    y: Number.parseFloat(element.dataset.radarY) };
                if (!Number.isFinite(target.x) || !Number.isFinite(target.y)) continue;
                let marker = this.markers.get(element);
                if (!marker) {
                    marker = { layer: element, svg: element instanceof SVGElement, size: this.size,
                        from: target, target, started: now, duration: 0 };
                    this.markers.set(element, marker);
                    paint(marker, target);
                    continue;
                }
                // Player samples and GSI object positions can arrive independently.
                // A repeated snapshot must never restart an in-progress throw.
                const snap = immediate || (!marker.svg && gap > 150);
                if (!snap && target.x === marker.target.x && target.y === marker.target.y) continue;
                const elapsed = now - marker.started;
                const duration = marker.svg ? elapsed : this.interval;
                const dx = target.x - marker.target.x, dy = target.y - marker.target.y;
                // Preserve the last confirmed corner on a sharp ricochet, even
                // when the new sample arrived before the previous segment ended.
                const corner = marker.svg && marker.duration && dx * marker.dx + dy * marker.dy <= 0;
                marker.from = corner ? marker.target : point(marker, now);
                marker.dx = dx;
                marker.dy = dy;
                marker.target = target;
                marker.started = now;
                marker.duration = snap || (marker.svg && elapsed > 150) ? 0 : duration;
                if (marker.duration) this.moving.add(marker);
                else {
                    this.moving.delete(marker);
                    paint(marker, target);
                }
            }
            if (!this.moving.size && this.frame) { cancelAnimationFrame(this.frame); this.frame = 0; }
            if (this.moving.size && !this.frame) this.frame = requestAnimationFrame(time => this.tick(time));
        }
        tick(now) {
            this.frame = 0;
            for (const marker of this.moving) {
                const position = point(marker, now);
                paint(marker, position);
                if (position.done) this.moving.delete(marker);
            }
            if (this.moving.size) this.frame = requestAnimationFrame(time => this.tick(time));
        }
        reset() {
            this.received = null;
            this.update(true);
        }
        dispose() {
            this.observer.disconnect();
            this.resize.disconnect();
            if (this.frame) cancelAnimationFrame(this.frame);
            this.markers.clear();
            this.moving.clear();
        }
    }
    function reconcile() {
        for (const [element, instance] of instances) {
            if (!element.isConnected) { instance.dispose(); instances.delete(element); }
        }
        for (const element of document.querySelectorAll(".radar-widget")) {
            if (!instances.has(element)) instances.set(element, new RadarMotion(element));
        }
    }
    function containsRadar(node) {
        return node.nodeType === 1 && (node.matches(".radar-widget") || node.querySelector(".radar-widget"));
    }
    new MutationObserver(records => {
        if (records.some(record => [...record.addedNodes, ...record.removedNodes].some(containsRadar))) reconcile();
    }).observe(document.body, { childList: true, subtree: true });
    const reset = () => { for (const instance of instances.values()) instance.reset(); };
    reduced.addEventListener("change", reset);
    document.addEventListener("visibilitychange", reset);
    reconcile();
})();
