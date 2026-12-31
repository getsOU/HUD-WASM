# Counter-Strike 2 artwork

This notice and `valve-assets.json` cover the remaining direct local game exports. In the current source, 81 icons are instead imported from OpenHud-React-Hud and have separate provenance in `OPENHUD-ICONS.md` and `openhud-icons.json`. Those imported paths have been removed from this direct-export inventory; existing game-art rights remain separate from the HUD source license.

The `radar/config/` files and the listed equipment, killfeed and UI artwork were exported directly
from the locally installed, public Counter-Strike 2 game archive on 2026-10-17.
It is original game artwork, owned by Valve Corporation and the respective
creators. It is **not relicensed by the HUD source license**. No ownership,
endorsement, or unrestricted redistribution/commercial license is claimed.

This HUD is an independent community project and is not endorsed by Valve.
Counter-Strike and its marks belong to Valve Corporation. Anyone reusing the
artwork must consider its owners' applicable terms separately from this project's
source license.

## Provenance

- Source application: Counter-Strike 2, Steam application `730`, installed build
  `25966348`.
- Source archive: `game/csgo/pak01_dir.vpk` and its referenced numbered VPK volumes.
- Exact calibration and floor heights: `resource/overviews/*.txt`, preserved in
  `radar/config/`.
- Equipment silhouettes: `panorama/images/icons/equipment/*.vsvg_c`.
- Killfeed symbols: `panorama/images/hud/deathnotice/*.vsvg_c`.
- Additional UI symbols: `panorama/images/icons/ui/*.vsvg_c`.
- Development-only exporter: [Source 2 Viewer / ValveResourceFormat](https://github.com/ValveResourceFormat/ValveResourceFormat),
  version `20.0.6980+a06886f7d06049052d32a7381ec05523064a2ca0`.
  Its MIT license concerns that tool, not the game artwork. The tool is not shipped.
- `valve-assets.json` records each original archive entry, compiled-source SHA-256,
  source CRC-32, exported file size and SHA-256. The original SVG text is unchanged.

## Radar artwork

The retained game overview files in `radar/config/` are reference data.
The active radar catalog uses setpos.gg drawings and calibration. See
`LICENSES/setpos-minimaps.json` for their provenance and
`LICENSES/BOLTOBSERV-NOTICE.md` for the separate fallback artwork.

## Owner references

- [Counter-Strike 2](https://www.counter-strike.net/cs2)
- [Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/)
- [Valve Video Policy](https://store.steampowered.com/video_policy)

These links identify the owners' policies; this notice does not grant or assert
broader asset rights than those policies provide.

Version 0.4.4 additionally exports original ui/clock.svg and ui/hostage_rescued.svg from the same installed CS2 build, without changing their SVG text. Status/equipment/killfeed/round-result images are original SVGs; unknown or failed images retain text labels without substitute artwork.
