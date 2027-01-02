# Changelog

## 0.5.7 - 2027-01-02

- Keep the final map score, teams and logos on screen through warmup and reconnects until the operator clears the result.
- Highlight the map winner and show the competition and local finish time. Keep live player stats in the Statistics view.
- Match CS2 outlines, smoke, grenade trails and player labels to the HUD palette. Show HP in orange at 50 or below and red at 25 or below.
- Update the sOU HUD SDK, Blazor adapter, live contracts and packaging tool to 0.3.1.

## 0.5.6 - 2026-12-31

- Smooth radar movement for thrown utility and dropped C4 using the timing of each object's position updates.
- Keep ricochets precise and stop movement on deployment, pickup, floor changes and interrupted feeds.
- Show decoys and projectiles without team artwork using the HUD's local utility icons.

## 0.5.5 - 2026-12-31

- Update all 13 radars with plain SVG minimaps by setpos.gg, including Cobblestone. Keep the HUD palette, original line widths, cover shading and stairs.
- Show both floors of Nuke and Vertigo at once. Align the floors vertically and place each player, bomb and utility effect on the correct level, even when the observer switches players.
- Show Train as a single full-size radar and keep only the current version of Ancient.
- Fit every radar below the map series in portrait view and add automated checks for map artwork, floor alignment and marker positions.

## 0.5.4 - 2026-12-28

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

## 0.5.3 - Not published

- The official release workflow stopped when a browser check selected hidden portrait equipment instead of the visible landscape icon. Version 0.5.4 scopes the check to the landscape equipment row and retains the complete test suite.

## 0.5.2 - Not published

- The official release workflow stopped during dependency restore because Microsoft.Extensions.Validation 10.0.14 was flagged by the NuGet security audit. Version 0.5.4 includes these changes and the patched dependency.

## 0.5.1 - 2026-12-08

- Fix the live matchbar when either team logo is missing or fails to load. Keep names on at most two lines beside centered series markers, with mirrored right-side placement and unchanged score/timer columns.
- Enlarge live killfeed text, weapon icons, modifiers and row height by approximately 46%, and increase spacing between events.
- Bundle static OFL-licensed Barlow, Barlow Condensed, Anton and Arimo fonts for consistent HUD typography without installed fonts or remote font services.
- Use the same white sOU wordmark in every subview header while preserving custom broadcast-logo overrides.
- Default Team Economy to combined money and equipment value, retain explicit metric choices and show player counters only when sample counts or known-value coverage differ.
- Preserve known kit information from the observed defuser when roster data is unknown, and refresh late kit updates during countdown-based defuses.
- Keep the published sOU SDK 0.3.0 build, synchronized clock, authorized player cameras and roster views. Verify SDK tool/runtime/manifest consistency and packaged browser layouts.

## 0.5.0 - 2026-11-21

- Show the observed player’s authorized camera in the live HUD and add Roster left and Roster right views for team cameras.
- Keep up to ten authorized camera viewers ready when switching players or team views. Retain viewers when the HUD is hidden or the game timeline resets within the same match and map.
- Show the configured player photo or a bundled agent portrait when a roster player has no camera feed, including before complete game data arrives.
- Use sOU HUD SDK 0.3.0 and its synchronized clock. The desktop controls camera access and the shared broadcast delay.

## 0.4.52 - 2026-11-17

- Share the live HUD competition logo and rotating sponsors across all 13 subviews, aligned inside their headers and controlled by the existing branding panels.
- Add SDK-provided possible-trade indicators with the immediately traded teammate, resolved aliases and team colors; preserve row lifetime and late updates, and add Display > Hide trade indicators.
- Keep trade arrows and assist symbols white, fit long killfeed names with ellipsis, and declare killfeed.trades.v1 as an optional capability.
- Replace the malformed generic defuse graphic with the intact hand outline without changing kit detection or timing.
- Use the matchbar bomb outline across playercards, observer cards, inventories, radar and round history; show bomb deaths with one bomb icon and anonymous sources with a neutral environment icon.

## 0.4.51 - 2026-11-16

