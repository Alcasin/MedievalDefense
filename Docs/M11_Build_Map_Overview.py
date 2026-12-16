"""Build a labeled, data-derived twelve-map overview (not rendered gameplay)."""

from pathlib import Path
import re
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[1]
MAPS = ROOT / "Assets/_Project/Data/M7_Campaign/Maps"
ART = ROOT / "Assets/_Project/Art/Environment/Resources/RegionalEnvironments"
PROTOTYPE = ROOT / "Assets/_Project/Art/Prototype/Resources/M11Prototype"
POINT = re.compile(r"\{x: ([-\d.]+), y: ([-\d.]+)\}")


def parse_map(path):
    source = path.read_text(encoding="utf-8")
    battlefield = source.split("  battlefield:", 1)[1].split("  routes:", 1)[0]
    geometry = [float(re.search(r"\b" + key + r": ([-\d.]+)", battlefield).group(1))
                for key in ("x", "y", "width", "height")]
    routes = source.split("  routes:", 1)[1].split("  roadHalfWidth:", 1)[0]
    paths = []
    for segment in re.split(r"  - routeId: route_[ab]\n", routes)[1:]:
        paths.append([(float(x), float(y)) for x, y in POINT.findall(segment)])
    obstacles = source.split("  obstacles:", 1)[1]
    rects = []
    for block in obstacles.split("  - serializedVersion: 2")[1:]:
        rects.append([float(re.search(r"\b" + key + r": ([-\d.]+)", block).group(1))
                      for key in ("x", "y", "width", "height")])
    return geometry, paths, rects


def paste_sprite(canvas, path, point, size):
    sprite = Image.open(path).convert("RGBA")
    sprite.thumbnail(size, Image.Resampling.LANCZOS)
    canvas.paste(sprite, (round(point[0] - sprite.width / 2), round(point[1] - sprite.height / 2)), sprite)


def build():
    width, height = 1200, 1290
    sheet = Image.new("RGB", (width, height), (22, 27, 32))
    draw = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype("arial.ttf", 20)
    except OSError:
        font = ImageFont.load_default()
    for row, region in enumerate(("greenlands", "frostlands", "ashlands")):
        for column in range(4):
            number = column + 1
            geometry, routes, obstacles = parse_map(MAPS / f"{region}_{number:02d}_map.asset")
            x, y, w, h = geometry
            left, top = column * 300 + 22, row * 430 + 40
            field_width, field_height = 256, 350
            ground = Image.open(ART / region / "Ground.png").convert("RGB")
            field = ImageOps.fit(ground, (field_width, field_height))
            road_path = PROTOTYPE / "Road.png" if region == "greenlands" else ART / region / "Road.png"
            road = ImageOps.fit(Image.open(road_path).convert("RGB"), (field_width, field_height))
            mask = Image.new("L", (field_width, field_height))
            ink = ImageDraw.Draw(mask)

            def pixel(point):
                return ((point[0] - x) / w * field_width,
                        (y + h - point[1]) / h * field_height)

            road_width = round(.5 / w * field_width)
            for route in routes:
                points = [pixel(point) for point in route]
                ink.line(points, fill=255, width=road_width, joint="curve")
                for px, py in points:
                    r = road_width / 2
                    ink.ellipse((px-r, py-r, px+r, py+r), fill=255)
            field.paste(road, (0, 0), mask)
            field_draw = ImageDraw.Draw(field)
            for bx, by, bw, bh in obstacles:
                a = pixel((bx, by + bh)); b = pixel((bx + bw, by))
                field_draw.rectangle((a[0], a[1], b[0], b[1]),
                                     fill=(70, 64, 59), outline=(178, 143, 102), width=2)
            castle = PROTOTYPE / "Castle.png" if region == "greenlands" else ART / region / "Castle.png"
            entrance = PROTOTYPE / "Entrance.png" if region == "greenlands" else ART / region / "Entrance.png"
            paste_sprite(field, castle, pixel((0, 2.6)), (45, 48))
            for route in routes:
                paste_sprite(field, entrance, pixel(route[0]), (32, 32))
            sheet.paste(field, (left, top))
            draw.text((left, top - 28), f"{region.capitalize()} {number}",
                      font=font, fill=(230, 224, 210))
    sheet.save(ROOT / "Docs/M11_Twelve_Map_Overview.png", optimize=True)


if __name__ == "__main__":
    build()
