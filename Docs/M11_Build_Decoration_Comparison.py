"""Build an asset close-up comparison; this is not a Unity Game View capture."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / "Docs" / "M11_Environment_Sources"
RUNTIME = ROOT / "Assets" / "_Project" / "Art" / "Environment" / "Resources" / "RegionalEnvironments"
PROTOTYPE = ROOT / "Assets" / "_Project" / "Art" / "Prototype" / "Resources" / "M11Prototype"
canvas = Image.new("RGB", (1280, 1170), "#181d22")
draw = ImageDraw.Draw(canvas)
try:
    font = ImageFont.truetype("arial.ttf", 22)
except OSError:
    font = ImageFont.load_default()


def place(sprite, x, y, w=280, h=255):
    sprite = ImageOps.contain(sprite.convert("RGBA"), (w, h), Image.Resampling.LANCZOS)
    canvas.paste(sprite, (x + (w - sprite.width) // 2, y + h - sprite.height), sprite)


for row, region in enumerate(("greenlands", "frostlands", "ashlands")):
    top = row * 390
    terrain = Image.open(RUNTIME / region / "Ground.png").convert("RGB")
    for col in range(4):
        tile = ImageOps.fit(terrain, (290, 300))
        tile = Image.blend(tile, Image.new("RGB", tile.size, "#131920"), .22)
        canvas.paste(tile, (15 + col * 315, top + 55))
    draw.text((16, top + 13), region.capitalize(), font=font, fill="#f2e9d8")
    for col, label in enumerate(("Tree before", "Tree after", "Rock before", "Rock after")):
        draw.text((20 + col * 315, top + 355), label, font=font, fill="#e9e4dc")
    if region == "greenlands":
        old_tree = Image.open(PROTOTYPE / "Tree.png")
        old_rock = Image.open(PROTOTYPE / "Rock.png")
    else:
        sheet = Image.open(SOURCES / f"{region}_objects.png")
        old_tree = sheet.crop((0, 512, 512, 1024))
        old_rock = sheet.crop((512, 512, 1024, 1024))
    place(old_tree, 20, top + 80)
    place(Image.open(RUNTIME / region / "Tree.png"), 335, top + 80)
    place(old_rock, 650, top + 80)
    place(Image.open(RUNTIME / region / "Rock.png"), 965, top + 80)

canvas.save(ROOT / "Docs" / "M11_Decoration_Before_After.png", optimize=True)