- Make all 13 subviews fully opaque and fill the complete output, including non-16:9 areas, while preserving proportional content scaling and the transparent live overlay.
- Color team identities by their current recognized CT/T side across match and recording views, keeping historical data joined by stable team IDs.
- Anchor player images at the top by default and add nine alignment choices to the Display panel, shared by portraits, effect masks and agent fallbacks.
- Improve observer-slot contrast with dark team-colored digits in both playercard layouts.
- Replace matchbar bomb timers with compact state icons, actual remaining-time-driven plant/defuse progress and distinct kit/bare-hand symbols; omit visible captions and afterplant circles.
- Accelerate the afterplant double pulse using SDK remaining time and an explicit 40-second visual reference; turn the bomb red in its final ten seconds.
- Replace pulsing throughout the final five seconds with a fixed 300 ms double-shake cycle (200 ms movement, 100 ms rest), increasing only its strength and continuing until the SDK reports the terminal state.
- Smooth color and symbol transitions within the remaining time budget, show terminal symbols immediately, and respect paused/stale data and reduced-motion preferences.

## 0.4.31 - 2026-11-16

- Use the published SOU 0.3.0-preview.9 NuGet packages and matching tool instead of the earlier unpublished local build.
- Declare package format 2, the embedded SDK version and the host capabilities required by the existing API 3 HUD.
- Keep all existing views, design and recording subscriptions unchanged; build and validate the complete Blazor publish output.

## 0.4.30 (local, unreleased)

- Unify all thirteen presentation views with one broadcast frame, shared header, typography, colors and spacing while retaining their dedicated content and operator panels.
- Scale the entire live and presentation canvas to its containing output, including embedded previews, height-limited windows, ultrawide and portrait screens.
- Replace fixed-pixel icon limits with canvas-relative sizes and reserve lower-third space consistently without broadcast scrollbars.
- Verify every view at eight output sizes, embedded preview sizing, populated lineups and vetoes, plus existing live and recording-push regressions.

## 0.4.29 (local, unreleased)

- Use the verified, cleaned SDK 0.3.0-preview.9 ZIP with a project-local package source and a fresh isolated NuGet cache.
- Replace recording reads and pagination with one shared WatchRecordingAsync subscription for all six recording views, cancelled on exit or match/map changes.
- Replace complete SDK states and map summaries, including late earlier-round events and lower round totals; retain stale data visibly during reconnection until synchronization.
- Show optional observed cash movements separately from net cash changes, and keep historical team identities, agent fallbacks and evidence distinctions.
- Exercise the SDK push simulator with late events, round replacement, halftime, missing checkpoints, reconnect and context changes; no real CS2 acceptance is claimed.

## 0.4.28 (local, unreleased)

- Use the existing profile-image and agents-only settings in every recording player list, with bundled agent fallbacks for unavailable portraits.
- Identify Economy Review teams with recorded round team IDs, names and logos across side swaps; keep CT/T labels for side statistics.
- Verify historical team attribution, portrait loading, agents-only switching and failed-image recovery in the packaged HUD.

## 0.4.27 (local, unreleased)

- Show every observed player simultaneously with adaptive columns and rows; remove player-page controls from the recording panels.
- Combine exclusive multikill samples into one total row per Steam ID, including historically unassigned samples, without a CT/T split or side selector.
- Decode recorded source player names once through the existing plain-text renderer, fixing apostrophes, encoded entities and Unicode without allowing HTML.
- Label native pickup events as Item received because the SDK does not distinguish starting-equipment grants from ground pickups. Remove routine Confirmed receipt badges from native event rows while retaining evidence levels on derived assessments and carryover.
- Verify ten-player and larger historical lineups, safe player names, passive layouts, freeze-end gating and the existing live HUD workflow.

## 0.4.26 (local, unreleased)

- Keep all recording views, operator controls and default copy in English, matching the existing HUD. Remove the unnecessary language selector.
- Remove technical explanations and redundant pagination instructions from the broadcast; retain concise metric labels, observed scope and evidence badges. Use CT SIDE / T SIDE when historical team IDs are unavailable.
- Treat FreezeLast as provisional until a saved round-start or round-end checkpoint at or after the sample proves freeze has ended. Keep the automatic economy graph on the latest eligible round and show explicitly selected unfinished samples as unknown.
- Add regression checks for changing provisional loadouts, phase completion, English output in a German browser, and the absence of operator-only text in every view.

