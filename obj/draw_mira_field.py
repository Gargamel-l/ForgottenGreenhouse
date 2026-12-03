from pathlib import Path

from PIL import Image, ImageDraw


PALETTE = {
    'ink': '#312538', 'deep': '#493240', 'plum': '#67455d', 'lilac': '#8b607f',
    'hair': '#ae7d9d', 'hairlight': '#cc9eb7', 'glint': '#e6bfd0',
    'skinshade': '#a95d50', 'skin': '#d88f66', 'skinlight': '#edb582',
    'bronze': '#a66b42', 'gold': '#e5b874', 'creamshade': '#baa482',
    'cream': '#e0cfac', 'ivory': '#f5e1bd', 'forest': '#414a38',
    'olive': '#616a43', 'sage': '#82864e', 'leaf': '#aaa36a',
    'wingdark': '#57564c', 'wing': '#777459', 'winglight': '#a69a6e',
    'mark': '#c5ab95', 'rim': '#af8494', 'wingtip': '#796173', 'boot': '#794c3b', 'bootlight': '#ad7351',
    'pink': '#d77b91', 'eye': '#fff0d3',
}


class Frame:
    def __init__(self):
        self.image = Image.new('RGBA', (48, 48))
        self.draw = ImageDraw.Draw(self.image)

    def points(self, coordinates):
        return [(24 + x, y) for x, y in coordinates]

    def poly(self, fill, *coordinates, outline=None):
        self.draw.polygon(self.points(coordinates), fill=PALETTE[fill],
                          outline=PALETTE[outline] if outline else None)

    def line(self, fill, *coordinates):
        self.draw.line(self.points(coordinates), fill=PALETTE[fill])

    def dot(self, fill, *coordinates):
        self.draw.point(self.points(coordinates), fill=PALETTE[fill])


def antennas(frame, side=False, rear=False):
    f = frame
    # Each antenna narrows from a feathery edge to a single dark stem.
    if side:
        f.poly('deep', (-4, 12), (-6, 8), (-6, 6), (-3, 4), (0, 4), (3, 6),
               (0, 6), (-2, 8), (-1, 11), outline='ink')
        f.line('hair', (-5, 6), (-3, 5), (-1, 5), (1, 6))
        f.poly('hairlight', (-3, 13), (-7, 10), (-11, 9), (-13, 10), (-13, 8),
               (-11, 6), (-6, 6), (-3, 8), (-1, 11), outline='ink')
        f.line('glint', (-12, 8), (-10, 7), (-8, 7), (-6, 8))
        f.dot('hair', (-11, 8), (-8, 8), (-7, 9), (-4, 10))
        return

    f.poly('hairlight', (-3, 13), (-6, 10), (-8, 8), (-11, 8), (-14, 10),
           (-14, 8), (-13, 6), (-10, 4), (-7, 5), (-4, 8), (-1, 12), outline='ink')
    f.poly('hair', (1, 12), (4, 8), (7, 5), (10, 4), (13, 6), (14, 8),
           (14, 10), (11, 8), (8, 8), (6, 10), (4, 12), outline='ink')
    f.line('glint', (-13, 8), (-11, 6), (-10, 5), (-8, 6), (-7, 7))
    f.line('hairlight', (6, 8), (8, 6), (10, 5), (12, 7), (13, 8))
    f.dot('hair', (-12, 7), (-10, 7), (-8, 7), (-5, 9), (-4, 10))
    if not rear:
        f.dot('glint', (8, 7))


