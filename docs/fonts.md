# Bundled HUD fonts

All live, presentation, recording, radar and startup/error text uses package-local static TrueType faces. There is no `local()` lookup, font CDN, operating-system family name, variable font or artificial condensed-width axis. Form controls inherit the HUD font. Three frequently used faces are preloaded relative to the package base URL. `font-display: block` avoids briefly displaying a different system font during the initial load; synthetic bold/italic is disabled.

| Previous role | Bundled family | Weights |
| --- | --- | --- |
| Bahnschrift Condensed: cards and broadcast views | Barlow Condensed | 400, 500, 600, 700, 800, 900 |
| Segoe UI: general HUD text and status labels | Barlow | 400, 500, 600, 700, 800, 900 |
| Impact: scores and textual branding fallback | Anton | 400 |
| Arial: radar numbers and annotations | Arimo | 400, 700 |

Barlow Condensed is a narrow replacement, not a redistribution of Microsoft's Bahnschrift. The static files avoid installed-instance and variable-width matching differences between browsers. Browser antialiasing and subpixel rounding can still differ. Characters absent from the bundled fonts may require the browser's last-resort glyph fallback; these Latin-oriented fonts do not provide universal Unicode coverage. Logos, portraits and external playercam documents are images/independent documents, not HUD typography.

All four families are distributed unmodified under SIL OFL-1.1. Complete copyright/license texts and a pinned URL/SHA256 inventory are included in every package under `LICENSES/`. Files reside in `wwwroot/assets/fonts/`. Upstream sources are [Google Fonts](https://github.com/google/fonts) and [Arimo](https://github.com/googlefonts/arimo). No Windows font binaries are copied.

## Local test build, 2026-11-19

- Test package: `artifacts/fonts-local-2026-11-19/sou-basic-wasm-playercam-test-0.4.60-fonts-1.souhud`; retained local visibility SDK `0.3.0-preview.10-visibility.1` and its required paired host `0.3.47-hud-visibility-local`.
- Normal build gates: locked dependency restore, generated icon/style checks, .NET whitespace verification, 544 .NET checks, actual Release WASM publish, runtime SDK stamp check, pack and validation with the matching SDK tool.
- `tests/browser/fonts.mjs <unpacked-package>` checks all 15 hashes, confirms absence of variable-font tables and system-family CSS references, loads each packaged face in isolated Edge and stock Firefox, and compares a long mixed-case/name/number/diacritic sample. Edge's platform-font inspection confirms custom fonts, not installed faces. Both browsers request the files from the package origin. Allowed rounding difference is under 0.5 CSS pixel over the entire sample at 24px.
- `tests/browser/layout.mjs <package>` covers live plus all 15 subviews at 1920×1080, 1280×720, 2560×1440, 3840×2160, 1024×768, 2560×1080, 390×844 and 960×300. Recording and camera-roster browser tests additionally exercise their existing synthetic scenarios and scaling.
- Evidence and screenshots are retained under the `artifacts/fonts-browser-*`, `artifacts/views-layout-*`, `artifacts/recording-push-browser-*` and `artifacts/camera-rosters-browser-*` directories from this run. Package-local verification records the exact evidence directories.
- No actual OBS/CEF, native desktop, CS2 or physical camera acceptance was performed. The installed OBS CEF is Chromium 127; ordinary static TrueType faces avoid the variable-font dependency, but this is not a substitute for checking the package in OBS. No user application was started/stopped. No installation or publication took place.

Run the browser font check with `npm run test:fonts -- <unpacked-package>`. Set `PLAYWRIGHT_CHROMIUM_EXECUTABLE` to the installed Edge executable and put the pinned .NET SDK on PATH. Firefox uses its own temporary headless profile; user profiles are not touched.
