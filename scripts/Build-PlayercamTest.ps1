[CmdletBinding()]
param([string]$OutputDirectory = '', [string]$TestVersion = '0.4.64-roster-portraits-1')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) { $OutputDirectory = 'artifacts/playercam-test-' + (Get-Date -Format 'yyyyMMdd-HHmmss') }
$output = [IO.Path]::GetFullPath($OutputDirectory, $repo)
if (Test-Path -LiteralPath $output) { throw 'Choose a fresh output directory; existing test packages are not overwritten.' }
& (Join-Path $PSScriptRoot 'Build.ps1') -OutputDirectory (Join-Path $output '_checks')
$package = Join-Path $output '_checks/package'
$manifestPath = Join-Path $package 'hud.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$manifest.id = 'sou-basic-wasm-playercam-test'
$manifest.version = $TestVersion
$manifest.name = 'sOU Default HUD - Local Roster Portrait Test'
$manifest.releaseNotes = "- Keep bundled decorative agent portraits in both camera rosters when GSI, player side or observer digit is missing; preserve configured photos and regular agent selection.`n- Preserve authorized camera iframe identities across statistics-session resets and temporarily missing observed players during demo seeks; retain match, map, viewer and permission cleanup.`n- Accept only the exact root-relative local playercam viewer URL alongside approved legacy HTTPS viewers; reuse the existing authorized camera pool without HUD-side transport or delay.`n- Use the same white sOU logo image as the matchbar in every subview header, retaining custom broadcast-logo overrides.`n- Bundle static OFL-licensed fonts for every HUD text role, including cards, subviews, matchbar, radar and loading/error messages, instead of depending on installed system fonts.`n- Show Economy player counters only when observed player counts or known-value coverage differ between teams.`n- Default Team Economy to Money + equipment value while preserving explicit Money or Equipment value selections.`n- Add the Money + equipment value Economy panel metric and remove the metric/checkpoint captions from broadcast output.`n- Integrate local SDK 0.3.0-preview.10-visibility.1; requires local host 0.3.47-hud-visibility-local for visibility retention.`n- Retain mounted views and camera receivers through temporary clock suspension; hold the last displayed SDK time until synchronization resumes.`n- Add full-screen Roster left and Roster right views with two balanced rows and the teams selected on the corresponding sides in sOU, current team colors, names, logos and portrait fallbacks.`n- Share up to ten authorized playercam receivers between live observer and roster scenes; same-document scene changes reuse the receivers without duplicate connections.`n- Clear receivers on authorization, address, session readiness loss, match, map or unsupported view changes; native cross-document switches still reconnect.`n- Include the existing unpublished defuse data corrections."
[IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
$sdkVersion = (Get-Content -LiteralPath (Join-Path $repo '.config/dotnet-tools.json') -Raw | ConvertFrom-Json).tools.'sou.hud.tool'.version
$tool = Join-Path $repo "artifacts/published-sdk-tools/.store/sou.hud.tool/$sdkVersion/sou.hud.tool/$sdkVersion/tools/net10.0/any/SOU.Hud.Tool.dll"
$manifest.releaseNotes = $manifest.releaseNotes.Replace('- Integrate local SDK 0.3.0-preview.10-visibility.1; requires local host 0.3.47-hud-visibility-local for visibility retention.', "- Use the published sOU SDK $sdkVersion and synchronized clock.")
[IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 50) + "`n", [Text.UTF8Encoding]::new($false))
$archive = Join-Path $output "$($manifest.id)-$($manifest.version).souhud"
& dotnet $tool pack $package $archive
if ($LASTEXITCODE -ne 0) { throw 'Playercam test pack failed.' }
& dotnet $tool validate $archive
if ($LASTEXITCODE -ne 0) { throw 'Playercam test package validation failed.' }
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$archive.sha256", "$hash  $([IO.Path]::GetFileName($archive))`n", [Text.UTF8Encoding]::new($false))
Write-Host "Local test only: $archive"