def wings(f, side=False, rear=False):
    if side:
        f.poly('wingdark', (0, 23), (5, 22), (9, 25), (12, 30), (13, 34),
               (10, 37), (5, 36), (1, 33), (-1, 29), outline='ink')
        f.poly('wing', (1, 24), (5, 23), (8, 26), (10, 30), (10, 34), (7, 35), (3, 32))
        f.line('winglight', (5, 26), (6, 28), (8, 29), (9, 32))
        f.poly('wingtip', (9, 31), (11, 32), (12, 34), (10, 36), (7, 35), (8, 33))
        f.line('rim', (8, 33), (9, 33), (10, 34), (12, 34))
        f.dot('mark', (7, 30), (6, 31), (7, 32), (8, 31))
        return

    end = 39 if rear else 37
    f.poly('wingdark', (-2, 22), (-8, 22), (-12, 25), (-14, 29), (-16, 33),
           (-16, end - 2), (-14, end), (-11, end), (-7, end - 2), (-4, 33), (-1, 26), outline='ink')
    f.poly('wingdark', (1, 22), (7, 22), (11, 25), (14, 29), (15, 33),
           (15, end - 2), (13, end), (10, end), (6, end - 2), (3, 33), (0, 26), outline='ink')
    f.poly('wing', (-4, 23), (-8, 23), (-12, 26), (-14, 30), (-15, 33),
           (-15, end - 2), (-13, end - 1), (-11, end - 2), (-8, 33), (-5, 28))
    f.poly('wing', (4, 23), (7, 23), (10, 25), (13, 29), (14, 33),
           (13, end - 1), (10, end - 1), (6, 34), (4, 28))
    f.line('winglight', (-12, 27), (-10, 26), (-9, 25), (-7, 24))
    f.line('winglight', (7, 25), (10, 27), (12, 29))
    f.poly('wingtip', (-15, end - 3), (-12, end - 3), (-10, end - 2), (-8, end - 4), (-8, end - 2),
           (-11, end - 1), (-13, end - 1), (-15, end - 2))
    f.poly('wingtip', (14, end - 3), (11, end - 3), (9, end - 2), (7, end - 4), (7, end - 2),
           (10, end - 1), (12, end - 1), (14, end - 2))
    f.line('rim', (-15, end - 3), (-13, end - 3), (-11, end - 2), (-8, end - 4))
    f.line('rim', (14, end - 3), (12, end - 3), (10, end - 2), (7, end - 4))
    f.dot('mark', (-11, 30), (-12, 31), (-10, 31), (-11, 32),
          (10, 30), (9, 31), (11, 31), (10, 32))
    if rear:
        f.line('winglight', (-14, 34), (-12, 34), (-10, 35), (-7, 33), (-5, 33))
        f.line('winglight', (5, 33), (7, 33), (10, 35), (11, 34), (13, 34))
        f.dot('winglight', (-8, 29), (7, 29))


def front_or_back_boots(f, step, rear=False):
    for x, lead in ((-4, step == 1), (3, step == 2)):
        bottom = 43 if step == 0 or lead else 41
        f.poly('boot', (x - 2, 37), (x + 2, 37), (x + 2, bottom - 2), (x + 3, bottom - 1),
               (x + 3 if not rear else x + 2, bottom), (x - 2, bottom), (x - 2, bottom - 1), outline='ink')
        f.line('bootlight', (x - 1, bottom - 3), (x + 1, bottom - 3))
        if not rear:
            f.line('creamshade', (x - 1, bottom - 1), (x + 1, bottom - 1))


def front_body(f, step):
    f.poly('forest', (-5, 22), (4, 22), (7, 25), (7, 29), (9, 36), (7, 39),
           (-7, 39), (-9, 37), (-7, 29), (-7, 25), outline='ink')
    f.poly('olive', (-5, 25), (4, 25), (5, 28), (7, 36), (6, 38), (-6, 38), (-7, 36), (-4, 29))
    f.poly('sage', (-3, 27), (4, 27), (3, 32), (5, 36), (2, 37), (-4, 37), (-5, 36))
    f.line('olive', (-5, 29), (-3, 30), (3, 30), (5, 29))
    f.line('leaf', (-3, 31), (-3, 34), (-4, 36))
    f.line('creamshade', (-6, 38), (-4, 38), (-3, 39), (3, 39), (5, 38), (6, 38))
    f.dot('gold', (-4, 34), (3, 36), (1, 37))
    f.dot('pink', (-4, 35))
    f.line('cream', (-2, 24), (3, 24))
    f.dot('gold', (-3, 27), (3, 27))

    # Opposite arms advance with each planted boot.
    left = 1 if step == 2 else -1 if step == 1 else 0
    right = -left
    for side, swing in ((-1, left), (1, right)):
        f.poly('creamshade', (side * 5, 23), (side * 8, 24), (side * 10, 27),
               (side * (9 + swing), 31), (side * 7, 31), (side * 6, 29), (side * 5, 26), outline='deep')
        f.poly('cream', (side * 6, 24), (side * 7, 24), (side * 8, 25), (side * 9, 27),
               (side * (8 + swing), 29), (side * 7, 28), (side * 7, 26))
        f.dot('ivory', (side * 7, 25), (side * 8, 26))
        f.poly('skin', (side * (7 + swing), 29), (side * (9 + swing), 29),
               (side * (9 + swing), 31), (side * (8 + swing), 32), (side * (7 + swing), 31), outline='deep')
        f.dot('skinlight', (side * (8 + swing), 30))