## 0.4.25 (local, unreleased)

- Rebuild all six recording and economy views as passive 16:9 broadcast graphics using the existing HUD palette, condensed typography, player imagery and weapon silhouettes.
- Move every round, phase, metric, player-focus, page and refresh setting into dedicated host panel sections. Remove navigation, forms, debug identifiers and scrolling from the output.
- Add bounded visual pages for larger observed lineups and inventories while retaining unknown values, historical samples, roster coverage and evidence levels.
- Preserve the SDK 0.3.0-preview.7 data lifecycle, independent revisions, HTTP 409 recovery and request cancellation. Verify panel-driven output and packaged browser layouts.

## 0.4.24 (local, unreleased)

- Add six recording and economy scenes: Team Economy, round/loadout comparison, CT/T statistics, exclusive multikills, SDK buy classes and received end inventories, and economy evidence.
- Use matching public SDK 0.3.0-preview.7 packages with a project-local package source, preserving the existing Blazor session and package identity.
- Preserve unknown, zero and empty values, observed player counts, independent metric samples and confirmed/derived/unknown evidence. Keep historical team identity across side changes and leave missing graph values as gaps.
- Add cancellable, revision-pinned pagination with bounded HTTP 409 recovery and manual refresh, without per-frame requests or polling.
- Add portable SDK fixtures, packaged browser checks at wide and narrow widths, and documentation of recording and backend limits. Prepare local test version 0.4.24 without publishing or installing it.

## 0.4.23

- Add spaced, team-colored kill symbols for the current round outside playercards, without numbers, backgrounds or frames. Align side-layout indicators with the card's top edge and place horizontal-layout indicators above the card. Retain kills after death, hide them during freeze/warmup, and animate newly added symbols with reduced-motion support.
- Position the competition logo at the right edge with rotating sponsors directly to its left. Size both by their panel-controlled height and original aspect ratio, without fixed-width slots.
- Respect configured delayed match starts in prematch and break countdowns, label the delay and show the original schedule when known. Restore the regular schedule when a delay is cleared and support delayed-only or unknown start times.
- Hide the complete start display when its effective target is reached; show it again when a new future start is supplied.
- Display all planned and delayed start dates in the browser/OBS local timezone, including daylight saving time, without visible timezone suffixes. Keep countdowns on the SDK synchronized clock.
- Update the public SDK, Blazor adapter, contracts and HUD tool to 0.3.0-preview.3. Delayed-start data requires sOU Desktop 0.3.38 or newer; older senders retain the regular-start fallback. Select version 0.4.23 and reopen outputs after importing.

## 0.4.22

- Unify status, utility, ammunition, killfeed and round-result icons throughout the HUD with 23 local Lucide/custom outline symbols, retaining original weapon/knife/C4 silhouettes and unchanged dynamic radar drawing. Document mappings, source hashes and licenses without adding runtime dependencies.
- Use team-colored card icons, white text and equipment exceptions, and green money amounts with a team-colored dollar sign. Color every round-result icon by its winning side, including defuse kits and C4.
- Rework the observer strip with name and armor/HP above, then K/D, a larger bounded white weapon and loaded-rounds/reserve icons on the existing lower row. Keep weapon and ammo close together, omit unknown/negative ammo fields individually, retain real zeros, and show known armor left of health without a health icon or armor amount.
- Fix the selected Bahnschrift Condensed font in Firefox and Chromium through an explicit local variable-font face, preserving the chosen typography without bundling or downloading fonts.
- Correct vertical health-fill proportions outside the observer-slot strip, align slot digits with player names, and mirror the large skull crop on right-side dead cards. Preserve compact, bottom-aligned horizontal dead cards without a large skull.
- Animate the MVP card in and out with bundled Motion, a neutral-blue background and proportional spacing below the matchbar. Preserve reduced-motion support and context resets; expire after eight seconds or at the next freeze, including pauses and match end, without extending the deadline on updates.
- Expand Debug previews with a persistent full icon-example killfeed, a Freeze-Time view of all supported round-result icons, varied utility, and Kevlar-only/unarmored player examples. Keep synthetic fixtures excluded from Release builds and preserve selective SDK updates.

