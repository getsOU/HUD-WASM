# Local visibility SDK integration

This document records the earlier local experiment. Current release builds use the public SDK and tool `0.3.0` from nuget.org, with no dependency on the local bundle or paired-host files below. The local configuration is retained only as diagnostic provenance.

- SDK: `0.3.0-preview.10-visibility.1`, API v3, one SDK-managed `HudSession` and the existing `SouHudHost`.
- Required paired host: `0.3.47-hud-visibility-local`, supplied at `C:/Users/Hendrik/Documents/ChatGPT/SOU/artifacts/hud-visibility-local-2026-11-19/desktop/SOU.Maui.exe`. An older host can still reload hidden documents; updating only the HUD cannot correct that.
- Bundle: `C:/Users/Hendrik/Documents/ChatGPT/SOU/artifacts/hud-visibility-sdk-local-2026-11-19/sou-hud-sdk-0.3.0-preview.10-visibility.1-local.zip`.
- Bundle SHA256: `f8f38e1dbaeb6ab9d7f666d9e5e4b92b2b699e08f74fbd2a36fc8ce512066822`.
- Extract the complete bundle under `artifacts/sdk-visibility-local-2026-11-19`. Extract its `packages/SOU.Hud.Tool.0.3.0-preview.10-visibility.1.nupkg` ZIP into `artifacts/sdk-visibility-local-2026-11-19/tool`; no tool or template installation is needed.
- `NuGet.Config` applies only to this repository, maps `SOU.*` to that bundle's local packages and uses a fresh repository cache at `artifacts/nuget-visibility-local-2026-11-19`. Other dependencies use nuget.org. No project references to the sOU sources were added.
- `.config/hud-sdk-local.json` pins the local SDK/tool/host combination. Build and browser checks use the extracted matching tool, never a global tool or an older public executable.
- `scripts/Build.ps1` verifies the published `wwwroot/sou-hud-sdk.version` against the HUD manifest before packing. Both must contain the full local SDK version.
- `scripts/Build-PlayercamTest.ps1 -OutputDirectory artifacts/<fresh-directory>` creates a separately identified `sou-basic-wasm-playercam-test` package. Existing packages are never overwritten. No installation, publication or release workflow is performed.

## Clock and lifecycle

- SDK host lifetime remains SDK-owned. There are no new keepalive loops, duplicate connections, delayed startup tricks, visibility-based component disposal or replacement local clock.
- `SelectedHudRegion` uses the strict `HudRenderClock.TryGetNow` API and retains the previous accepted context time while it is unavailable.
- `TimedContext` retains the last time actually delivered by its SDK render boundary during data-driven updates while the strict clock is unavailable. It resumes from the newly accepted SDK sample. The empty context has no fabricated wall-clock timestamp.
- Context changes, revoked playercam addresses, loss of session readiness and actual disposal continue to remove the relevant receivers. SDK clock readiness is not treated as session readiness or camera authorization.
- Source-only development fixtures use synthetic device time and are excluded from Release publication; no such value supplies the installed HUD's display time.

## Visibility verification and limitations

- The dedicated browser check uses the actual published WASM assets and the clock/manager scripts extracted from the specified local host's `SOU.Maui.dll` resources. It runs an isolated SDK simulator with synthetic viewers; the user's Desktop application is not started.
- Visibility events are simulated in the isolated browser document. The fulfilled test HTML lacks the browser's normal network address-space metadata, so this isolated test profile explicitly grants local-network access to its loopback test origin; no HUD, host or user-browser permission was relaxed. The test measures at least 100 seconds of real elapsed background time, checks stable DOM/frame identities and SDK session/receiver navigation counts, data updates while paused, and resynchronization before timer advancement.
- This is not an actual OBS, native Desktop or physical-camera acceptance test. Real browser discarding, process termination and an explicitly unloaded source remain actual document lifetime ends.
- For the later OBS check, disable both **“Quelle herunterfahren, wenn sie nicht sichtbar ist”** and **“Browser aktualisieren, wenn Szene aktiv wird”**. An explicitly unloaded or refreshed source cannot preserve its connections.

## Running the dedicated check

```powershell
$assembly = [Reflection.Assembly]::LoadFile('C:/Users/Hendrik/Documents/ChatGPT/SOU/artifacts/hud-visibility-local-2026-11-19/desktop/SOU.Maui.dll')
$assetDirectory = Join-Path $PWD 'artifacts/visibility-host-assets-2026-11-19'
New-Item -ItemType Directory -Path $assetDirectory -Force | Out-Null
foreach ($name in @('lhm-clock.js', 'hud-manager-bridge.js')) {
    $reader = [IO.StreamReader]::new($assembly.GetManifestResourceStream('SOU.Local.' + $name))
    try { [IO.File]::WriteAllText((Join-Path $assetDirectory $name), $reader.ReadToEnd(), [Text.UTF8Encoding]::new($false)) }
    finally { $reader.Dispose() }
}
npm run test:visibility -- artifacts/<fresh-output>/_checks/package
```

- The assembly is read for embedded resources only; Desktop is never launched.
- The dedicated check records elapsed background time, identity/connection counts and cleanup results in its own `artifacts/visibility-hud-browser-*/result.json`.