def front_head(f):
    f.poly('hair', (-7, 11), (-5, 9), (4, 9), (7, 11), (8, 14), (9, 16),
           (12, 17), (11, 19), (9, 19), (8, 22), (5, 24), (-7, 24), (-10, 22),
           (-10, 20), (-12, 19), (-12, 17), (-9, 16), (-9, 13), outline='ink')
    f.poly('skinshade', (-10, 17), (-7, 17), (-7, 20), (-9, 20), outline='deep')
    f.poly('skinshade', (7, 17), (11, 17), (10, 19), (7, 20), outline='deep')
    f.poly('skinshade', (-4, 13), (3, 13), (6, 15), (7, 19), (5, 22), (3, 23), (-2, 23), (-5, 21), (-6, 17), outline='deep')
    f.poly('skin', (-4, 15), (4, 14), (6, 17), (6, 20), (4, 22), (-2, 22), (-4, 20), (-5, 17))
    f.poly('skinlight', (-3, 16), (2, 15), (3, 17), (3, 20), (2, 21), (-2, 21), (-3, 19))
    f.dot('skinlight', (-9, 18), (9, 18))
    f.line('deep', (-4, 17), (-2, 17))
    f.line('deep', (2, 17), (4, 17))
    f.dot('eye', (-4, 18), (2, 18))
    f.line('ink', (-3, 18), (-3, 19))
    f.line('ink', (3, 18), (3, 19))
    f.dot('gold', (-2, 19), (4, 19))
    f.dot('skinshade', (-4, 20), (5, 20), (0, 21))
    f.dot('deep', (1, 21))
    f.poly('lilac', (-8, 13), (-6, 10), (-2, 10), (0, 12), (-2, 15), (-5, 16),
           (-6, 17), (-6, 20), (-8, 22), (-7, 23), (-10, 22), (-10, 20), (-8, 18), outline='plum')
    f.poly('hairlight', (-8, 13), (-6, 11), (-3, 11), (-2, 12), (-4, 14), (-7, 15), (-7, 17), (-8, 18))
    f.line('glint', (-7, 13), (-5, 12), (-4, 12))
    f.line('hairlight', (-8, 19), (-9, 21), (-8, 22))
    f.poly('hair', (0, 10), (4, 10), (7, 12), (7, 15), (9, 16), (8, 17),
           (6, 16), (5, 14), (3, 14), (1, 12), outline='plum')
    f.line('hairlight', (2, 11), (5, 12), (6, 14))
    f.dot('leaf', (-9, 14), (-9, 16), (-10, 15))
    f.dot('ivory', (-8, 15), (-10, 14))
    f.dot('gold', (-9, 15), (8, 20))


def rear_head(f):
    f.poly('skinshade', (-9, 16), (-13, 17), (-11, 20), (-7, 20), outline='ink')
    f.poly('skinshade', (8, 16), (12, 17), (11, 20), (7, 20), outline='ink')
    f.dot('skin', (-11, 18), (10, 18))
    f.poly('lilac', (-8, 12), (-6, 10), (5, 10), (8, 13), (8, 18), (10, 21),
           (8, 23), (4, 23), (2, 25), (-3, 25), (-6, 23), (-9, 24), (-10, 21), (-8, 18), outline='ink')
    f.poly('hair', (-7, 13), (-5, 11), (4, 11), (7, 13), (7, 16), (6, 18), (7, 21),
           (4, 22), (1, 21), (0, 23), (-3, 22), (-4, 20), (-6, 22), (-8, 22), (-7, 18))
    f.poly('hairlight', (-6, 14), (-4, 12), (-1, 12), (0, 13), (2, 12), (4, 12),
           (6, 14), (5, 17), (3, 19), (2, 17), (2, 15), (0, 16), (-1, 19), (-3, 20), (-4, 18), (-6, 19))
    f.line('glint', (-5, 14), (-3, 13), (-2, 13))
    f.line('hair', (-5, 16), (-5, 17), (-6, 19))
    f.line('lilac', (3, 16), (3, 18), (4, 19), (4, 20))
    f.dot('leaf', (6, 16), (8, 15), (8, 17))
    f.dot('ivory', (7, 15), (8, 16))
    f.dot('gold', (7, 16))


def side_boot(f, x, bottom, near):
    f.poly('boot' if near else 'deep', (x, 36), (x + 4, 36), (x + 4, bottom - 1),
           (x + 3, bottom), (x - 3, bottom), (x - 3, bottom - 2), (x, bottom - 3), outline='ink')
    if near:
        f.line('bootlight', (x - 2, bottom - 1), (x + 3, bottom - 1))
        f.dot('gold', (x + 1, bottom - 3))


