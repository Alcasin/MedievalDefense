"""Extract original M11-D.1.1 decoration sheets into Unity-ready sprite cutouts.

Run from any directory with Pillow: python Docs/M11_Build_Decoration_Polish.py
The source sheets remain in Docs/M11_Environment_Sources for reproducibility.
"""

from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / "Docs" / "M11_Environment_Sources"
OUTPUT = ROOT / "Assets" / "_Project" / "Art" / "Environment" / "Resources" / "RegionalEnvironments"

SHEETS = {
    "greenlands": ("Tree", "Bush", "Rock", "Flowers", "TreeAlt", "RockBush"),
    "frostlands": ("Tree", "TreeAlt", "Rock", "Crystal", "Brush", "RockIce"),
    "ashlands": ("Tree", "Rock", "RockAlt", "Brush", "RockRidge", "RockScrub"),
}
CELL_TRIMS = {
    # These source cells include detached fragments from the adjoining row.
    ("greenlands", "Rock"): (0, 0, 512, 445),
    ("frostlands", "Rock"): (0, 60, 512, 512),
    ("frostlands", "Crystal"): (0, 60, 512, 512),
}


def save_cell(image, box, path):
    cell = image.crop(box).convert("RGBA")
    alpha = cell.getchannel("A")
    # The generator leaves a near-transparent colored matte in some cells.
    alpha = alpha.point(lambda value: 0 if value < 12 else value)
    cell.putalpha(alpha)
    opaque = alpha.point(lambda value: 255 if value > 80 else 0).getbbox()
    if opaque is None:
        raise ValueError(f"No visible art in {path}")
    pad = 8
    crop = (max(0, opaque[0] - pad), max(0, opaque[1] - pad),
            min(cell.width, opaque[2] + pad), min(cell.height, opaque[3] + pad))
    path.parent.mkdir(parents=True, exist_ok=True)
    cell.crop(crop).save(path, optimize=True)


for region, names in SHEETS.items():
    sheet = Image.open(SOURCES / f"{region}_decorations_polish.png")
    if sheet.size != (1024, 1536):
        raise ValueError(f"Unexpected {region} sheet size: {sheet.size}")
    for index, name in enumerate(names):
        x, y = (index % 2) * 512, (index // 2) * 512
        left, top, right, bottom = CELL_TRIMS.get((region, name), (0, 0, 512, 512))
        save_cell(sheet, (x + left, y + top, x + right, y + bottom),
                  OUTPUT / region / f"{name}.png")

obstacles = Image.open(SOURCES / "ashlands_obstacles_polish.png")
if obstacles.size != (1254, 1254):
    raise ValueError(f"Unexpected obstacle sheet size: {obstacles.size}")
for name, box in {
    "ObstacleCompact": (0, 0, 470, 490),
    "ObstacleWide": (475, 0, 1254, 490),
    "ObstacleTall": (0, 495, 475, 1254),
}.items():
    save_cell(obstacles, box, OUTPUT / "ashlands" / f"{name}.png")
