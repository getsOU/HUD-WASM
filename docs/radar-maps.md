# Radar map artwork

Minimaps by [setpos.gg](https://setpos.gg), from
[cs2-minimaps](https://github.com/setposgg/cs2-minimaps/tree/6176dd632803196da4ea1036b31217f655fb4631),
revision `6176dd632803196da4ea1036b31217f655fb4631`, under CC BY 4.0.
The upstream credit-only waiver is described in its README. The full license
and per-file source/adaptation hashes ship in `LICENSES/SETPOS-CC-BY-4.0.txt`
and `LICENSES/setpos-minimaps.json`.

The HUD bundles all thirteen maps and fifteen plain drawings: Ancient, Anubis,
Cache, Cobblestone, Dust II, Inferno, Italy, Mirage, Nuke, Office, Overpass,
Train and Vertigo. Train uses its main drawing at all heights. Two additional
composite SVGs show both floors of Nuke and Vertigo on a single radar canvas. Cobblestone
accepts `de_cbble` and `de_cobblestone`, including the existing workshop route
format. Ancient has a single entry, `de_ancient`.

The importer starts from the dark `-plain.svg` files. It shifts floor and ramp
tones to the HUD slate palette (`#263246` base) and changes wall paint to white.
The original stroke widths, shading, cover, gradients, clipping and paths
are preserved. Plain drawings omit zones, so the importer takes plant-area
clips and site label positions from the corresponding zoned SVGs. Muted red
plant areas sit beneath the original details. All drawings keep the transparent
1024-square viewBox and source calibration.
No raster resampling is applied.
Static SVGs contain no scripts, embedded foreign documents or external URLs.
No additional runtime dependency or remote asset request is needed.

## Calibration and floors

Every drawing uses its own source calibration from upstream `maps.json`:

```text
xPercent = (worldX - posX) / (scale * 1024) * 100
yPercent = (posY - worldY) / (scale * 1024) * 100
```

Each positioned object chooses its own floor: strictly below Z -495 on Nuke
or 11700 on Vertigo means lower. The exact boundary means upper.
Both drawings are always visible in separate upper/lower parts of the same
radar canvas. Their original world calibration is identical. The layer's
`canvasScale`, `canvasX` and `canvasY` then place the normalized source point:

```text
canvasXPercent = sourceXPercent * canvasScale + 100 * canvasX
canvasYPercent = sourceYPercent * canvasScale + 100 * canvasY
```

The composite SVG contains the same transforms. Native marker coordinates
are checked against these actual SVG group matrices in the packaged browser
suite, including two players at identical XY coordinates on different floors.
The observer selects neither the drawing nor the positions of other objects.
Changing observer floors leaves the overview, sites, marker positions and
ongoing movement unchanged. Only an object actually changing floors cuts its
previous movement trajectory instead of sweeping between drawings.

Both levels share the same scale and X offset. Identical world coordinates
line up vertically. Site labels use their own floor transform. The composite
omits the lower drawing's faint duplicate upper silhouette because the full
upper drawing is already visible. All walkable geometry is retained.

Player, dropped-bomb, grenade, smoke, fire and flash positions all use their
own Z-selected floor transform. World-sized effects also incorporate its
canvas scale. Existing marker appearance, altitude scaling, source preference,
colors, direction and animation stay unchanged. Fresh HLAE supplies the same
coherent player/grenade frame as before, with the established GSI fallback.
An explicitly calibrated panel image still takes priority. Retained Boltobserv
images and calibration remain available as a load-error fallback; their old
split offsets are not applied to setpos drawings.

## Updating the import

Clone upstream to an ignored working directory, check out the exact revision
listed in `scripts/Import-SetposMaps.py`, then run:

```powershell
python scripts/Import-SetposMaps.py --source artifacts/upstream/setpos-minimaps
python scripts/Import-SetposMaps.py --check
```

The importer requires a clean source checkout and verifies the commit before
reading assets. It applies the established flat style, retains source SVG path data and
uses supplied origin/scale/floor metadata. It builds shared-canvas drawings
and corresponding per-floor transforms, generates site labels and records
plain, zoned and adapted SVG hashes. The `--check` path verifies the imported files,
license, safe SVG subset, complete drawing set and catalog without a network
connection or source checkout. CI runs this check alongside native projection
tests, actual packaged portrait-map rendering and the radar motion tests.
