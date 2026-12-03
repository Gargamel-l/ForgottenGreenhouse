from pathlib import Path
from random import Random

from PIL import Image, ImageDraw


ART = Path(__file__).with_name("Art")
WIDTH, HEIGHT = 480, 320
INK = "#33263a"
SHADOW = "#514943"
COPPER = "#bc8361"
GOLD = "#efd190"


def flower(draw, x, y, petal, size=2):
    draw.line((x - size, y, x + size, y), fill=petal, width=2)
    draw.line((x, y - size, x, y + size), fill=petal, width=2)
    draw.point((x, y), fill="#f5dd96")


def leaves(draw, x, y, variation, blooming):
    tall = 10 + variation % 11
    green = ("#486949", "#39735d", "#427443", "#62763f")[variation % 4]
    light = ("#a3b558", "#83b48c", "#78a958", "#b4ae57")[variation % 4]
    draw.line((x, y, x + 1, y - tall), fill=green, width=2)
    for side in (-1, 1):
        tip = (x + side * (6 + variation % 3), y - tall + 4)
        draw.polygon([(x, y - 3), tip, (tip[0], tip[1] + 4), (x, y - 1)], fill=green)
        draw.line((x + side, y - 4, tip[0], tip[1] + 1), fill=light)
    if blooming:
        petal = ("#edc6df", "#f7efd1", "#c5b5ef", "#f3b797")[variation % 4]
        draw.ellipse((x - 3, y - tall - 4, x + 5, y - tall + 4), fill="#664f68")
        flower(draw, x + 1, y - tall, petal, 2 + variation % 2)


