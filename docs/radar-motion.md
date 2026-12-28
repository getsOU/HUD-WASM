# Radar player motion

Player coordinates remain the existing projected percentages with three decimal
places. `Radar.razor` publishes them as `data-radar-x` / `data-radar-y`, together
with the actual source frame identity on the radar. These attributes do not own
the marker's animation style or invalidate inherited position variables.

`radar-motion.js` translates the complete marker, including its upright digit,
with `translate3d()` and fractional pixel values. A `ResizeObserver` provides the
radar's untransformed content dimensions; no layout measurement runs per frame.
This also handles portrait layouts, resized browser sources and scaled parents.
The digit shapes are SVG paths extracted from the existing Arimo Bold font, with
its original advances and line metrics. This avoids browser font hinting, which
can still snap moving text on HiDPI Edge/WebView2 despite fractional transforms.
The numeral appearance, rotation, altitude scale, colors, shadows and marker
layering are retained. The outlines require no new runtime dependency. Regenerate
them with `python scripts/Generate-RadarDigits.py`; `--check` verifies the result.
The SVG terrain, projectile motion and radar effects keep their existing drawing.

Targets interpolate linearly from the current position on `requestAnimationFrame`.
The duration follows the latest actual source-frame interval and is capped at
33.3 ms, with a 16.7 ms initial duration. Identical targets and presentation clock
ticks do not restart a movement. There is no packet buffer or extrapolation; the
endpoint is exactly the newest supplied coordinate. At stable 30–60 Hz input,
the smoothing interval is shorter than the previous fixed 50 ms transition.
The frame loop stops when every marker reaches its target.

Existing marker keys still reset across source/session/map/round/freeze, timeline,
death and composite-map floor boundaries. World-space jumps larger than 256 units
cut only that player's trajectory. Forward source-time jumps exceeding receipt
time by more than one second reset cached positions and effects. Local delivery
gaps over 150 ms snap to the latest target. Hidden/resumed documents and reduced
motion snap immediately; removed radars disconnect observers and cancel callbacks.

Run `npm run test:radar-motion -- <published-package> <artifact-directory>`.
`HUD_TEST_BROWSER=firefox` and `HUD_TEST_BROWSER=edge` select other local engines.
The regression covers:

- Actual glyph pixels against the old layout positioning, including a running
  2×-density comparison against the original CSS transitions. This measures painted
  numerals rather than accepting fractional DOM rectangles as proof of smoothness.
- 30/60/100 Hz source updates against 30/60/120/144 Hz deterministic display clocks,
  monotonic diagonal movement, bounded smoothing and no overshoot.
- Exact endpoints, replacement/respawn, delivery gaps, resize and ancestor scaling,
  reduced motion, hidden/resumed output and idle/disposal cleanup.

Native projection tests also verify teleport, demo-seek, deathmatch-respawn and
floor cuts. Browser engine tests do not instrument a running OBS or sOU WebView2
host; the same packaged local assets run in those sources.
