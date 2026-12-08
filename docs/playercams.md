# Local playercam integration

The current release uses the published SDK `0.3.0` and the matching public build tool. The [earlier visibility integration](visibility-sdk.md) records the historical paired local SDK/host experiment; it is not a release build dependency.

Playercams are playback-only viewers in the live observed-player portrait and the full-screen `Roster left` / `Roster right` views. Up to ten authorized current-match roster cameras stay warm, ordered by the bound team rosters. The actual observed Steam ID selects the visible receiver; the current/menu player and observer slot are never substituted. Names, avatars and cameras share the existing match-bound metadata pipeline.

Only HTTPS URLs on `getsou.cam` or `www.getsou.app`, default port 443, with path `/playercams/view`, no user information or query, and a fragment of 32 hexadecimal characters, a colon and 64 hexadecimal characters are accepted. The validator matches Desktop's `PlayercamUrls.Viewer`. Sender URLs, arbitrary external pages and capture permissions are not allowed. The general local-media resolver is unchanged.

The receiver iframe has `no-referrer`, autoplay playback permission and explicit denial of camera/microphone access. It is sandboxed to scripts and its own origin. The existing portrait/agent stays underneath; a receiver with no video track must keep its page transparent. The HUD neither acquires a media device nor joins LiveKit directly.

Camera additions, changes and removals update the whole pool without a new GSI frame, including unobserved players. Keyed iframe identity includes match, map, source Steam ID and viewer URL; statistics/timeline SessionId is not a media identity, independently of the current observed player. Direct A/B cuts change only visibility and target alignment: inactive receivers stay rendered and eager, without `display:none`, visibility hiding, lazy loading or a last-frame image substitute. In live output exactly the observed player's receiver is visible, or none if it has no authorized camera. In roster output, the selected team's authorized receivers are visible together. A single persistent layer is aligned to the current portrait targets by layout observers, without timers or extra SDK subscriptions.

Leaving live/roster output, losing session readiness or removing authorized metadata removes the receivers. **Agents only** clears the pool. **Hide observed player** clears it in live output; **Hide rosters** clears it in roster output. Other presentation subviews hold no receivers. In live output, a temporarily absent observed player hides every receiver but retains the authorized warm pool. Returning to an observed player reuses its iframe. Statistics-session and round resets on the same match/map also retain these receivers; session readiness loss and actual authorization/context changes still remove them. Direct A/B switches retain all receivers. Same-document panel scene changes between live and roster output also retain them. Native manager changes that create a new WebView/document necessarily reconnect; this HUD does not change the host.

Warm receivers use additional bandwidth and video decoders, up to ten instead of one. Synthetic lifecycle tests cannot establish real camera cut latency, decoding continuity under browser throttling, GPU load or zero-latency transitions; the guided real-playercam test must assess those.

## Build the separate local test package

```powershell
pwsh ./scripts/Build-PlayercamTest.ps1 -OutputDirectory artifacts/my-playercam-test
npm run test:playercams -- artifacts/my-playercam-test/_checks/package
npm run test:camera-rosters -- artifacts/my-playercam-test/_checks/package
```

The normal source manifest keeps its public identity and version. Only the staged local test manifest changes to `sou-basic-wasm-playercam-test`, version `0.4.59-economy-counts-1`, with an explicit local-test name and English notes. This sorts above the previous warm test `0.4.53-playercam-warm-1`. Nothing is installed, committed, pushed or published by this build script. The `_checks` directory holds normal build verification output; use the separately named test package in the output root for the guided test.

The browser suite uses intercepted synthetic viewer capabilities and mock receivers with counted window initialization. It checks stable DOM/window identities and no new viewer navigations during repeated A/B cuts, profile-only updates for observed and unobserved players, cap 10, invalid addresses, image fallback, all declared view routes, session/match/map changes, visibility controls and proportional sizing. It opens no production rooms and uses no physical camera. The normal V3 suite separately covers manager navigation. Actual warm LiveKit playback and cut performance still require Hendrik's guided end-to-end test.

Viewer fragments are access capabilities. Do not place real addresses in fixtures, screenshots of source/DOM, public logs or release notes.

Roster left follows the team selected on the left in sOU's match metadata; roster right follows the right selection. The IDs are resolved against the managed match, even when left/right differs from Team A/B order. CT/T only supplies the current team color. Both views use the existing opaque full-screen presentation frame and header, with two centered rows. The upper row gets the odd player: 2 = 1+1, 3 = 2+1, 5 = 3+2. All actual roster members remain represented; no fixed five-player assumption or fabricated empty players.

Explicitly empty rosters remain empty. The HUD consumes the public player roster, not coach/profile collections. Authorized roster cameras work with a ready session and matched metadata even without game/GSI data; the live receiver pool still requires game data, while a missing observed player only hides its receivers. Team-boundary transfers and changes to the selected left/right teams invalidate visibility even if the combined warm camera list is unchanged.

## Firefox live-media investigation (2026-11-19)

