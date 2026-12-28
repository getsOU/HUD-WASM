# 0.5.3

- Add Live Hochkant at views/live-portrait for 1080x1920 output, with a transparent 1080x930 game window at X 0 / Y 205. Run it alongside the normal 16:9 output using the same SDK data and panel controls.
- Keep the portrait matchbar readable on phones, float a centered observer over the lower game area, and center a large translucent MVP banner over the game. Preserve authorized player cameras and the existing MVP expiry.
- Extend portrait player cards to the canvas edges with internal safety padding, clear row spacing and inward-facing team headings. Retain the original two-row content, use translucent backgrounds around a large central radar, and stack kit/bomb and armor/helmet icons beneath observer digits.
- Place competition and rotating sponsor logos above the portrait killfeed inside the game window. Increase their default dimensions by 40%, retain rotation and sizing controls, and move the feed up when branding is absent.
- Show the portrait map series above the radar with scores, picks and current-map highlighting. Animate it out during live rounds while keeping its space reserved; restore it in freeze, pauses and round breaks. Support up to nine maps without hiding cells.
- Smooth radar player movement with fractional translate3d positions and adaptive animation-frame interpolation capped at 33.3 ms, without prediction or an extra packet buffer. Render the original Arimo Bold numeral contours as local SVG paths to eliminate font-hinting steps.
- Preserve radar rotation, altitude scaling, colors and effects. Cut old trajectories on teleports, respawns, floor changes and demo seeks; handle resized, scaled, hidden and resumed outputs, respect reduced motion and stop idle animation work.
- Refresh the waiting display when game data disappears while prepared match metadata remains available.
- Add regression coverage for actual painted glyphs, HiDPI motion, source/display-rate combinations, portrait layouts, camera alignment, missing data and interrupted animations. Verify Chromium, Edge and Firefox behavior and retain the official release workflow gates.
- Update the build SDK to 10.0.405 and bundled .NET and Blazor packages to 10.0.16, including the security fix for Microsoft.Extensions.Validation (CVE-2026-136568).