## 0.4.21

- Resolve killer, victim and assist names from the same match-bound sOU player profiles as the player cards, using the participant's Steam ID. Refresh existing entries after profile-name changes and retain event names when no matching profile is available.

## 0.4.20

- Remove the reload label from the observer card while retaining the held weapon and source ammunition during reloading.

- Give competition and rotating sponsor logos the same 15.4% HUD-width slot at full size. Add independent panel height controls from 0–100% of the available branding height (default 100%); scale width by the same factor, preserving image proportions and stable placement.

- Rotate the live sponsors individually every ten seconds by default with a short fade-in, while keeping the competition logo fixed. Set a custom duration in the branding panel; apply changes immediately while retaining the current logo. Retain rotation progress across unchanged source updates; stop timers for single/empty lists, hidden sponsors and removed components.

- Show the competition logo and combined competition/panel sponsors in a transparent area above the live killfeed, aligned to its right edge. Remove the observer sponsor footer and keep branding independent of observer visibility; the sponsor toggle preserves the competition logo.

- Hide each MVP card automatically five seconds after it first appears, independent of pauses, match end or new source updates. Updating the same award does not restart the timeout or revive an expired card; cancel the local deadline when the award changes or the component is removed.

- Give MVP names enough line height and vertical padding to preserve descenders such as `g`, without flex shrinking the text box.

- Retain MVP-counter increments that arrive before the round-over phase and handle source round numbers advancing at round end. Show a late award in freeze even if the over snapshot was missed, leaving unconfirmed completed-round statistics unknown.

- Attach a round MVP card directly below the matchbar with the exact same width, player portrait, name and source round kills/damage. Display only unambiguous observed MVP-counter increments, retain completed stats through the following freeze and clear at live play or loss of data continuity. Move round history below the card while visible. Remove the matchbar/MVP outlines and the separate CT/T win banner; use the MVP player's CT/T card background to separate the two areas.

- Use the panel's **Branding → Broadcast logo** image in the center of the scoreboard heading. Preserve custom image colors and aspect ratio, update it immediately when changed, and restore the white sOU wordmark when cleared or unavailable.

## 0.4.19

- Keep explicitly cleared panel captions empty; use the options caption only when the panel value is absent.

- Add the opt-in **Playercards horizontal** panel setting: two rows of five compact cards at the bottom, with the observer between them. Both teams share the same content order, with observer digits and strips on the left. Health fills the complete card background and recedes from top to bottom as damage is taken. Dead cards omit the large skull and lower equipment row, retaining a shorter portrait/identity card aligned to the same bottom edge. Preserve the vertical default, side colors, agent/profile portraits, condition effects and observed-player outline.

- Consolidate presentation logic, region selectors and clock display in the main project's `Presentation/` folder and namespace. Remove the separate Core project, references and lock file; tests link the production sources directly.
- Keep the synthetic session, feed interface and connection states in Debug-only `Development/PreviewSession.cs`. Exclude them and the unused legacy connection indicator from Release compilation; production sessions are owned entirely by the SDK.

- Migrate to public SDK 0.3.0-preview.2 and HUD API v3 with the official Blazor host, one shared session, typed options, manager views, synchronized clock and SDK-owned reconnect/disposal.
- Subscribe independently to radar, scoreboard, each roster player, observer, history, series, killfeed, sponsors, production controls and presentation data. Ignore unrelated pose/ammunition changes and remove the global production rerender timer. Preserve the current design and explicit Debug-only synthetic preview.
- Move hand-authored CSS into ordered SCSS modules for foundations, components, live theme and presentation views. Compile one stylesheet with pinned Dart Sass; verify generated CSS and icon geometry during builds and CI.
- Update .NET SDK/runtime to 10.0.403/10.0.14 and support API-v3 uploads while retaining manual uploads of historical API-v2 releases.

## 0.4.18

- Anchor both live player rosters with equal bottom and outer-side margins of 0.8% of the HUD width.

## 0.4.17