def planter(draw, x, y, w, h, seed, blooming):
    rng = Random(seed)
    draw.rectangle((x + 2, y + 5, x + w + 5, y + h + 8), fill=SHADOW)
    draw.rectangle((x, y, x + w, y + h + 4), fill="#503934", outline=INK, width=2)
    draw.rectangle((x + 1, y + 1, x + w - 1, y + h - 1), fill="#a86e4a", outline="#d4a46c", width=2)
    draw.rectangle((x + 5, y + 4, x + w - 5, y + h - 7), fill="#503b3b", outline="#73513e")
    for _ in range(w * h // 45):
        cx, cy = rng.randint(x + 7, x + w - 7), rng.randint(y + 6, y + h - 7)
        draw.line((cx, cy, cx + rng.randint(0, 2), cy), fill=rng.choice(("#694a3d", "#61453d", "#795640")))
    for row in range(y + 17, y + h - 5, 9):
        for column in range(x + 11, x + w - 7, 12):
            variation = rng.randrange(28)
            shift = rng.randrange(-2, 3)
            occupied = rng.random() < 0.57
            if blooming or occupied:
                leaves(draw, column + shift, row, variation, blooming)
    draw.line((x + 3, y + h - 5, x + w - 3, y + h - 5), fill="#e0b781")
    for joint in range(x + 12, x + w, 19):
        draw.line((joint, y + h - 4, joint, y + h + 1), fill="#644039")
        draw.point((joint - 3, y + h - 3), fill="#ddb27b")


def lantern(draw, x, y):
    draw.line((x, y - 10, x, y), fill=COPPER, width=2)
    draw.rounded_rectangle((x - 5, y, x + 5, y + 13), 2, fill="#634b4a", outline=INK)
    draw.rectangle((x - 3, y + 3, x + 3, y + 10), fill=GOLD)
    draw.rectangle((x - 1, y + 4, x + 1, y + 9), fill="#fff0c3")
    draw.line((x - 2, y + 13, x + 2, y + 13), fill=COPPER)


def vine(draw, x, y, direction, seed):
    rng = Random(seed)
    for step in range(0, 27, 3):
        cx, cy = x + direction * step, y + (step * step // 52)
        draw.line((cx, cy, cx + direction * 4, cy + 3), fill="#4b5b39", width=2)
        if rng.random() < 0.84:
            draw.ellipse((cx - 4, cy - 3, cx + 3, cy + 1), fill=rng.choice(("#7b8b4e", "#9b9e54", "#537044")))
            draw.line((cx - 2, cy - 2, cx + 1, cy - 2), fill="#b5b66b")
        if rng.random() < 0.3:
            flower(draw, cx + 3, cy + 3, "#dac4e3", 1)


def room(blooming):
    image = Image.new("RGB", (WIDTH, HEIGHT), "#251e2e")
    d = ImageDraw.Draw(image)
    rng = Random(308)
    d.polygon([(23, 307), (13, 290), (13, 70), (35, 20), (112, 11), (373, 11),
               (449, 22), (467, 69), (467, 295), (451, 307)], fill="#382834")
    d.rectangle((32, 69, 447, 291), fill="#797762")
    for y in range(76, 289, 14):
        for x in range(34, 455, 24):
            dx = x - 12 if (y - 76) % 28 else x
            left, right = max(34, dx), min(446, dx + 23)
            if left >= right:
                continue
            color = rng.choice(("#aaa087", "#a69e81", "#b8ad92", "#b3a58a", "#aaa383", "#b0a789"))
            d.rectangle((left, y, right, y + 12), fill=color, outline="#8e826d")
            d.line((left + 1, y + 1, right - 1, y + 1), fill="#cabda1")
            d.line((left + 2, y + 10, right - 1, y + 10), fill="#9c8d76")
            if rng.randrange(5) == 0:
                d.line((left, y + 7, min(left + 4, right), y + 7), fill="#84905c", width=2)

    # Each bay has a different pattern of foliage behind the glass.
    d.rectangle((29, 63, 450, 82), fill="#8b5b47", outline=INK, width=2)
    d.rectangle((36, 20, 443, 65), fill="#83aaa0", outline="#5b5d52", width=2)
    for x in range(43, 437, 45):
        d.polygon([(x, 64), (x, 40), (x + 8, 30), (x + 19, 23), (x + 30, 30),
                   (x + 39, 40), (x + 39, 64)], fill="#7caca6", outline="#524739", width=2)
        d.polygon([(x + 3, 59), (x + 3, 40), (x + 19, 26), (x + 19, 59)], fill="#9fc4b0")
        for shift in (5, 14, 23, 31):
            leaf = rng.randint(46, 55)
            d.polygon([(x + shift - 3, 62), (x + shift, leaf), (x + shift + 4, 62)], fill="#6b9581")
        d.line((x + 19, 25, x + 19, 63), fill="#79634d", width=2)
        d.line((x + 2, 48, x + 37, 48), fill="#655a45", width=2)
        d.line((x + 3, 43, x + 13, 35), fill="#d6ddbd")
    d.line((31, 66, 450, 66), fill="#4b352e", width=4)
    d.line((31, 64, 450, 64), fill="#d7a777", width=2)
    d.line((34, 78, 444, 78), fill="#543b35", width=3)
    d.line((34, 75, 444, 75), fill="#b17955")
    for x in (37, 130, 220, 265, 355, 440):
        d.rectangle((x - 3, 22, x + 3, 77), fill="#935d45", outline="#4b392e")
        d.line((x - 1, 24, x - 1, 74), fill="#d3a076")
    for x, y, direction in ((45, 29, 1), (153, 25, -1), (357, 24, 1), (437, 40, -1), (188, 69, -1)):
        vine(d, x, y, direction, x)
    for x in (50, 169, 312, 434):
        lantern(d, x, 72)
    d.ellipse((229, 35, 252, 58), fill="#4d5341", outline=COPPER, width=2)
    d.ellipse((235, 40, 246, 53), fill=GOLD)
    d.ellipse((241, 39, 249, 49), fill="#4d5341")

    # Terracotta walkway, garden beds and a narrow workbench.
    d.rectangle((213, 107, 266, 290), fill="#98695b", outline="#76534a", width=2)
    for y in range(111, 288, 13):
        d.rectangle((216, y, 263, y + 11), fill=rng.choice(("#bf8c6e", "#c49274", "#b68169")), outline="#af775f")
        d.line((218, y + 1, 260, y + 1), fill="#d8ab86")
        d.line((231 + y % 8, y + 2, 231 + y % 8, y + 9), fill="#ad765d")
    for x, y, w, h, seed in ((57, 128, 105, 33, 5), (57, 208, 105, 33, 53),
                            (318, 128, 105, 33, 85), (318, 208, 105, 33, 194)):
        planter(d, x, y, w, h, seed, blooming)
    d.rectangle((350, 81, 415, 105), fill="#70503b", outline=INK, width=2)
    d.rectangle((350, 77, 415, 98), fill="#b2825b", outline="#7b573e", width=2)
    d.line((354, 80, 411, 80), fill="#d8ad75", width=2)
    for x in (355, 378, 400):
        d.line((x, 91, x + 11, 91), fill="#9f6a49")
    # A mug and a stack of seed packets next to the journal.
    d.rectangle((355, 84, 362, 92), fill="#ded1a4", outline="#7f654a")
    d.arc((360, 84, 367, 88), 272, 90, fill="#f1e4bf", width=2)
    d.ellipse((356, 83, 361, 86), fill="#715747")
    d.rectangle((401, 85, 410, 93), fill="#e4c093", outline="#8f6950")
    d.line((404, 88, 407, 88), fill="#ad835f")
    for x in (353, 409):
        d.rectangle((x, 98, x + 3, 105), fill="#5b3c43")
    # Pipes and the round valve in the west alcove.
    pipe = "#d6a766" if blooming else "#a8835f"
    d.line([(43, 85), (43, 240), (57, 240)], fill="#705145", width=7)
    d.line([(43, 85), (43, 240), (57, 240)], fill=pipe, width=3)
    d.line([(43, 153), (57, 153)], fill=pipe, width=3)
    d.line([(43, 176), (73, 176), (73, 188)], fill=pipe, width=3)
    d.ellipse((65, 180, 81, 196), fill="#6f403b", outline=pipe, width=2)
    d.line((69, 188, 77, 188), fill=pipe, width=2)
    d.line((73, 184, 73, 192), fill=pipe, width=2)
    if blooming:
        for x, y in ((59, 149), (55, 221), (90, 106), (395, 188), (360, 254), (179, 128), (298, 216)):
            flower(d, x, y, "#edd1b3")
    for x in (33, 447):
        d.rectangle((x - 5, 75, x + 5, 290), fill="#946a4e", outline="#50382f", width=2)
        d.line((x - 2, 78, x - 2, 285), fill="#c99369")
        for y in (111, 165, 224, 282):
            d.rectangle((x - 6, y, x + 6, y + 5), fill="#765540", outline="#513a31")
    for lo, hi in ((30, 211), (268, 450)):
        d.rectangle((lo, 287, hi, 302), fill="#6d4b41", outline="#4a3332", width=2)
        d.rectangle((lo + 2, 286, hi - 1, 291), fill="#aa7956", outline="#755142")
        for x in range(lo + 12, hi, 23):
            d.line((x, 292, x, 299), fill="#563d35")
        d.line((lo + 3, 287, hi - 3, 287), fill="#cb996d")
    d.rectangle((215, 288, 265, 298), fill="#b29576", outline="#6b5348", width=2)
    d.rectangle((218, 297, 262, 305), fill="#936f5a", outline="#5c4640")
    d.line((221, 298, 259, 298), fill="#c79d7c")
    return image


def objects():
    gate = Image.new("RGBA", (46, 49))
    d = ImageDraw.Draw(gate)
    d.ellipse((3, 38, 43, 48), fill="#1d263991")
    d.rounded_rectangle((6, 2, 39, 43), 11, fill="#263a43", outline=INK, width=2)
    d.rounded_rectangle((10, 6, 35, 42), 8, fill="#53756f", outline=COPPER, width=2)
    d.rectangle((10, 24, 35, 42), fill="#473b4b", outline="#9c7464")
    d.line((22, 7, 22, 40), fill="#bc916a")
    d.line((11, 18, 34, 18), fill="#bb9975")
    d.rectangle((23, 29, 25, 31), fill=GOLD)
    d.rectangle((6, 42, 39, 45), fill="#6f535a", outline=INK)
    for x, y in ((5, 36), (37, 37), (10, 11), (36, 14)):
        d.line((x, y - 3, x - 1, y + 2), fill="#769b73", width=2)
        flower(d, x + 1, y - 1, "#e6bbd2")
    gate.save(ART / "gate.png")

    book = Image.new("RGBA", (20, 15))
    d = ImageDraw.Draw(book)
    d.polygon([(1, 5), (10, 2), (18, 5), (18, 11), (10, 14), (1, 11)], fill=INK)
    d.polygon([(2, 5), (10, 3), (17, 5), (17, 9), (10, 12), (2, 9)], fill="#9f7896")
    d.line((10, 4, 10, 10), fill="#5e4b68")
    d.line((3, 9, 10, 12, 17, 9), fill="#e3c6ab")
    flower(d, 14, 7, "#ebc9a3", 1)
    book.save(ART / "journal.png")


if __name__ == "__main__":
    ART.mkdir(exist_ok=True)
    room(False).save(ART / "room.png")
    room(True).save(ART / "room-restored.png")
    objects()
    # A tight head crop is used by the vanilla quest panel's portrait slot.
    portrait = Image.open(ART / "mira-portrait.png").convert("RGBA")
    portrait.crop((109, 23, 430, 344)).resize((88, 88), Image.Resampling.NEAREST).save(ART / "mira-quest.png")
