"""The approved Good Games store layout: headline, real capture, slogan. See Good.Games/assets/templates."""
import os

from PIL import Image, ImageDraw, ImageFont

FONTS = ("/System/Library/Fonts/SFNS.ttf", "C:/Windows/Fonts/segoeui.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf")
SLOGAN = "Good games. No ads. No strings attached."


def font(size, weight):
    result = ImageFont.truetype(next(f for f in FONTS if os.path.exists(f)), round(size))
    try:
        axes = result.get_variation_axes()
        names = [a["name"].decode() if isinstance(a["name"], bytes) else a["name"] for a in axes]
        result.set_variation_by_axes([weight if n == "Weight" else a["default"] for n, a in zip(names, axes)])
    except OSError:
        pass  # not a variable font
    return result


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def background(width, height):
    """The template's two radial gradients, drawn small and enlarged because they are smooth."""
    small = Image.new("RGB", (width // 6, height // 6))
    w, h = small.size
    inner, middle, outer, glow = (0x14, 0x1A, 0x6E), (0x07, 0x0A, 0x3C), (0x05, 0x06, 0x2A), (0x9A, 0x18, 0xE0)
    pixels = []
    for y in range(h):
        for x in range(w):
            u, v = x / w, y / h
            t = min(1, ((u - .42) ** 2 + (v - .45) ** 2) ** .5 / .75)
            color = mix(inner, middle, t / .6) if t < .6 else mix(middle, outer, (t - .6) / .4)
            pixels.append(mix(color, glow, .85 * max(0, 1 - ((u - 1) ** 2 + (v - 1) ** 2) ** .5 / .6)))
    small.putdata(pixels)
    return small.resize((width, height), Image.Resampling.BICUBIC)


def fitted(draw, text, size, weight, width):
    while draw.textlength(text, font=font(size, weight)) > width:
        size *= .96
    return font(size, weight)


def render(capture, headline, target):
    """The export has the capture's own size, so the capture is only ever made smaller."""
    shot = Image.open(capture).convert("RGB")
    width, height = shot.size
    scale = height / 2868
    left = round(width * 100 / 1320)
    image = background(width, height)
    draw = ImageDraw.Draw(image)
    draw.text((left, 160 * scale), "Good Draw", font=font(44 * scale, 600), fill="#B5DAFF", anchor="ls")
    draw.text((left, 285 * scale), headline, font=fitted(draw, headline, 74 * scale, 700, width - 2 * left), fill="white", anchor="ls")
    top, bottom = 390 * scale, 2590 * scale
    ratio = min((bottom - top) / height, (width - 2 * left) / width)
    size = (round(width * ratio), round(height * ratio))
    x, y = (width - size[0]) // 2, round(top + (bottom - top - size[1]) / 2)
    radius, line = round(64 * scale), max(2, round(4 * scale))
    mask = Image.new("L", (size[0] * 2, size[1] * 2))
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0] * 2 - 1, size[1] * 2 - 1), radius * 2, fill=255)
    draw.rounded_rectangle((x - line, y - line, x + size[0] + line - 1, y + size[1] + line - 1), radius + line, fill="#6376A1")
    image.paste(shot.resize(size, Image.Resampling.LANCZOS), (x, y), mask.resize(size, Image.Resampling.LANCZOS))
    draw.text((width / 2, 2715 * scale), SLOGAN, font=fitted(draw, SLOGAN, 44 * scale, 400, width - 2 * left), fill="white", anchor="ms")
    image.save(target)