- Split the scoreboard heading like NYXIA: tournament and season on the left, white sOU wordmark in the center, section path and competition round on the right. Preserve the caption as fallback when competition data is absent.
- Stop displaying the radar branding overlay containing the Boltobserv and Simple Radar logos. Map terrain, buyzones, player markers and effects remain unchanged; original source assets and license notices are preserved.
- Remove the live roster economy strips and their obsolete panel toggle. Style each team name as a freestanding side-colored badge with reference-sized condensed text and a clear gap above the first player, preserving player-card placement.

## 0.4.16

- Rebuild the observed-player card around a large portrait, a compact team/name/K-D/ammo/health strip and an attached sponsor footer, using the existing HUD palette and icons. Keep alpha-masked effects and side/slot agent fallback.
- Move live sponsors into the observer footer when the card is visible, without duplicating logos. Preserve the sponsor visibility option and the standalone sponsor placement when the observer card is absent.

## 0.4.15

- Remove redundant smoke, flash and fire status badges from roster cards and the observed player's equipment; portrait animations already display these conditions.
- Remove the dark vertical seam beside T-side portraits at fractional card positions. Right-align the health fill directly instead of mirroring its background layer; preserve the mirrored health direction.

## 0.4.14

- Replace portrait color washes with procedural canvas smoke clouds, deforming flames/sparks and an expanding circular flash. Bundle Motion 14.5.0 locally with its MIT license.
- Start all smoke clouds simultaneously at the same height below the avatar; reach their distinct destinations together over 3450ms. Higher clouds move faster, and all clouds keep drifting and changing shape while active.
- Give flames broad curved bodies and distinct points. Fire reaches one-third at its original speed, pauses for 250ms, then grows slowly over three seconds. Smoke and fire enter as moving elements with no rolling reveal boundary.
- Expand flash from the bottom-left corner across the avatar. Fade opacity at the reached radius when cleared, with no shrinking back toward the origin.
- Keep all transitions interruptible, including reactivation during exit. Preserve the actual image's alpha mask, crop and fallback selection; reset on player/image/round changes, death or stale data. Stop animation frames when hidden and honor reduced-motion preferences.
- Add a Debug-only cycling preview for full effects and interrupted exits. HE-hit effects remain deferred until reliable cause-specific events are available.

## 0.4.13

- Add animated smoke, flash glare and rising fire overlays to player portraits across live rosters, observer cards, lineups and spotlight. Effects use only positive, fresh source condition flags; dead/stale/cleared states remove them.
- Mask the combined effect layer with the alpha channel of the actually displayed player/agent image, using the same crop and position. Image failures and the agents-only panel option update both the image and mask together. Reduced-motion preferences keep a static effect.
- Do not infer HE hits from health loss: grenade-hit animation remains deferred until a reliable cause-specific event is available.

## 0.4.12

- Declare the live HUD's CT blue (`#B6DEF5`) and T gold (`#EEE1A0`) in the package's `outlineColors` palette, allowing sOU to apply matching HLAE X-Ray, utility-trail and derived smoke colors for the active CS2 desktop overlay.

- Add the panel option **Nur Agenten anzeigen** (`display.agentsOnly`) to replace every player photo, including selected spotlight images, with its side/slot agent. Default photo priority and missing-image agent fallback remain unchanged; logos and sponsors are unaffected.

- Remove borders from inactive roster cards; highlight only the observed player with a white outline and small drop shadow.
- Align utility on one baseline and normalize visible grenade heights to Flashbang. Correct floating-point SVG bounds in the optical-layout generator so fractional artwork padding is actually removed.

## 0.4.11

- Set the package information URL to the public HUD-WASM repository and remove the bottom-right connection/preview status overlay from every output view.

- Match roster-card proportions to the broadcast reference: 320 × 74.88 cards, 12-pixel row gaps, wider observer strips and portraits, inset identity text, and mirrored loadout padding. Reserve the actual Health text width so `100` stays fully inside either card edge, including fallback fonts and scaled outputs.

- Add twenty local CS2 agent portrait placeholders from CSGOSKINS.GG: ten distinct CT agents and ten distinct T agents, one per observer digit 0–9 on each side. Real player portraits take priority; missing or failed portraits use the current side/slot agent in live rosters, observer cards and player presentation views.
- Update placeholders on side/slot changes, stop retrying failed images, preserve unknown-side/slot behavior and ship exact image source/hash records.

