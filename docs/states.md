# Matchbar and killfeed layout checks

- Components: the packaged live `Scoreboard` and `Killfeed`, using the actual SDK fixture transport, bundled fonts and production SCSS.
- Verified states: either/both logos missing, both logos present, failed logo loading, long unbroken team names, hidden series markers, normal/long/empty killfeed content, and multiple weapon/kill modifiers.
- Supported sizes checked: 1920 × 1080 and 1280 × 720. A separate 320 px mobile layout is outside this fixed 16:9 broadcast HUD's scope.
- Changes: keep names on at most two lines beside the series markers; preserve score/timer columns; enlarge killfeed text and symbols from 0.65em to 0.95em with wider row spacing.
- Visual approval: pending user review of the rendered preview. No unresolved layout failures in the tested states.
- Reproduce: `node tests/browser/matchbar-killfeed.mjs <published-package> <artifact-directory>`. Set `HUD_TEST_BROWSER=firefox` for Firefox; optional `--before` uses `<artifact-directory>/before.css` for comparison screenshots.
