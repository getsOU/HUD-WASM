# sOU Default HUD · Blazor WebAssembly

The HUD uses one local Lucide/custom-outline icon system across live player/observer cards, killfeed, round history, inventory and presentation cards. Six utility outlines and separate round/magazine symbols follow the same design. Original firearm/knife silhouettes stay white; C4 shares the matchbar bomb outline; dynamic radar artwork remains unchanged. See the [complete mapping and design rules](docs/icon-system.md).

All HUD typography is self-hosted: static **Barlow Condensed** replaces Bahnschrift Condensed, **Barlow** replaces Segoe UI, **Anton** replaces Impact, and **Arimo** supplies the Arial-compatible radar role. No installed fonts, variable-font axes or remote font services are used. OFL-1.1 licenses and pinned source/hash records ship in `LICENSES/`; see [font integration and verification](docs/fonts.md). Browser rasterization can still differ slightly.

The observer strip shows the name and armor/HP above, with kills/deaths, a larger bounded white weapon and ammunition on the existing lower row. Weapon and ammo form a close group on the right, with more space to kills/deaths; loaded rounds have a cartridge icon and reserve has a magazine icon. Unknown ammunition fields are omitted individually; a real zero stays visible. Known armor is a white Kevlar/helmet icon immediately left of numeric HP, with no health icon or armor amount. All numbers remain white.

Maintainers: [configure automatic sOU Creator uploads](docs/sou-upload.md).
Only the `SOU_CREATOR_API_KEY` repository secret is needed. Future published tags
upload automatically; the manual **Upload release to sOU** workflow also accepts
existing release tags without rebuilding their immutable packages. sOU publishes approved uploads. Other uploads appear in the review queue.

A public C#/Blazor WebAssembly reference project for a complete CS2 broadcast: live HUD, prematch, real lineups, map veto, break, results, statistics and player spotlight. Modular components consume the published **SOU.Hud.Sdk**, **SOU.Hud.Sdk.Blazor** and **SOU.Live.Contracts** NuGet packages `0.3.1` from nuget.org; no private application source is required.

