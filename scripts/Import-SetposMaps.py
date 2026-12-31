"""Import pinned setpos.gg vector maps in the established radar style, retaining path geometry.

python scripts/Import-SetposMaps.py --source artifacts/upstream/setpos-minimaps
python scripts/Import-SetposMaps.py --check
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / "src/BasicHud/wwwroot"
REVISION = "6176dd632803196da4ea1036b31217f655fb4631"
UPSTREAM = "https://github.com/setposgg/cs2-minimaps"
INVENTORY = ROOT / "LICENSES/setpos-minimaps.json"
CATALOG = WEB / "assets/radar/catalog.json"
NAMES = {"italy": "cs_italy", "office": "cs_office", "cobblestone": "de_cbble"}
# Labels follow the actual site outlines in the pinned drawings, in drawing order.
SITES = {"mirage": "AB", "dust2": "AB", "anubis": "AB", "inferno": "BA",
         "ancient": "AB", "nuke": "A", "nuke-lower": "B", "cache": "AB",
         "cobblestone": "AB", "overpass": "AB", "train": "BA",
         "vertigo": "AB", "vertigo-lower": "", "office": "", "italy": ""}
# Visible source bounds after removing the lower drawing's upper-floor ghost.
# Measured at 1024px from the pinned, styled vectors; no floor geometry is cropped.
COMPOSITES = {
    "de_nuke": [(61, 274, 937, 498), (491, 322, 244, 445)],
    "de_vertigo": [(126, 159, 693, 669), (148, 371, 591, 475)],
}
NS = "http://www.w3.org/2000/svg"
ET.register_namespace("", NS)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def save(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


def paint(match):
    # Shift the entire floor/ramp tonal range by the same amount. Preserve
    # cover shades, fine lines, shadow gradients and all stroke widths.
    kind, value = match.groups()
    if value == "#d6d9de":
        value = "#ffffff"
    elif len(value) == 7 and 0x51 <= int(value[1:3], 16) <= 0x62:
        rgb = bytes.fromhex(value[1:])
        value = "#" + bytes(c - old + new for c, old, new in zip(
            rgb, bytes.fromhex("515257"), bytes.fromhex("263246"))).hex()
    return f'{kind}="{value}"'


def site_underlay(zoned, count):
    # Plain has no zones. Reuse only the closed plant-area clips from the
    # sibling SVG, beneath the original stairs, crates, details and outlines.
    clips = {e.attrib["id"]: e for e in zoned.iter(f"{{{NS}}}clipPath")}
    areas = []
    for group in zoned.iter(f"{{{NS}}}g"):
        if "clip-path" not in group.attrib or not len(group):
            continue
        color = group[0].get("fill", "")
        if not re.fullmatch(r"#[0-9a-f]{6}", color):
            continue
        r, g, b = bytes.fromhex(color[1:])
        if r > b > g and r - g >= 30:
            clip = clips[group.attrib["clip-path"][5:-1]]
            assert len(clip) == 1 and clip[0].tag == f"{{{NS}}}path"
            areas.append(f'<path d="{clip[0].attrib["d"]}" fill="#5a1f2e" fill-rule="evenodd" stroke="#9a0912" stroke-width="1.6"/>')
    assert len(areas) == count, (len(areas), count)
    return "".join(areas)


def validate_svg(text):
    root = ET.fromstring(text)
    assert root.attrib.get("viewBox") == "0 0 1024 1024"
    allowed = {"svg", "title", "defs", "clipPath", "path", "g", "linearGradient", "stop", "pattern", "rect", "circle"}
    for element in root.iter():
        assert element.tag.split("}")[-1] in allowed, element.tag
        for key, value in element.attrib.items():
            assert not key.lower().startswith("on")
            assert "href" not in key.lower() or value.startswith("#")
            assert all(ref.startswith("#") for ref in re.findall(r"url\(([^)]+)\)", value))
    return root


def site_centers(root, name):
    paths = [e for e in root.iter() if e.attrib.get("stroke") == "#e0555f"]
    assert len(paths) == len(SITES[name]), name
    result = []
    for label, element in zip(SITES[name], paths):
        d = element.attrib["d"]
        assert not re.search(r"[B-KN-Yac-z]", d), "Expected absolute polygon / arc commands"
        points = []
        for command, values in re.findall(r"([MLAZ])([^MLAZ]*)", d):
            numbers = list(map(float, re.findall(r"-?\d+(?:\.\d+)?", values)))
            if command == "A":
                assert len(numbers) % 7 == 0
                points.extend((numbers[i + 5], numbers[i + 6]) for i in range(0, len(numbers), 7))
            else:
                assert len(numbers) % 2 == 0
                points.extend(zip(numbers[::2], numbers[1::2]))
        xs, ys = zip(*points)
        result.append({"label": label, "x": round((min(xs) + max(xs)) / 2048, 6),
                       "y": round((min(ys) + max(ys)) / 2048, 6)})
    return result


def combined_map(key, name, layers):
    bounds = COMPOSITES[key]
    margin, gap = 16, 32
    root = ET.Element(f"{{{NS}}}svg", {"width": "1024", "height": "1024", "viewBox": "0 0 1024 1024", "fill": "none"})
    ET.SubElement(root, f"{{{NS}}}title").text = f"{name} upper and lower floors — minimaps by setpos.gg"
    root.append(ET.Comment(" CC BY 4.0; sOU palette and shared-canvas arrangement. "))
    # Vertically separate the floors without shifting the world X axis.
    left = min(x for x, _, _, _ in bounds)
    right = max(x + w for x, _, w, _ in bounds)
    scale = min((1024 - margin * 2) / (right - left), (1024 - margin * 2 - gap) / sum(b[3] for b in bounds))
    ox = (1024 - (left + right) * scale) / 2
    top = margin
    for layer, (_, y, _, height) in zip(layers, bounds):
        oy = top - y * scale
        layer.update(canvasScale=round(scale, 12), canvasX=round(ox / 1024, 12), canvasY=round(oy / 1024, 12))
        text = (WEB / layer["image"]).read_text(encoding="utf-8")
        text = re.sub(r'id="([^"]+)"', lambda m: f'id="{layer["id"]}-{m[1]}"', text)
        text = re.sub(r'url\(#([^)]+)\)', lambda m: f'url(#{layer["id"]}-{m[1]})', text)
        source = ET.fromstring(text)
        group = ET.SubElement(root, f"{{{NS}}}g", {"transform": f"translate({ox:.9f} {oy:.9f}) scale({scale:.12f})", "data-floor": layer["id"]})
        for child in list(source):
            if child.tag == f"{{{NS}}}title":
                continue
            if layer["id"] == "lower" and child.tag == f"{{{NS}}}path" and child.attrib.get("fill-opacity") == ".22":
                continue  # The other floor is already fully visible in its own part of the canvas.
            group.append(child)
        top += height * scale + gap
    image = f"assets/radar/{key}_combined.svg"
    path = WEB / image
    path.write_text(ET.tostring(root, encoding="unicode") + "\n", encoding="utf-8", newline="\n")
    return image, {"path": image, "derivedFrom": [l["image"] for l in layers], "sha256": sha(path.read_bytes())}


def check():
    inventory = json.loads(INVENTORY.read_text(encoding="utf-8"))
    assert inventory["revision"] == REVISION
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    assert sha(CATALOG.read_bytes()) == inventory["catalogSha256"]
    assert len(inventory["files"]) == 17
    assert {m["map"] for m in catalog["maps"] if "compositeImage" in m} == set(COMPOSITES)
    assert all(f["source"].endswith("-plain.svg") for f in inventory["files"] if "source" in f)
    for item in inventory["files"]:
        path = WEB / item["path"]
        assert sha(path.read_bytes()) == item["sha256"], item["path"]
        validate_svg(path.read_text(encoding="utf-8"))
    expected = {item["path"] for item in inventory["files"]}
    actual = {layer["image"] for m in catalog["maps"] for layer in m["layers"]}
    actual.update(m["compositeImage"] for m in catalog["maps"] if "compositeImage" in m)
    assert expected == actual
    assert sha((ROOT / "LICENSES/SETPOS-CC-BY-4.0.txt").read_bytes()) == inventory["licenseSha256"]
    print("PASS 13 setpos.gg maps / 15 plain layers / 2 shared-canvas radars, pinned hashes and calibration")


def run(source):
    revision = subprocess.check_output(["git", "-C", str(source), "rev-parse", "HEAD"], text=True).strip()
    assert revision == REVISION, "Checkout the pinned source revision first"
    assert subprocess.run(["git", "-C", str(source), "diff", "--quiet", "HEAD", "--", "LICENSE", "maps.json", "maps"]).returncode == 0, "Source files must match the pinned commit"
    metadata = json.loads((source / "maps.json").read_text(encoding="utf-8"))
    assert len(metadata) == 13
    maps = []
    files = []
    for slug, entry in metadata.items():
        key = NAMES.get(slug, "de_" + slug)
        calibration = entry["calibration"]
        layers = []
        threshold = entry["lower"]["belowZ"] if key in COMPOSITES else None
        for lower, floor in [(False, entry)] + ([(True, entry["lower"])] if key in COMPOSITES else []):
            origin = floor["files"]["dark"]["plainSvg"]
            zone_source = floor["files"]["dark"]["svg"]
            zone_data = (source / zone_source).read_bytes()
            zoned = validate_svg(zone_data)
            original = (source / origin).read_bytes()
            text = original.decode("utf-8")
            stem = Path(origin).stem.removesuffix("-plain")
            geometry = validate_svg(text)
            sites = site_centers(zoned, stem)
            text = re.sub(r'\b(fill|stroke|stop-color)="(#[0-9a-fA-F]{3}(?:[0-9a-fA-F]{3})?)"', paint, text)
            # The plain layer must differ only in color before adding bombsites.
            assert re.sub(r'#[0-9a-f]{6}', '#', text) == re.sub(r'#[0-9a-f]{6}', '#', original.decode("utf-8"))
            areas = site_underlay(zoned, len(sites))
            floor_rect = '<path d="M0 0H1024V1024H0Z" fill="#263246"/>'
            assert text.count(floor_rect) == 1
            text = text.replace(floor_rect, floor_rect + areas)
            text = text.replace("\n", "\n<!-- Minimaps by setpos.gg (https://setpos.gg); CC BY 4.0; sOU palette adaptation. -->\n", 1)
            adapted = validate_svg(text)
            assert len(list(adapted.iter())) == len(list(geometry.iter())) + len(sites)
            image = "assets/radar/" + key + ("_lower" if lower else "") + ".svg"
            target = WEB / image
            target.write_text(text, encoding="utf-8", newline="\n")
            files.append({"path": image, "source": origin, "sourceSha256": sha(original),
                          "siteSource": zone_source, "siteSourceSha256": sha(zone_data), "sha256": sha(target.read_bytes())})
            layers.append({"id": "lower" if lower else "main", "image": image,
                           "width": calibration["radarSize"], "height": calibration["radarSize"],
                           "posX": calibration["posX"], "posY": calibration["posY"], "scale": calibration["scale"],
                           "minZ": None if lower else threshold, "maxZ": threshold if lower else None, "sites": sites})
        record = {"map": key, "name": entry["name"], "sites": layers[0]["sites"], "layers": layers}
        if key in COMPOSITES:
            record["compositeImage"], derived = combined_map(key, entry["name"], layers)
            files.append(derived)
        maps.append(record)
        if slug == "cobblestone":
            maps.append({"map": "de_cobblestone", "name": entry["name"], "sites": layers[0]["sites"], "layers": layers})
    save(CATALOG, {"schemaVersion": 1, "maps": sorted(maps, key=lambda m: m["map"])})
    license_path = ROOT / "LICENSES/SETPOS-CC-BY-4.0.txt"
    license_path.write_bytes((source / "LICENSE").read_bytes())
    save(INVENTORY, {"upstream": UPSTREAM, "revision": REVISION, "credit": "Minimaps by setpos.gg (https://setpos.gg)",
                     "license": "CC-BY-4.0", "licenseSha256": sha(license_path.read_bytes()),
                     "changes": "Plain SVGs with HUD floor/wall colors and plant zones from the corresponding zoned SVGs. Original geometry, line weights and calibration retained. Train uses only the main drawing. Nuke and Vertigo combine both floors without duplicating the upper silhouette.",
                     "catalogSha256": sha(CATALOG.read_bytes()), "files": files})
    check()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    if args.check:
        check()
    elif args.source:
        run(args.source.resolve())
    else:
        parser.error("Use --source or --check")
