/* Blazor owns targets and keyed discontinuities; this layer owns only translation.
   No prediction or packet buffer: interpolate toward the newest target over at most
   one 30 Hz interval, rather than restarting a fixed 50 ms layout transition. */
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
            this.sample = null;
            this.received = null;
            this.interval = 1000 / 60;
            this.frame = 0;
            this.size = { width: 0, height: 0 };
            this.resize = new ResizeObserver(entries => {
                const { width, height } = entries[0].contentRect;
                this.size.width = width; this.size.height = height;
                const now = performance.now();
                for (const marker of this.markers.values()) paint(marker, point(marker, now));
            });
            this.resize.observe(element);
            this.observer = new MutationObserver(records => {
                if (records.some(record => record.type === "childList" ||
                    record.attributeName === "data-radar-sample" || record.target.matches(".radar-player"))) this.update();
            });
            this.observer.observe(element, { subtree: true, childList: true, attributes: true,
                attributeFilter: ["data-radar-sample", "data-radar-x", "data-radar-y"] });
            this.update(true);
        }
        update(reset = false) {
            const now = performance.now();
            const sample = this.element.dataset.radarSample;
            let gap = 0;
            if (!sample || sample !== this.sample) {
                gap = this.received === null ? 0 : now - this.received;
                if (gap >= 4 && gap <= 100) this.interval = Math.min(maximumInterval, gap);
                this.received = now;
                this.sample = sample;
            }
            const snap = reset || document.hidden || reduced.matches || gap > 150;
            const present = new Set(this.element.querySelectorAll(".radar-player"));
            for (const element of present) {
                const target = { x: Number.parseFloat(element.dataset.radarX),
                    y: Number.parseFloat(element.dataset.radarY) };
                if (!Number.isFinite(target.x) || !Number.isFinite(target.y)) continue;
                let marker = this.markers.get(element);
                if (!marker) {
                    const layer = element;
                    marker = { layer, size: this.size, from: target, target, started: now, duration: 0 };
                    this.markers.set(element, marker);
                    paint(marker, target);
                } else if (snap || target.x !== marker.target.x || target.y !== marker.target.y) {
                    const current = point(marker, now);
                    marker.from = snap ? target : current;
                    marker.target = target;
                    marker.started = now;
                    marker.duration = snap ? 0 : this.interval;
                    if (snap) paint(marker, target);
                }
            }
            for (const element of this.markers.keys()) if (!present.has(element)) this.markers.delete(element);
            if (snap && this.frame) { cancelAnimationFrame(this.frame); this.frame = 0; }
            if (!this.frame && [...this.markers.values()].some(marker => !point(marker, now).done))
                this.frame = requestAnimationFrame(time => this.tick(time));
        }
        tick(now) {
            this.frame = 0;
            let moving = false;
            for (const marker of this.markers.values()) {
                const position = point(marker, now);
                paint(marker, position);
                moving ||= !position.done;
            }
            if (moving) this.frame = requestAnimationFrame(time => this.tick(time));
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