The working source targets **HUD API v3** with [sOU Desktop 0.4.0 or newer](https://www.getsou.app/docs/hud-api#sdk-v3-runtime). The native CS2 color profile requires Desktop 0.4.8.10 or newer. Historical releases through 0.4.18 remain API v2.

The current source imports 81 weapon, grenade, status and killfeed SVGs from [JohnTimmermann/OpenHud-React-Hud](https://github.com/JohnTimmermann/OpenHud-React-Hud/tree/b2c1cedc4f03e0a1df86c9be6f9794ce0a7f8cc0). Dedicated skull and burning symbols replace the previous status art. Symbols absent from that reference retain their existing local assets; radar artwork is unchanged. Artwork remains unchanged, with newly measured optical sizing; Flashbang adds a missing SVG namespace for standalone browser loading. See [source and license details](LICENSES/OPENHUD-ICONS.md). These changes ship in 0.4.11; previous release packages remain unchanged.

Unavailable player portraits now use local CS2 agent placeholders: a distinct agent for every observer digit 0–9 on each side, with CT-only and T-only selections. Supplied portraits take priority, including newly arriving images; failed portraits also fall back. Side changes update the agent. Unknown sides or missing/invalid observer slots keep the existing final fallback. These are decorative placeholders, not claims about equipped agents. See [image sources and rights](LICENSES/AGENT-PORTRAITS.md). In Debug preview, append `&portraits=missing` to exercise them, for example `?preview=live&portraits=missing` or `?preview=swapped&portraits=missing`.

The equivalent [React implementation](https://github.com/getsOU/HUD-React) uses the same public contracts and panel. From version 0.4.0 the HUD is GPL-3.0-only and retains the original Boltobserv radar fallback maps, metadata, marker shapes and utility artwork with their notices and source archive. The public sOU SDK remains MIT. Valve game artwork retains its separate copyright notices; no ownership or unrestricted artwork license is claimed.

![Packaged HUD with calibrated map radar, local icons and compact edge displays over a CS2 reference scene](docs/preview.png)

The screenshot shows the actual packaged renderer with synthetic HUD data in an isolated local host over an unmodified [official CS2 reference screenshot from Steam](https://store.steampowered.com/app/730/CounterStrike_2/). The Valve game image is only the test backdrop and is not included in the HUD. This is a browser preview, not a native CS2/OBS capture.

## Install and use

The installed HUD is named **sOU Default HUD**; its stable package ID remains `sou-basic-wasm`.

1. Download `sou-basic-wasm-0.5.7.souhud` and its SHA-256 file from [Releases](https://github.com/getsOU/HUD-WASM/releases).
2. In the [sOU desktop app](https://www.getsou.app/get-sou), choose **HUDs → Paket importieren**, select the package and install it.
3. Select the HUD and **Ansicht**, then copy the address for an OBS Browser Source or open the CS2 output. Use **1920 × 1080** and a transparent browser background. Use sOU's actual address rather than guessing the local port.
4. Open its **Panel** and save/apply any captions, scene choices, references or images. All Hide checkboxes are unchecked by default: components stay enabled unless explicitly hidden.
5. Supply CS2/HLAE data through sOU's normal setup. Optional data can remain absent; the HUD does not create missing players, game events or statistics.

Under **Branding → Broadcast logo**, select an image to replace the sOU wordmark at the top center of the scoreboard and set the broadcast logo in presentation views. Custom logos keep their original colors and fit inside the existing heading. Clear the image to restore the white sOU wordmark; failed images also fall back to it.

In the live HUD, the active competition's logo and sponsors appear above the killfeed on the right. The competition logo stays fixed; sponsor logos rotate individually every ten seconds by default with a short fade-in. Set **Branding → Sponsorenrotation** to the desired whole seconds per logo; blank or invalid values use ten seconds. Duration changes apply immediately and keep the current logo. **Branding → Additional sponsors** adds images to the same rotation; duplicate image references appear once. **Hide sponsors** hides only the sponsors, retaining the competition logo. This area stays available when the observer card is hidden, and images are no longer repeated below the observer card.

The competition logo anchors the right edge, with the rotating sponsor directly to its left. **Branding → Höhe Wettbewerbslogo** and **Höhe Sponsoren** independently set each image's height to 0–100% of the available branding height; its width follows the actual image aspect ratio, without a fixed-width slot. Sponsor changes resize the row while the competition logo stays right-aligned. The default is 100%; decimal points/commas and a percent suffix are accepted. A value of 0% reduces that image to zero size.

Prematch and break countdowns use the explicitly delayed match start when supplied, otherwise the regular planned start. A delayed schedule is labeled **DELAYED START**, shows the effective time and retains the original time when known. Clearing the delay restores the regular schedule. Both missing times remain unknown; the entire start block disappears when its effective time is reached and returns if a new future start is supplied. All dates use the browser/OBS local timezone, including daylight saving time, without a visible timezone suffix. Countdowns use the SDK synchronized clock. Delayed-start data requires sOU Desktop 0.3.38 or newer; older senders retain the regular-start fallback. Debug examples: `?preview=prematch&delayed=1` and `?preview=break&delayed=1`.

Live playercards show positive SDK-provided round kills as a vertical icon stack outside the card: toward the HUD center in the side layout and above each card in the horizontal layout. Counts remain after death and disappear during freeze/warmup or when the source resets. Confirmed increases briefly pop in, respecting reduced motion; initial/unknown counts do not invent a kill animation. The observer card stays unchanged.

The round MVP card sits below the matchbar at the same width, with the same proportional gap as the vertical player cards (12 px at 1920 px HUD width). Both areas have no outside border and use the same neutral HUD-blue background. There is no separate round-winner banner. The card appears only after an unambiguous MVP-counter increase has been observed and displays the completed round's kills and damage. Bundled Motion reveals it over 420 ms, with slightly staggered portrait/text movement and matching round-history motion. After eight seconds, including during pauses and after match end, it starts a 260 ms exit; the next freeze triggers that exit earlier. Repeated updates do not extend the display or reopen it during freeze. Reduced-motion preferences skip the movement. Live play, lost data continuity or changed session/map/match clear it immediately. Initial/stale/disconnected data and ambiguous counter jumps do not create an award; unavailable round statistics remain `—`.

Version **0.5.7** uses protocol v3. Select the new version and reopen your outputs after installing. The main scene and sixteen subviews include **Roster left** and **Roster right**.

The additional **Live Hochkant** view uses a dedicated **1080 × 1920** composition around a transparent **1080 × 930** game window at **X 0 / Y 205**. The killfeed overlays the upper right of the game; a large MVP banner overlays its center when awarded. A compact observer floats centered over the lower game area. The lower HUD starts directly beneath the game, with complete player-card blocks vertically centered on the left/right around a central radar. Translucent card backgrounds keep the map visible underneath. The map series sits above the radar and animates out during live rounds while keeping its space reserved; competition and rotating sponsor logos overlay the upper-right game area above the killfeed. Its fixed subview runs alongside the normal live output; see [OBS setup](docs/views.md#live-hochkant).

**CS2 colors.** Activate the native overlay through **Über CS2 anzeigen** on sOU Desktop 0.4.8.10 or newer. The [gameColors profile](https://www.getsou.app/docs/hud-paketformat#game-colors) in `hud.json` uses CT blue (`#B6DEF5`) and T gold (`#EEE1A0`) for X-Ray, smoke, trails, names, arrows, utility and voice. Weapons, C4 and kits are white. Money and active defuses are green. In-game health labels are red through 25 HP, orange from 26 to 50 and white above 50. Browser and OBS previews alone cannot change CS2 colors.

[Changelog](CHANGELOG.md) · [Eight output views](docs/views.md) · [All panel fields](docs/panel.md) · [Feature/source matrix and limits](docs/features.md) · [Public author guide](https://www.getsou.app/docs/hud-entwicklung)

## What's implemented

- A single clear match header: real current-side team names/logos, large round scores, actual source timer and central round/state label. NYXIA-style heading with tournament/season on the left, the panel-selected broadcast logo (white sOU fallback) in the center and the competition section path/round on the right; saved caption text remains the fallback without competition data. Series-win marks stay attached to their actual teams.
- Compact mirrored live roster cards with observer digits, central optional portraits, HP/armor, real weapon silhouettes, utility/equipment/status icons, money and K/D/A. The complete inventory, round damage/kills and recorded metrics remain in presentation/statistics views.
- Actual observed player with active/reloading weapon, firearm ammunition and utility icons. Dead players show no stale current weapons or inventory; an alive player without an active weapon has an empty weapon area. In the observer, holstered equipment is never substituted for an active weapon. Roster rows instead show carried primary firearm, otherwise pistol, otherwise knife, independently of held state. A genuinely supplied unknown active weapon keeps its own fallback. No grenade ammo fractions are invented.
- Complete-or-unknown per-side economy, alive/kit/utility/timeouts/loss-streak detail in statistics; numbered recent round results appear only during freeze, pause, timeout or intermission. The statistics view retains the complete supplied history.
- A neutral HUD-blue round MVP card below the matchbar, driven by observed MVP-counter increases and source round statistics. Each award expires after eight seconds, including during pauses and after match end; the next freeze ends its display earlier.
- Competition branding and rotating sponsor images above the killfeed, with panel controls for rotation duration and independent proportional logo sizes.
- Real HLAE killfeed, keyed by connection/epoch/event ID, with all supplied modifier flags and the same sOU-provided profile names as the player cards. Existing entries update after profile-name changes; unmatched participants retain event names. No kills inferred from health changes.
- All thirteen [setpos.gg minimaps](https://github.com/setposgg/cs2-minimaps), adapted to the established flat radar style as fifteen plain SVG drawings and two shared-canvas radars. Train uses one full-size drawing. Nuke and Vertigo show both floors on a common X axis. Source calibration and geometry stay intact; both floors stay visible together, and each player/effect and site label is placed on its own floor independently of the observer. Existing direction, height scaling, observer digits, bomb/flash/death indicators, utility effects and smooth marker movement remain. Custom calibration and calibrated legacy load-error fallbacks are retained. See [map source, credit and regeneration](docs/radar-maps.md).
- Ordered compact map-series cells below the radar, explicit stored results, exact current-map highlighting and side-aligned series wins. Full maps/veto/results and competition details remain in their presentation views. An unrelated source map never claims a configured current series slot.
- Real prematch rosters and local profile pictures from optional, strictly match-bound local browser metadata; absent metadata does not break live output.
- Full statistics, explicit player/team/match spotlight references, broadcast/sponsor images, ticker, manual replay/status text and deduplicated lower-third actions.

Missing values remain `—`. Team A is never assumed CT. Unknown health is not treated as death. The observed card never substitutes the local/menu player. No invented MVP, clutch, overtime, score, map geometry, player photo, win probability or source event is supplied. The [matrix](docs/features.md) identifies each real source and limitation.

The live composition targets a 1920×1080 canvas and scales proportionally in smaller or wider windows. The matchbar and MVP occupy the upper center, radar the upper left, and competition/sponsor branding the space above the killfeed on the right. Rosters use the default side layout or the panel's horizontal layout; the observer remains centered at the bottom. Missing live logos are omitted, and missing player portraits use a side/slot agent when those values are known.

Version **0.4.31** adds six [recording and economy showcase views](docs/recording-showcase.md), as passive 16:9 broadcast graphics, configured exclusively through six dedicated panel sections, with portable SDK fixtures and explicit data/evidence coverage.

## Player cameras

The live observer card can show the observed player’s camera. For a team view, select **Roster left** or **Roster right** on the sOU panel. Manage sources and camera delay on the broadcast PC. The two roster views show the player photo or a bundled agent portrait while a feed is unavailable. See [Playercams in sOU](https://www.getsou.app/docs/playercams?ui_lang=en).

## Build, test and package

Install **.NET SDK 10.0.405**, **Node.js 22+** and **PowerShell 7**. The application targets **.NET 10.0.16**. The build uses the public sOU SDK and HUD tool 0.3.1 from nuget.org. Project-local NuGet packages and the tool are cached under `artifacts/`. The checked-in lock files pin the package contents.

```powershell
pwsh ./scripts/Build.ps1
```

The script restores pinned Sass dependencies, checks the compiled stylesheet against its SCSS sources, performs locked NuGet restore, restores the project-local public `SOU.Hud.Tool`, verifies formatting, runs focused model/lifecycle/metadata/region-selection tests and actual Razor image-error event checks, publishes Release WASM, packs and validates the HUD and writes a checksum:

```text
artifacts/sou-basic-wasm-0.5.7.souhud
artifacts/sou-basic-wasm-0.5.7.souhud.sha256
```

Existing output directories/packages are never overwritten. Repeat in a fresh directory:

```powershell
pwsh ./scripts/Build.ps1 -OutputDirectory artifacts/check-2
```

Run only focused checks:

```powershell
dotnet restore tests/BasicHud.Tests --configfile NuGet.Config --locked-mode
dotnet run --project tests/BasicHud.Tests -c Release --no-restore
```

Tests read the actual manifest/panel schema and exercise initial host false values, caption-only save, explicit Hide toggles, missing data, side mapping, scene routes, source totals, metadata matching/size/cancellation/session races, fixed Valve and original Bolt Dust2 projection, object-specific Nuke/Vertigo split boundaries, original asset hashes, header/history state rendering and bounded catalog loading, radar freshness/deaths/resets, actual Razor image-error dispatch, compact image omission, actual dead/stale-inventory and unarmed/holstered/unknown-weapon rendering, safe one-pass source-name decoding, grenade counts, killfeed identity/lifetime, equal-revision reference refreshes, action deduplication and subscription disposal. Release builds omit debug symbols and all preview fixtures. Optional native WASM AOT/`wasm-tools` optimization is not required.

## Isolated Debug preview

```powershell
dotnet restore src/BasicHud --configfile NuGet.Config --locked-mode
dotnet run --project src/BasicHud --urls http://127.0.0.1:5178
```

Open <http://127.0.0.1:5178/?preview=live>. Scene previews: `prematch`, `lineups`, `veto`, `break`, `postmatch`, `statistics`, `spotlight`. Additional cases: `waiting`, `stale`, `swapped`, `missing`, `bomb`, `overview`, `production` (lower-third action). Fixtures include source weapons/stats, real-shaped metadata, local original synthetic SVG art, radar/grenades/kills, maps/veto, competition/sponsors and panel references.

Open <http://127.0.0.1:5178/?preview=mvp&portraits=missing> to replay the MVP animation continuously. A CT award exits when freeze starts; a T award reaches its eight-second deadline. Each cycle supplies a live baseline and real-shaped MVP-counter increments, so the preview exercises the actual component rather than a static imitation. Keep the development server running while using these URLs.

Preview activation requires **Debug compilation**, **loopback hostname** and an **explicit recognized query**. The output does not display a connection-status or preview badge. It is a read-only browser feed; it neither connects to nor injects fixtures into an actual cast/GSI host. Release excludes the preview classes and synthetic asset. Opening a normal development URL does not supply the installed sOU package identity/session. For actual subview routing/base/CSP testing, import the built Release package into an isolated sOU-compatible test host or the real desktop app; the development server does not replace that integration check.

## Code structure

The offline radar authoring workflow lives in the separate [sOU CS2 Radar Generator](https://github.com/getsOU/sOU-CS2-Radar-Generator) repository.

Production uses one SDK-owned v3 session through `AddSouHud` and `SouHudHost`. `SelectedHudRegion` subscribes to explicit dependencies with the SDK's `Observe` API. Radar positions, individual player cards, the observer, score/header, round history, map series, killfeed, sponsors and production controls have separate selections. A pose update does not invalidate player cards or the scoreboard; ammunition updates affect its card and, when relevant, the observer. Roster children are keyed by the actual opaque SDK roster keys.

The Display panel's **Playercards horizontal** checkbox provides an alternative live composition: five compact cards per team along the bottom, with the observed-player card in the center. It preserves team colors, portrait/agent fallback, condition animations, health and active-player highlighting. Unchecked or missing keeps the original vertical layout; switching only changes layout styles and preserves the player-card elements.

The existing Razor components use a compatibility snapshot only after their area's selection changes. Selection comparison itself does not materialize a full snapshot. This retains the established design; it is not a claim that every component has been rewritten against raw v3 player parts. Presentation views select statistics and references while ignoring pose/provider-timestamp changes. Only visible timed areas subscribe to the SDK's shared synchronized clock; production has no global 50 ms rerender loop. The synthetic `PreviewSession`, `IPreviewFeed` and preview connection states live in `BasicHud/Development` and are excluded from Release compilation. Production session ownership remains entirely with the SDK.

Presentation logic now lives in the main project under `Presentation/`, in the `BasicHud.Presentation` namespace. There is no separate Core project or assembly. The native test runner links these same production source files and Razor components directly, so it can exercise the implementation without running the browser/WASM application. Preview lifecycle tests explicitly link their Debug-only implementation separately.

Styles are authored in `src/BasicHud/Styles/`: `base/`, `components/`, `live/`, `views/`, shared `_tokens.scss`, and generated icon geometry in `generated/`. The ordered `hud.scss` entry preserves the existing cascade and compiles into one browser stylesheet, `wwwroot/hud.css`. Do not edit that generated file directly.

```powershell
npm ci --ignore-scripts
npm run styles:build
npm run styles:watch
npm run styles:format
```

After changing icon measurements, run `./scripts/Generate-IconLayout.ps1` followed by `npm run styles:build`. `npm run styles:check` is part of the normal build and CI.

To exercise the production v3 runtime with synthetic data, publish first and use the official SDK host:

```powershell
dotnet publish src/BasicHud -c Release -o artifacts/v3-preview/package
dotnet tool run sou-hud -- dev artifacts/v3-preview/package
```

The SDK preview provides panel, actions, options, declared views and reconnect controls on an isolated loopback port. It requires neither CS2 nor a running sOU instance and does not modify installed HUDs.

Browser regressions use the same official simulator and controlled fixtures:

```powershell
npx playwright install chromium
npm run test:browser -- artifacts/v3-preview/package
```

These checks cover isolated pose/ammunition/health updates, typed options, panel visibility, all declared views, actions, reconnect clearing, and a single v3 connection without options polling. CI runs them against the published Release output.

```text
src/BasicHud/Presentation/ snapshot/panel presentation, scene selection, metadata binding,
                          totals, radar projection, event identity, region selectors and clock display
src/BasicHud/Components/  reusable scoreboard/player/inventory/radar/series/branding layers
src/BasicHud/Views/       seven presentation scenes; main live composition is in App.razor
src/BasicHud/HudOptions.cs immutable, source-generated v3 profile/display options
src/BasicHud/V3*.razor    production session resources and selected view composition
src/BasicHud/Styles/      ordered SCSS modules and generated icon geometry
src/BasicHud/RadarCatalogLoader.cs bounded generated local Bolt/Valve catalog readers
src/BasicHud/Development/ Debug-only synthetic feeds and PreviewSession; excluded from Release
src/BasicHud/wwwroot/     local CSS, installed entry point, common panel schema
                          assets/boltobserv contains original upstream radar content;
                          assets/radar and assets/weapons retain Valve fallback artwork
                          (cast-media/preview.svg is Debug-only)
tests/BasicHud.Tests/     model/lifecycle/metadata checks and actual Razor event dispatch tests
scripts/Build.ps1         locked restore → format → test → publish → pack → validate → hash
```

One SDK-owned v3 session supplies game, panel, typed options and manager views for the chosen scene. The SDK handles connection lifetime, reconnect and disposal; individual regions dispose their own selectors and clock subscriptions. Profile metadata arrives through typed session options, and the one-shot catalog loader is canceled/awaited separately. A long-lived injected `HttpClient` supports browser sessions. Cast media resolve through the SDK's local path guard; bundled artwork stays within the installed package. No private application types or external UI runtime is required. The GPL Boltobserv radar port preserves source attribution and original upstream files in LICENSES/.

## Compatibility and security

HUD code executes in the trusted local sOU browser origin; package validation is not runtime isolation. Install packages only from authors you trust. This HUD embeds no cloud/diagnostic token, API key, external camera URL, tracker or account credentials. Optional profile metadata uses the SDK session and requires matching team identities; no separate options polling is started.

All page backgrounds stay transparent. Earlier transparency, initial visibility and image-error fixes remain included. [Panel documentation](docs/panel.md) explains automatic radar maps and custom geometry, manual production controls, reference limits and the host's false checkbox defaults.

Builds, synthetic tests and browser checks do not certify native CS2/OBS capture or long-session performance. No source contract guarantees complete live data in every viewing mode. Test the actual target capture setup before a broadcast.

## License

GPL-3.0-only from 0.4.0, including the adapted Boltobserv radar. Previous releases through 0.3.0 remain under their original MIT terms. The public SDK packages remain MIT. See [LICENSING.md](LICENSING.md), [LICENSE](LICENSE), [Boltobserv provenance](LICENSES/BOLTOBSERV-NOTICE.md) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Original map-specific MIT notices, original Boltobserv source archive and separate Valve copyright notices ship with the package. Dependencies and trademarks retain their respective terms.

## Publishing a new version

Update the manifest and reviewed documentation, then run build/tests and the existing release guards. Commit the source to `main`, wait for its successful workflow, then create a matching `vVERSION` tag. Its workflow repeats validation and publishes the built `.souhud` and SHA-256 as a GitHub Release. Existing releases are never overwritten.

Build jobs have read-only repository access. Only the release job can create release assets, using the automatic short-lived GitHub Actions token. No personal access token or NuGet publishing credential is required. Pull requests and ordinary branch builds keep CI artifacts without publishing a release.

## Radar movement and pick ownership (0.4.2)

Radar player motion uses fractional `translate3d()` positions and source-cadence interpolation on animation frames, capped at 33.3 ms without prediction or a packet buffer. Source/session/map/round/floor changes, teleports and demo seeks cut the old trajectory; the frame loop stops at rest. Original projectile animation and radar effects remain. See [radar motion and validation](docs/radar-motion.md). A fresh HLAE frame supplies all player positions; missing pawns are omitted rather than mixed with older GSI. At 750 ms the whole frame expires and existing GSI positions may be used. The HUD clock advances every 50 ms; WASM also updates it when receiving a snapshot. No positions are extrapolated.

Live and full map series display the explicit pick team from the corresponding veto identity, or DECIDER. Pick ownership stays with TeamId through CT/T changes; absent, foreign or conflicting assignments remain unresolved. See CHANGELOG.md for earlier corrections.

## Original radar numerals (0.4.3)

Player dots and upright labels use bundled Arimo Bold in place of Boltobserv's Arial bold role, retaining 5.6-unit boxes, 4.8-unit text (5 for the observed player), 5.6-unit line height and shared height scaling. The radar container replaces the standalone radar viewport as the sizing reference. Labels stay centered and do not rotate with the direction marker. WASM uses a separate HTML marker layer, matching the original and React. Dead players have tombstones without numbers; observer slot 0 remains 0.

## Original CS2 icons (0.4.4)

This historical release introduced local original CS2 SVGs. Current UI/status and grenade displays use the shared outline system documented above; firearm and knife silhouettes still use the originals. Original silhouettes preserve their aspect ratios. Unknown or unavailable artwork uses a text label. Game artwork retains separate Valve rights; GPLv3 covers HUD code, and the public SDK remains MIT.

## Icon balance and killfeed order (0.4.5)

Icon frames follow measured visible SVG geometry, with unchanged original source files. Health/armor follow nearby text sizes; utility uses a common baseline, optical height and spacing. Counts have a reserved position without moving the grenade. Combined armor/helmet keeps its natural width. Weapon silhouettes retain their proportions within a bounded frame. Empty original artwork has a text label.

The killfeed places older visible kills above newer ones. New kills append at the bottom; at six entries the oldest leaves the top.

The measured bounds in docs/cs2-icon-geometry.json are tied to the original SVG SHA-256 values. After updating reviewed measurements, run scripts/Generate-IconLayout.ps1 to regenerate the CSS; -Check verifies it without writing. CI checks source digests and generated layout.

## Stable live data columns (0.4.6)

Known active weapons use the original icon without a repeated visible name. The icon retains its accessible name and title; unavailable artwork keeps its text fallback. Live player and observer data use fixed grid tracks for portraits, names, health, armor, K/D/A, cash, weapon, ammo, reload state, utility and status. Empty cells retain their area. Each known grenade has its own fixed position and count area, so removing utility does not move other grenades. Numerical fields use tabular digits; long names truncate inside their own cell. Detailed inventory lists retain their explicit item labels.

## Compact information groups and complete killfeed (0.4.7)

Fixed outer areas keep money, weapon, ammo and equipment stable; related information inside each area remains compact. Utility has no empty per-type columns. Two flashbangs render as two original icons with no count label, including full inventory views. Ammunition stays together as clip / reserve.

The killfeed keeps complete names and all currently visible events without a six-row limit. Events expire eight seconds after first receipt; repeated snapshots do not renew them. New events appear at the bottom. Assisters use their own event-side color. Order follows NYXIA: blinded attacker icon, attacker, plus and flash-assist cue beside the assister, weapon, smoke, noscope, wallbang, headshot, victim. Long rows can grow leftwards and wrap at the canvas edge without ellipses.

## Roster inventory priority (0.4.8)

Roster rows show the carried primary firearm (rifle, sniper rifle, SMG, shotgun or machine gun), otherwise pistol, otherwise knife. Holding a knife or grenade does not hide a carried firearm. Dropping a weapon updates this selection. Dead players and absent/empty inventories show no weapon; unknown categories are not guessed. The observer continues to show the active/reloading weapon. A dedicated gutter separates the weapon from the compact utility group; two flashbangs still use two original icons.

## Mirrored portrait player cards (0.4.9)

The left roster places the observer slot and a three-line name / K-D-A / cash block on the outside, an optional portrait in the middle, and the carried weapon beside large white health digits on the inside. Compact utility and armor/kit/bomb/status icons occupy a separate row below the weapon, with a clear vertical gap. The right roster mirrors these areas without reversing text or original artwork. Armor values remain available in the icon title and accessible label; extended player details are in the presentation views.

The 1920 × 1080 layout uses 312 × 64 pixel cards with 4 pixel gaps inside a 312 × 382 roster at y674. Missing or failed portraits leave the same empty image area without fallback artwork. Long names truncate within the name cell; values, portraits and inventories do not move adjacent regions. Weapon priority, repeated grenade icons and the complete chronological killfeed remain unchanged. Import 0.4.9 and reopen outputs.


### Cast reference layout (0.4.10)

The live scene follows the user-supplied broadcast reference: a narrow central blue scoreboard with upright series markers, a compact map/pick strip above the larger Boltobserv radar, and mirrored blue/gold rosters at the bottom edges. Each 320 × 76.8 reference-pixel card has an outer slot strip, identity/stats/cash, a fixed central portrait crop, and weapon/large HP above grouped utility and status icons. The background fill follows actual health; dead players retain their existing empty inventory behavior. Optional team economy remains in a slim rail above the rosters.

The centered observed-player card uses an optional existing portrait, active weapon, ammo and a bottom name/HP strip in the player's CT/T team color, with a contrasting separator below the portrait and no separate HP-box background. No webcam, camera feed, event/club branding, video frames or portraits from the private reference are shipped. Dynamic media still comes from the workspace. Missing media keeps fixed empty areas; unknown game values remain unknown. Other presentation scenes, source selection, radar interpolation, roster weapon priority and chronological killfeed are unchanged.

The live layout is now maintained in `Styles/live/` and scoped to the live scene. The original geometry shipped in 0.4.10; existing release assets are unchanged.


#### Player-card structure correction (0.4.10)

The card structure now follows the detailed reference: name, original CS2 kill/death icons with counts, and cash on the outside; portrait in the middle; large carried weapon and HP above utility on the inside. Assists remain in the full statistics title and accessible label. Utility is anchored beside the portrait, with a separate kit/bomb/armor group at the inner edge. Transient conditions use their own small indicator row rather than pushing the equipment group. Health percentages use only the content area beside the observer-slot strip, so the strip cannot hide low-health fill. CT and T fill from their respective outer content edges. The horizontal layout fills the content height from bottom to top, also excluding its slot strip.

Known-dead players use a 224.64-pixel grey card, no visible slot number, no health/loadout and a large original CS2 death icon. Row height and identity/portrait areas remain fixed. On the right the short card remains anchored to the outside edge; text and artwork stay upright and kills still precede deaths. The observed player uses a white outline. Missing health does not become death, and missing portraits keep their own empty area.
