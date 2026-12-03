from pathlib import Path

from PIL import Image


ROOT = Path(__file__).parent
FRAME = 48
HEAD_HEIGHT = 24
LEG_START = 37


def get_frame(atlas, direction, pose):
    x, y = FRAME * pose, FRAME * direction
    return atlas.crop((x, y, x + FRAME, y + FRAME))


def share_palette(sheet, count):
    # Sample opaque art only so transparency does not consume any palette entries.
    colors = [pixel[:3] for pixel in sheet.getdata() if pixel[3]]
    samples = Image.new('RGB', (len(colors), 1))
    samples.putdata(colors)
    palette = samples.quantize(colors=count, method=Image.Quantize.MEDIANCUT, kmeans=3)
    result = sheet.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGBA')
    result.putalpha(sheet.getchannel('A'))
    return result


def main():
    original = Image.open(ROOT / 'mira-walk-before-redraw.png').convert('RGBA')
    revised = original.copy()
    for direction in range(4):
        standing = get_frame(original, direction, 0)
        head = standing.crop((0, 0, FRAME, HEAD_HEIGHT))
        for pose in (1, 2):
            frame = get_frame(original, direction, pose)
            frame.paste(head, (0, 0))
            if pose == 2 and direction in (0, 3):
                # The old straight-on poses planted the same foot twice. Reflect the
                # boot strip through the feet's center without touching the outfit.
                legs = get_frame(original, direction, 1).crop((0, LEG_START, FRAME, FRAME))
                frame.paste(legs.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (0, LEG_START))
            revised.paste(frame, (pose * FRAME, direction * FRAME))

    for color_count in (42, 64):
        share_palette(revised, color_count).save(ROOT / f'mira-walk-refined-{color_count}.png')
    revised.save(ROOT / 'mira-walk-stabilized.png')


if __name__ == '__main__':
    main()