- The user reports working Edge/native overlay output but missing Firefox camera pictures.
- The affected Firefox video element had no attached stream (`srcObject` absent), `readyState = 0`, zero video width and no playback time. That observation does not establish an autoplay failure.
- The supplied Firefox WebRTC log for the affected viewer contains repeated `All pairs are failed` and `all checks completed success=0` results. Advertised direct media candidates use UDP 7882 and TCP 7881; no successful pair was found for the affected peer connections in the supplied capture.
- The capture also contains failed TURN/TLS relay allocations on port 5349. It includes other working connections, so unrelated connection successes must not be attributed to the failing viewer.
- This establishes a live WebRTC media-connection failure before HUD video presentation. It does not distinguish server/relay configuration, Firefox-specific networking or client/network filtering. sOU Playercam/LiveKit diagnostics should compare direct candidate reachability and TURN/TLS allocation in Firefox and Edge; verify relay reachability, certificate/SNI and temporary credentials without logging secrets.
- Separately, the actual 0.4.55 test HUD ran in an isolated Firefox 160.0.1 profile with ten synthetic MediaStreams through the existing viewer attachment code: all ten videos played and five selected roster receivers were positioned and visible. This test mocked room connection/track delivery and therefore does not exercise ICE, TURN or real LiveKit delivery.
- No production camera link was opened, no real media was inspected, and no backend, Firefox user settings or playback restrictions were changed. Keep capability fragments, room identifiers, network addresses and raw user logs out of repository documentation.

## Local host viewer integration (2026-11-19)

The URL allowlist additionally accepts exactly `/playercams/local/view/{32hex}#{32hex}:{64hex}`. Hex digits may be upper- or lowercase; the path spelling is exact. The address remains root-relative and resolves against the HUD output origin, independently of its package base path. Queries (including an empty `?`), percent encoding, backslashes, whitespace, additional segments, dot segments and absolute local/external origins are rejected for this new viewer route. The approved legacy HTTPS viewer forms remain available.

Only URL acceptance changed in the product. Existing metadata authorization, warm keyed iframe pool, context cleanup and grant revocation still apply. Decoder, direct player-to-caster WebRTC and shared video delay are responsibilities of the paired sOU host. No HUD transport, delay buffer, extra connection or keepalive was added. The SDK stays at `0.3.0-preview.10-visibility.1`.

Separate local test: `artifacts/local-playercam-viewer-2026-11-19/sou-basic-wasm-playercam-test-0.4.62-local-playercam-1.souhud`. Run `tests/browser/camera-rosters.mjs <unpacked-package>` normally for legacy HTTPS viewers and with `SOU_TEST_LOCAL_CAMERAS=1` for synthetic same-origin local viewer pages. The local mode checks resolution at the loopback origin, stable five/ten receiver identities, view switches, map/match changes and authorization cleanup using synthetic iframe pages. It does not establish direct WebRTC media delivery, decoder/buffer correctness, native host or OBS behavior. The concrete paired host build path is supplied by the host integration task; no host executable was started by this HUD task.

## Demo-seek lifetime correction (2026-11-19)

Local test package `0.4.63-playercam-seek-1` removes only the statistics `Snapshot.SessionId` from the camera iframe key and removes the observed-player-presence requirement from live pool enablement. SessionId handling for radar, statistics, clock and animations is unchanged. The supplied local host must independently preserve its media context across timeline resets; the HUD change alone cannot fix host-side disconnections. There is no transport, buffering, delay, retry timer or extra connection in the HUD.

The SDK dev simulator fixes its source SessionId instead of retaining fixture SessionIds. A test-only WebSocket proxy therefore assembles complete public V3 game baselines from the simulator objects and forwards three distinct source SessionIds without changing the outer session stream or its revisions. The browser waits for the corresponding round/phase text to render before checking receiver identity. The warm-pool fixture includes round rollback/forward and GameOver-to-Live on one match/map, plus a missing and returning observed player. It verifies receiver DOM/window identities and navigation counts, followed by real match/map changes, viewer replacements, invalid addresses, grant removal and session-readiness loss. All viewers are synthetic intercepted pages. These checks do not constitute CS2, real WebRTC, native-host or OBS acceptance.

## Camera-roster portrait fallback (2026-11-20)

Local test `0.4.64-roster-portraits-1` opts only the two camera-roster views into `AgentPortraits.ForRoster`. Configured player photos retain priority and existing valid side/observer-digit agent selection is unchanged. If those live identity fields are incomplete, a stable hash of Steam ID selects an already bundled decorative portrait. A known player side is respected when available. With no player side, artwork choice is decorative only: no side, slot or statistic is assigned to the player. Alias changes do not change the fallback. Other HUD portrait roles retain their existing behavior.

The extracted `.souhud` is tested with both rosters after camera grants are removed, on initial document load with no camera field, with no GSI, and with incomplete live sides/slots. Synthetic configured photos and a failed-photo response exercise photo priority and fallback; images are decoded and checked for nonzero intrinsic width, not merely present in the DOM. Screenshots cover both teams at 1920px and 390px and agent-only/incomplete-identity cases. No camera workaround, transport, URL or lifecycle change is included. Real cameras, CS2, native desktop and OBS are not part of this synthetic acceptance.
