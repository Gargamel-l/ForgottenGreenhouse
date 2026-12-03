import sys
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw


ART = Path(__file__).with_name("Art")


def import_map(source, target, width):
    with Image.open(source) as art:
        new_size = width, round(art.height * width / art.width)
        art.convert("RGB").resize(new_size, Image.Resampling.NEAREST).save(ART / target)


def import_sprite(source, target, height):
    with Image.open(source) as art:
        sprite = art.convert("RGBA")
        alpha = sprite.getchannel("A").point(lambda value: 255 if value >= 128 else 0)
        sprite.putalpha(alpha)
        sprite = sprite.crop(alpha.getbbox())
        size = round(sprite.width * height / sprite.height), height
        sprite.resize(size, Image.Resampling.NEAREST).save(ART / target)


def import_mira_walk(source, target="mira-walk.png"):
    frame_size = 48
    foot_padding = 4
    atlas = Image.new("RGBA", (frame_size * 3, frame_size * 4))
    with Image.open(source) as art:
        sheet = art.convert("RGBA")
        for row in range(4):
            frames = []
            for column in range(3):
                cell = sheet.crop(
                    (sheet.width * column // 3, sheet.height * row // 4,
                     sheet.width * (column + 1) // 3, sheet.height * (row + 1) // 4)
                )
                alpha = cell.getchannel("A").point(lambda value: 255 if value >= 128 else 0)
                pixels = alpha.load()
                xs = [x for x in range(cell.width) if sum(bool(pixels[x, y]) for y in range(cell.height)) > 3]
                ys = [y for y in range(cell.height) if sum(bool(pixels[x, y]) for x in range(cell.width)) > 3]
                if not xs or not ys:
                    raise ValueError(f"Empty Mira frame at row {row + 1}, column {column + 1}")
                cell.putalpha(alpha)
                frames.append(cell.crop((xs[0], ys[0], xs[-1] + 1, ys[-1] + 1)))

            scale = 39 / frames[0].height
            for column, frame in enumerate(frames):
                size = (round(frame.width * scale), round(frame.height * scale))
                if not (0 < size[0] <= frame_size - 4 and 0 < size[1] <= frame_size - foot_padding):
                    raise ValueError(f"Mira frame would exceed its atlas cell at row {row + 1}, column {column + 1}")
                frame = frame.resize(size, Image.Resampling.NEAREST)
                left = column * frame_size + (frame_size - size[0]) // 2
                top = (row + 1) * frame_size - foot_padding - size[1]
                atlas.paste(frame, (left, top))
    atlas.save(ART / target)


def import_mira_portraits(sources):
    height = 720
    padding = 12
    figures = []
    for source in sources:
        with Image.open(source) as art:
            figure = art.convert("RGBA")
            alpha = figure.getchannel("A")
            if alpha.getextrema()[0] > 12:
                raise ValueError(f"Mira's portrait needs a transparent background: {source}")
            figure.putalpha(alpha.point(lambda value: value if value > 12 else 0))
            content = alpha.point(lambda value: 255 if value >= 128 else 0).getbbox()
            if content is None:
                raise ValueError(f"Empty Mira portrait: {source}")
            figure = figure.crop(content)
            size = (round(figure.width * height / figure.height), height)
            figures.append(figure.resize(size, Image.Resampling.NEAREST))

    width = max(figure.width for figure in figures) + padding * 2
    for season, figure in zip(("spring", "summer", "fall", "winter", "swimsuit"), figures):
        canvas = Image.new("RGBA", (width, height + padding * 2))
        canvas.paste(figure, ((width - figure.width) // 2, padding))
        canvas.save(ART / f"mira-portrait-{season}.png")


def silhouette(figure):
    alpha = figure.getchannel("A")
    if alpha.getextrema()[0] > 12:
        raise ValueError("Mira's dialogue art needs transparency")
    outline = alpha.point(lambda value: 255 if value >= 128 else 0).getbbox()
    if outline is None:
        raise ValueError("Empty Mira expression cell")
    figure.putalpha(alpha.point(lambda value: value if value > 12 else 0))
    return figure.crop(outline)


def import_mira_emotion_sheet(outfit, neutral_file, expression_sheet):
    width, height = 420, 480
    with Image.open(neutral_file) as image:
        figures = [silhouette(image.convert("RGBA"))]
    with Image.open(expression_sheet) as image:
        sheet = image.convert("RGBA")
        for row in range(2):
            for column in range(3):
                cell = sheet.crop((
                    column * sheet.width // 3, row * sheet.height // 2,
                    (column + 1) * sheet.width // 3, (row + 1) * sheet.height // 2
                ))
                figures.append(silhouette(cell))

    atlas = Image.new("RGBA", (width * 4, height * 2))
    for emotion, figure in enumerate(figures):
        scale = min((width - 16) / figure.width, (height - 16) / figure.height)
        scaled = figure.resize((round(figure.width * scale), round(figure.height * scale)), Image.Resampling.NEAREST)
        x = emotion % 4 * width + (width - scaled.width) // 2
        y = (emotion // 4 + 1) * height - 8 - scaled.height
        atlas.paste(scaled, (x, y))
    atlas.save(ART / f"mira-emotions-{outfit}.png")


def import_mira_emotions(sources, halloween_idle):
    for outfit, source in zip(("spring", "summer", "fall", "winter", "swimsuit", "halloween"), sources):
        neutral_file = halloween_idle if outfit == "halloween" else ART / f"mira-portrait-{outfit}.png"
        import_mira_emotion_sheet(outfit, neutral_file, source)


def forest_trail():
    image = Image.new("RGBA", (88, 60))
    d = ImageDraw.Draw(image)
    d.polygon([(26, 4), (48, 4), (52, 10), (51, 17), (57, 26), (62, 38),
               (63, 44), (73, 53), (84, 57), (49, 57), (42, 48), (34, 45),
               (29, 37), (31, 29), (25, 18), (24, 10)], fill="#656443b9")
    d.polygon([(30, 7), (44, 5), (48, 17), (54, 25), (57, 36), (63, 44),
               (71, 50), (75, 55), (52, 55), (45, 49), (35, 41),
               (34, 31), (30, 19), (27, 12)], fill="#826e49dc")
    d.polygon([(33, 10), (42, 8), (46, 22), (52, 28), (55, 39), (61, 47),
               (66, 52), (53, 51), (44, 44), (40, 40), (38, 29), (33, 20)], fill="#967b50d7")
    rng = Random(46)
    for _ in range(42):
        x, y = rng.randrange(24, 75), rng.randrange(4, 57)
        if image.getpixel((x, y))[3] > 90:
            d.line((x, y, x + rng.randrange(1, 4), y),
                   fill=rng.choice(("#a58b60b2", "#7c694dcc", "#685f45aa", "#b3a07a8c")))
    for x, y in ((61, 45), (65, 49)):
        d.line((x - 2, y - 3, x, y, x + 2, y - 2), fill="#576845", width=2)
        d.point((x, y - 3), fill="#94a15f")
    image.save(ART / "forest-trail.png")


def forest_sign():
    size = 48, 43
    post = Image.new("RGBA", size)
    d = ImageDraw.Draw(post)
    d.polygon([(14, 38), (28, 37), (38, 40), (34, 42), (16, 42), (10, 40)], fill="#26322063")
    d.polygon([(20, 18), (27, 18), (26, 39), (23, 41), (19, 39)], fill="#704a34", outline="#372721")
    d.line((21, 24, 21, 38), fill="#a36d43", width=2)
    d.line((24, 26, 24, 39), fill="#53392b")
    for x, y in ((16, 40), (28, 41), (30, 39)):
        d.line((x - 2, y - 4, x, y, x + 2, y - 3), fill="#4a5b35", width=2)
        d.point((x - 2, y - 4), fill="#869555")
    d.point((14, 37), fill="#d5cd7c")

    arrow = Image.new("RGBA", size)
    d = ImageDraw.Draw(arrow)
    d.polygon([(2, 4), (38, 4), (38, 2), (47, 13), (38, 25), (38, 22), (2, 22), (0, 20), (0, 6)],
              fill="#96603b", outline="#35251e", width=2)
    d.polygon([(3, 6), (38, 6), (39, 5), (44, 13), (39, 20), (3, 20)],
              fill="#ae7649")
    d.line((3, 6, 37, 6), fill="#ce945d")
    d.line((39, 5, 43, 11), fill="#c88a56")
    d.line((3, 19, 38, 19, 43, 14), fill="#7e4c34")
    d.line((4, 8, 10, 8), fill="#bd8353")
    d.line((28, 10, 38, 10), fill="#bd8353")
    d.point((5, 10), fill="#69432b")
    d.point((38, 9), fill="#63412b")

    glyphs = {
        "К": ("101", "110", "100", "110", "101"),
        "О": ("111", "101", "101", "101", "111"),
        "Р": ("110", "101", "110", "100", "100"),
        "А": ("010", "101", "111", "101", "101"),
        "Н": ("101", "101", "111", "101", "101"),
        "Ж": ("10101", "01110", "00100", "01110", "10101"),
        "Е": ("111", "100", "110", "100", "111"),
    }
    for caption, left, top in (("К", 20, 7), ("ОРАНЖЕРЕЕ", 3, 13)):
        for letter in caption:
            for y, row in enumerate(glyphs[letter]):
                for x, dot in enumerate(row):
                    if dot == "1":
                        d.point((left + x, top + y), fill="#f3d9ac")
            left += len(glyphs[letter][0]) + 1

    # Rotate the painted board at higher resolution to retain its single-pixel lettering.
    scale = 4
    side_margin, top_margin = 2, 9
    enlarged = (size[0] * scale, size[1] * scale)
    canvas = ((size[0] + 2 * side_margin) * scale, (size[1] + top_margin) * scale)
    origin = (side_margin * scale, top_margin * scale)
    joint = ((side_margin + 24) * scale, (top_margin + 13) * scale)
    image = Image.new("RGBA", canvas)
    image.paste(post.resize(enlarged, Image.Resampling.NEAREST), origin)
    board = Image.new("RGBA", canvas)
    board.paste(arrow.resize(enlarged, Image.Resampling.NEAREST), origin)
    image.alpha_composite(board.rotate(-35, resample=Image.Resampling.NEAREST, center=joint))
    image.save(ART / "forest-sign.png")


if __name__ == "__main__":
    ART.mkdir(exist_ok=True)
    if sys.argv[1] == "--forest-trail":
        forest_trail()
        forest_sign()
    elif sys.argv[1] == "--grounds-and-lantern":
        grounds, lantern = map(Path, sys.argv[2:])
        import_map(grounds, "grounds.png", 576)
        import_sprite(lantern, "lantern.png", 42)
    elif sys.argv[1] == "--seasons":
        spring, fall, winter = map(Path, sys.argv[2:])
        import_map(spring, "grounds-spring.png", 576)
        import_map(fall, "grounds-fall.png", 576)
        import_map(winter, "grounds-winter.png", 576)
    elif sys.argv[1] == "--mira-portraits":
        spring, summer, fall, winter, swimsuit = map(Path, sys.argv[2:])
        import_mira_portraits((spring, summer, fall, winter, swimsuit))
    elif sys.argv[1] == "--mira-emotions":
        spring, summer, fall, winter, swimsuit, halloween, idle = map(Path, sys.argv[2:])
        import_mira_emotions((spring, summer, fall, winter, swimsuit, halloween), idle)
    elif sys.argv[1] == "--mira-wedding":
        idle, expressions, walk = map(Path, sys.argv[2:])
        import_mira_emotion_sheet("wedding", idle, expressions)
        import_mira_walk(walk, "mira-walk-wedding.png")
    else:
        grounds, hall, flowers, mira = map(Path, sys.argv[1:])
        import_map(grounds, "grounds.png", 576)
        import_map(hall, "hall.png", 432)
        import_sprite(flowers, "moonflowers.png", 26)
        import_mira_walk(mira)
        forest_trail()
        forest_sign()