def side_body(f, step):
    f.poly('forest', (-5, 23), (3, 22), (6, 25), (7, 30), (9, 36), (7, 39),
           (-6, 39), (-8, 37), (-7, 32), (-6, 28), (-7, 25), outline='ink')
    f.poly('olive', (-4, 25), (2, 25), (5, 27), (5, 30), (7, 36), (6, 38), (-6, 38), (-6, 35), (-4, 31))
    f.poly('sage', (-5, 31), (-2, 29), (0, 32), (0, 36), (1, 38), (-5, 37), (-6, 36))
    f.line('creamshade', (-6, 37), (-4, 38), (-1, 38), (0, 39), (5, 38))
    f.line('leaf', (-3, 34), (-4, 36))
    f.dot('gold', (-3, 36), (1, 37))
    wings(f, side=True)
    hand_x = -5 if step == 1 else 1 if step == 2 else -2
    f.poly('creamshade', (-4, 24), (-1, 23), (2, 25), (2, 27), (hand_x + 2, 30),
           (hand_x - 1, 30), (-4, 28), (-5, 26), outline='deep')
    f.line('cream', (-3, 25), (-2, 24), (0, 25), (0, 27), (hand_x + 1, 29))
    f.dot('ivory', (-3, 25), (-3, 26))
    f.poly('skin', (hand_x - 1, 29), (hand_x + 2, 29), (hand_x + 2, 31),
           (hand_x, 32), (hand_x - 1, 31), outline='deep')
    f.dot('skinlight', (hand_x, 30))


def side_head(f):
    f.poly('hair', (-7, 12), (-4, 10), (3, 10), (7, 13), (8, 16), (7, 19),
           (9, 21), (8, 23), (6, 24), (3, 24), (1, 23), (-4, 24), (-7, 22),
           (-7, 20), (-9, 19), (-9, 18), (-8, 16), outline='ink')
    f.poly('skinshade', (-6, 14), (-3, 13), (0, 14), (2, 17), (1, 21), (-2, 23),
           (-5, 22), (-7, 20), (-8, 19), (-7, 17), outline='deep')
    f.poly('skin', (-6, 15), (-3, 14), (-1, 16), (0, 18), (-1, 21), (-3, 22), (-5, 21), (-6, 19), (-7, 18))
    f.line('skinlight', (-6, 18), (-5, 17), (-4, 17))
    f.line('deep', (-6, 16), (-4, 16))
    f.dot('eye', (-6, 17))
    f.line('ink', (-5, 17), (-5, 18))
    f.dot('gold', (-4, 18))
    f.dot('skinshade', (-3, 19), (-6, 20))
    f.poly('lilac', (-3, 12), (1, 11), (5, 12), (7, 15), (6, 18), (8, 20),
           (7, 22), (4, 23), (2, 21), (3, 19), (1, 17), (0, 15), outline='plum')
    f.poly('hairlight', (-3, 12), (-1, 11), (2, 11), (5, 13), (5, 15), (3, 16),
           (1, 15), (-1, 14), (-3, 15), (-5, 15), (-5, 13))
    f.line('glint', (-4, 13), (-1, 12), (1, 12), (3, 13))
    f.line('hair', (6, 19), (6, 20), (5, 21), (4, 21))
    f.poly('skin', (0, 17), (4, 16), (7, 16), (5, 19), (2, 20), outline='deep')
    f.line('skinlight', (2, 18), (5, 17))
    f.dot('gold', (3, 20), (5, 20))
    f.dot('leaf', (3, 14), (5, 13), (6, 14))
    f.dot('ivory', (5, 14), (4, 15))
    f.dot('gold', (5, 15))


def make_pose(direction, step):
    f = Frame()
    if direction == 'side':
        near_x, far_x = (0, 2) if step == 0 else (-6, 2) if step == 1 else (3, -6)
        side_boot(f, far_x, 43 if step == 2 else 41, near=False)
        side_boot(f, near_x, 41 if step == 2 else 43, near=True)
        side_body(f, step)
        antennas(f, side=True)
        side_head(f)
    else:
        front_or_back_boots(f, step, rear=direction == 'back')
        if direction == 'back':
            f.poly('forest', (-6, 23), (5, 23), (8, 30), (9, 36), (7, 39), (-7, 39), (-9, 37), (-7, 29), outline='ink')
            f.poly('olive', (-4, 26), (4, 26), (6, 36), (5, 38), (-6, 38), (-6, 35))
            f.line('creamshade', (-6, 39), (-2, 38), (1, 39), (5, 38))
            wings(f, rear=True)
            antennas(f, rear=True)
            rear_head(f)
        else:
            wings(f)
            front_body(f, step)
            antennas(f)
            front_head(f)
    return f.image


def main():
    atlas = Image.new('RGBA', (144, 192))
    for step in range(3):
        side = make_pose('side', step)
        mirror = side.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        right = Image.new('RGBA', side.size)
        right.paste(mirror, (1, 0))
        frames = (make_pose('front', step), side, right, make_pose('back', step))
        for row, frame in enumerate(frames):
            atlas.paste(frame, (48 * step, 48 * row))

    atlas.save(Path(__file__).with_name('mira-walk-draft.png'))


if __name__ == '__main__':
    main()