- Import 81 weapon, utility, status and killfeed SVGs from JohnTimmermann/OpenHud-React-Hud at revision `b2c1cedc4f03e0a1df86c9be6f9794ce0a7f8cc0`. Artwork is unchanged; add the missing SVG namespace to Flashbang for standalone image loading.
- Use the dedicated skull and burning status icons, retain existing artwork where the reference has no equivalent, and recalculate optical sizing for imported SVG viewports.
- Ship the upstream Lexogrine MIT notice and exact source/hash inventory; retain separate rights and provenance for the remaining Valve assets.

## 0.4.10

- Correct the actual player-card structure: kill/death icon groups, portrait, larger weapon/HP, utility near the portrait and kit/bomb/armor at the inner edge. Keep assists accessible.
- Confine health fill to the loadout, shorten known-dead cards with a large death cue, and use a white observed-player outline. Mirror regions without reversing statistic order.
- Add one unchanged original CS2 crosshair SVG with archive provenance and measured optical bounds.

- Rebuild the live-scene layout around the supplied cast reference: narrow central scoreboard, vertical series markers, larger radar and map/pick strip above it.
- Use mirrored blue/gold rosters, health-driven background fill, central portraits and compact equipment rows. Preserve optional economy in a slim rail above each roster.
- Center the observed player in a compact portrait/loadout card with a bottom name/HP strip; no webcam or reference-video assets.
- Preserve other scenes, transparent output, source logic, original icons and existing inventory/killfeed behavior.

## 0.4.9

- Mirror the two roster layouts around larger central portraits.
- Separate name / K-D-A / cash, carried weapon with large health digits, and a compact utility/status row.
- Keep stable areas for absent images, inventory changes and bounded long names; retain all previous equipment and killfeed behavior.

## 0.4.8

- Show carried primary firearm, otherwise pistol, otherwise knife in roster rows, independently of the observer held weapon.
- Separate weapon and compact utility with a dedicated gutter; preserve absent/dead inventory handling.

## 0.4.7

- Keep utility and ammo compact within stable outer data areas; replace counts with repeated grenade icons.
- Preserve complete killfeed names and every current event, with eight-second expiry and no six-row cap.
- Color assisters by their own side; place blind/flash-assist cues by participants and shot modifiers before the victim.

## 0.4.6

- Remove duplicate active-weapon text beside original observer icons.
- Reserve live roster, observer and economy data with fixed grid tracks, including empty cells.
- Keep known utility and status types in stable slots; counts and weapon silhouettes cannot move adjacent fields.

## 0.4.5

- Balance visible original SVG contours instead of forcing different shapes into equal square boxes.
- Align utility on a common baseline with consistent spacing and count placement.
- Append new kills at the bottom; retain six newest events in chronological order.


## 0.4.4

- Use original CS2 SVGs consistently for status, equipment, killfeed and round results. Add original clock and rescued-hostage artwork.
- Remove hand-drawn icon fallbacks; unavailable assets retain a text label. Preserve SVG aspect ratios and size status/utility icons for their HUD context.


## 0.4.3

- Restore original Boltobserv Arial numerals, line height, marker/label proportions, active size and shared height scaling.
- Render WASM player dots and upright labels in a separate HTML layer, matching the original and React.


## 0.4.2

- Match NYXIA radar motion and coherent HLAE source selection; correct the WASM receipt clock.
- Show explicit pick teams and deciders in all map-series displays, without guessing missing decisions.

## 0.4.1

- Leave the current weapon area empty when an alive player has no active/reloading weapon. Holstered inventory is never used as a substitute.
- Hide stale weapon/inventory icons, names and ammunition for known dead players in live rosters, the observed-player card and detail views.
- Preserve the separate fallback for an actual supplied unknown weapon, actual reloading weapons and historical killfeed weapon icons. Unknown health remains unknown.
- Keep the existing composition, original Boltobserv radar, all eight views, GPL terms and public MIT SDK dependencies unchanged.

Install the new package version and reopen its outputs. Earlier release archives remain unchanged. See [release notes](scripts/release-notes.md) for the full history through 0.4.0 and earlier.
