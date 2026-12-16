"""Rebuild the M11-D.1 regional sprites from the original generated sheets.

Run from the repository root with Pillow installed:
    python Docs/M11_Build_Regional_Environment.py
The source sheets in Docs/M11_Environment_Sources are retained for provenance.
"""

from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont, ImageOps


ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / "Docs" / "M11_Environment_Sources"
OUTPUT = ROOT / "Assets" / "_Project" / "Art" / "Environment" / "Resources" / "RegionalEnvironments"
SPRITES = ("Castle", "Entrance", "Tree", "Rock", "Crystal", "Brush")


def save_cutouts(region):
    sheet = Image.open(SOURCES / f"{region}_objects.png").convert("RGBA")
    assert sheet.size == (1024, 1536)
    folder = OUTPUT / region
    folder.mkdir(parents=True, exist_ok=True)
    for index, name in enumerate(SPRITES):
        x, y = (index % 2) * 512, (index // 2) * 512
        cell = sheet.crop((x, y, x + 512, y + 512))
        threshold = cell.getchannel("A").point(lambda value: 255 if value > 80 else 0)
        box = threshold.getbbox()
        if box is None:
            raise ValueError(f"Missing {region} {name}")
        box = (max(0, box[0] - 10), max(0, box[1] - 10),
               min(512, box[2] + 10), min(512, box[3] + 10))
        cell.crop(box).save(folder / f"{name}.png", optimize=True)


def soften_tile_edges(image, band=24):
    """Pair opposite edge colors so a repeated tile has no hard edge seam."""
    image = image.copy()
    width, height = image.size
    pixels = image.load()
    for distance in range(band):
        weight = .5 * (1 - distance / band)
        left, right = distance, width - 1 - distance
        for y in range(height):
            a, b = pixels[left, y], pixels[right, y]
            pixels[left, y] = tuple(round(a[c] * (1 - weight) + b[c] * weight) for c in range(3))
            pixels[right, y] = tuple(round(b[c] * (1 - weight) + a[c] * weight) for c in range(3))
    for distance in range(band):
        weight = .5 * (1 - distance / band)
        top, bottom = distance, height - 1 - distance
        for x in range(width):
            a, b = pixels[x, top], pixels[x, bottom]
            pixels[x, top] = tuple(round(a[c] * (1 - weight) + b[c] * weight) for c in range(3))
            pixels[x, bottom] = tuple(round(b[c] * (1 - weight) + a[c] * weight) for c in range(3))
    return image


def save_textures(region):
    sheet = Image.open(SOURCES / f"{region}_terrain.png").convert("RGB")
    width, height = sheet.size
    half = height // 2
    side = min(width, half)
    left = (width - side) // 2
    folder = OUTPUT / region
    folder.mkdir(parents=True, exist_ok=True)
    for index, name in enumerate(("Ground", "Road")):
        top = index * half + (half - side) // 2
        tile = sheet.crop((left, top, left + side, top + side))
        tile = tile.resize((512, 512), Image.Resampling.LANCZOS)
        if name == "Road":
            # Narrow LineRenderer ribbons amplify source stone seams into bands.
            # Keep the painted material while reducing local contrast at phone size.
            tile = tile.filter(ImageFilter.GaussianBlur(4))
            tile = ImageEnhance.Contrast(tile).enhance(.52 if region == "frostlands" else .65)
            across_width_average = tile.resize((512, 1), Image.Resampling.BOX)
            across_width_average = across_width_average.resize((512, 512), Image.Resampling.BILINEAR)
            tile = Image.blend(tile, across_width_average, .5)
        if region == "ashlands" and name == "Road":
            # Keep the authored route readable against volcanic ground at phone scale.
            tile = ImageEnhance.Brightness(tile).enhance(1.45)
        soften_tile_edges(tile).save(folder / f"{name}.png", optimize=True)


def save_greenlands_ground():
    source = ROOT / "Assets" / "_Project" / "Art" / "Prototype" / "Resources" / "M11Prototype" / "Grass.png"
    tile = Image.open(source).convert("RGB")
    tile = ImageEnhance.Color(tile).enhance(.76)
    tile = ImageEnhance.Brightness(tile).enhance(.83)
    folder = OUTPUT / "greenlands"
    folder.mkdir(parents=True, exist_ok=True)
    soften_tile_edges(tile).save(folder / "Ground.png", optimize=True)


def save_comparison():
    canvas = Image.new("RGB", (1380, 840), (22, 27, 32))
    draw = ImageDraw.Draw(canvas)
    try:
        font = ImageFont.truetype("arial.ttf", 26)
        small = ImageFont.truetype("arial.ttf", 18)
    except OSError:
        font = ImageFont.load_default()
        small = font
    prototype = ROOT / "Assets" / "_Project" / "Art" / "Prototype" / "Resources" / "M11Prototype"
    for column, region in enumerate(("greenlands", "frostlands", "ashlands")):
        x = column * 460 + 20
        assets = OUTPUT / region
        draw.text((x, 18), region.capitalize(), font=font, fill=(235, 226, 207))
        ground = Image.open(assets / "Ground.png").convert("RGB")
        canvas.paste(ImageOps.fit(ground, (420, 380)), (x, 60))
        road_path = prototype / "Road.png" if region == "greenlands" else assets / "Road.png"
        road = Image.open(road_path).convert("RGB")
        canvas.paste(ImageOps.fit(road, (420, 82)), (x, 440))
        draw.text((x + 8, 465), "ROAD", font=small, fill=(255, 245, 225))
        for name, anchor, size in (
            ("Castle", (x + 125, 540), (170, 195)),
            ("Entrance", (x + 16, 625), (120, 125)),
            ("Tree", (x + 295, 630), (110, 130)),
        ):
            path = prototype / f"{name}.png" if region == "greenlands" else assets / f"{name}.png"
            sprite = Image.open(path).convert("RGBA")
            sprite.thumbnail(size, Image.Resampling.LANCZOS)
            canvas.paste(sprite, anchor, sprite)
        draw.text((x + 6, 785), "Ground / road / structures", font=small, fill=(205, 207, 206))
    canvas.save(ROOT / "Docs" / "M11_Regional_Comparison.png", optimize=True)


if __name__ == "__main__":
    save_greenlands_ground()
    for region in ("frostlands", "ashlands"):
        save_cutouts(region)
        save_textures(region)
    save_comparison()
