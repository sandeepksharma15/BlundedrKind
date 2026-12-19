"""Render the original BlunderKind workshop tiles and chess pieces."""

from pathlib import Path
from random import Random

from PIL import Image, ImageChops, ImageColor, ImageDraw, ImageFilter


ASSETS = Path(__file__).resolve().parents[2] / "src/BlunderKind.UI/Assets/Themes"
SCALE = 4
SIZE = 100 * SCALE

TILES = {
    "parchment-slate": ("#e9dbbb", "#506475"),
    "ivory-plum": ("#efe2e5", "#73516b"),
}

PALETTES = {
    "white": ("#faeed7", "#433b36", "#936847", "#fffaf0"),
    "black": ("#263847", "#f3dbc0", "#afc3cb", "#415d70"),
}

BASE = [(30, 72), (70, 72), (73, 80), (77, 83), (77, 89), (23, 89), (23, 83), (27, 80)]
BODIES = {
    "pawn": [(43, 37), (57, 37), (59, 60), (67, 74), (33, 74), (41, 60)],
    "rook": [(25, 24), (36, 24), (36, 32), (44, 32), (44, 24), (56, 24), (56, 32),
             (64, 32), (64, 24), (75, 24), (75, 42), (66, 47), (65, 63), (69, 74),
             (31, 74), (35, 63), (34, 47), (25, 42)],
    "knight": [(29, 74), (34, 65), (41, 59), (49, 54), (50, 46), (44, 45), (37, 50),
               (25, 50), (20, 44), (27, 34), (40, 29), (42, 19), (46, 15), (52, 25),
               (61, 26), (70, 33), (77, 44), (78, 58), (73, 74)],
    "bishop": [(42, 19), (50, 13), (58, 19), (66, 30), (69, 41), (64, 49), (57, 53),
               (59, 63), (69, 74), (31, 74), (41, 63), (43, 53), (36, 49), (31, 41),
               (34, 30)],
    "queen": [(22, 29), (34, 45), (36, 24), (45, 40), (50, 16), (55, 40), (64, 24),
              (66, 45), (78, 29), (68, 58), (62, 62), (68, 74), (32, 74), (38, 62),
              (32, 58)],
    "king": [(44, 11), (56, 11), (56, 20), (65, 20), (65, 30), (56, 30), (56, 36),
             (67, 33), (76, 40), (73, 53), (62, 63), (67, 74), (33, 74), (38, 63),
             (27, 53), (24, 40), (33, 33), (44, 36), (44, 30), (35, 30), (35, 20),
             (44, 20)],
}


def points(path):
    return [(x * SCALE, y * SCALE) for x, y in path]


def silhouette(piece):
    mask = Image.new("L", (SIZE, SIZE))
    draw = ImageDraw.Draw(mask)
    draw.polygon(points(BASE), fill=255)
    draw.polygon(points(BODIES[piece]), fill=255)
    if piece == "pawn":
        draw.ellipse((37 * SCALE, 17 * SCALE, 63 * SCALE, 43 * SCALE), fill=255)
    if piece == "queen":
        for x, y in [(22, 27), (36, 22), (50, 15), (64, 22), (78, 27)]:
            draw.ellipse(((x - 4) * SCALE, (y - 4) * SCALE, (x + 4) * SCALE, (y + 4) * SCALE), fill=255)
    return mask


def piece_art(piece, palette):
    fill, outline, accent, bevel = palette
    mask = silhouette(piece)
    image = Image.new("RGBA", mask.size)
    shadow = ImageChops.offset(mask, 0, 2 * SCALE).filter(ImageFilter.GaussianBlur(1.6 * SCALE))
    image.paste("#111721", mask=shadow.point(lambda value: value * 3 // 7))
    image.paste(outline, mask=mask.filter(ImageFilter.MaxFilter(17)))
    image.paste(fill, mask=mask)

    ornament = Image.new("RGBA", mask.size)
    draw = ImageDraw.Draw(ornament)

    def line(path, color=accent, width=2):
        draw.line(points(path), fill=color, width=width * SCALE, joint="curve")

    line([(25, 83), (75, 83)])
    line([(33, 73), (67, 73)], bevel)
    if piece == "pawn":
        line([(42, 31), (44, 25), (50, 22)], bevel)
    elif piece == "rook":
        line([(33, 42), (67, 42)])
        line([(42, 49), (42, 62)], bevel)
    elif piece == "knight":
        line([(27, 43), (35, 44), (44, 38)])
        line([(65, 36), (71, 45), (72, 59)], bevel)
        draw.ellipse((43 * SCALE, 32 * SCALE, 48 * SCALE, 37 * SCALE), fill=accent)
    elif piece == "bishop":
        line([(43, 41), (58, 26)], accent, 3)
        line([(38, 48), (62, 48)])
    elif piece == "queen":
        line([(33, 55), (67, 55)])
        line([(41, 59), (59, 59)], bevel)
    elif piece == "king":
        line([(49, 15), (49, 34)], bevel)
        line([(37, 53), (50, 60), (63, 53)])
    return Image.alpha_composite(image, ornament).resize((256, 256), Image.Resampling.LANCZOS)


def tile(color, seed):
    rng = Random(seed)
    base = ImageColor.getrgb(color)
    size = 160
    grain = Image.new("L", (size, size))
    grain.putdata([rng.randint(116, 140) for _ in range(size * size)])
    fiber = Image.new("L", (20, 20))
    fiber.putdata([rng.randint(119, 137) for _ in range(400)])
    fiber = fiber.resize((size, size), Image.Resampling.BICUBIC)
    texture = Image.blend(grain, fiber, 0.6)
    return Image.merge("RGB", [texture.point(lambda value: channel + value - 128) for channel in base])


def main():
    for index, (board, colors) in enumerate(TILES.items()):
        folder = ASSETS / "Boards" / board
        folder.mkdir(parents=True, exist_ok=True)
        for shade, color in zip(("light", "dark"), colors):
            tile(color, 461 + index).save(folder / f"{shade}.png", optimize=True)

    folder = ASSETS / "PieceSets" / "workshop"
    folder.mkdir(parents=True, exist_ok=True)
    for color, palette in PALETTES.items():
        for piece in BODIES:
            piece_art(piece, palette).save(folder / f"{color}-{piece}.png", optimize=True)


if __name__ == "__main__":
    main()
