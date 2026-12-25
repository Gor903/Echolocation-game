#!/usr/bin/env python3
"""Store icon, feature graphic, launcher and notification icons in the game's Sonar look.

Needs Pillow. Run from the repo root:  python3 docs/publishing/art/make-store-art.py
Writes the store art to the artifacts folder (ECHOLOCATION_ARTIFACTS, else
~/Desktop/games/game-artifacts/EchoLocation) and the launcher icons to Assets/Icons
(wired in ProjectSettings.asset; an adaptive icon lists its background first,
and without the foreground Unity puts its own logo there).
"""

import math
import os
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
ART = Path(os.environ.get("ECHOLOCATION_ARTIFACTS")
           or Path.home() / "Desktop" / "games" / "game-artifacts" / "EchoLocation") / "store-art"
ICONS = ROOT / "Assets" / "Icons"
FONTS = ROOT / "Assets" / "Resources" / "Fonts"

# Sonar palette (Assets/Game/SonarStyle.cs).
GROUND = (4, 7, 11)
TEXT = (230, 247, 251)
CYAN = (63, 224, 240)
GOLD = (255, 211, 107)
MUTED = (143, 166, 173)

SS = 4  # supersampling


def star_points(cx, cy, outer, inner, rot=0.0):
    pts = []
    for i in range(8):
        r = outer if i % 2 == 0 else inner
        a = rot + i * math.pi / 4 - math.pi / 2
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def glow(layer, radius):
    return Image.alpha_composite(layer.filter(ImageFilter.GaussianBlur(radius)), layer)


def radial_mask(size, cx, cy, r_full, r_zero):
    """1 inside r_full, fading to 0 at r_zero: the echo's reach."""
    w, h = size
    mask = Image.new("L", size, 0)
    px = mask.load()
    for y in range(h):
        for x in range(w):
            d = math.hypot(x - cx, y - cy)
            t = 1.0 if d <= r_full else max(0.0, 1.0 - (d - r_full) / (r_zero - r_full))
            px[x, y] = int(255 * t * t)
    return mask


def scene(size, centre, scale, walls, exit_at, transparent=False):
    """The motif: a star calling out, rings spreading, walls lit as far as the echo reached."""
    w, h = size[0] * SS, size[1] * SS
    cx, cy = centre[0] * SS, centre[1] * SS
    s = scale * SS
    base = Image.new("RGBA", (w, h), (0, 0, 0, 0) if transparent else GROUND + (255,))

    # Walls, faded by distance from the caller.
    wall_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(wall_layer)
    for line in walls:
        pts = [(cx + x * s, cy + y * s) for x, y in line]
        d.line(pts, fill=CYAN + (255,), width=max(1, int(0.045 * s)), joint="curve")
    small = (w // 8, h // 8)
    mask = radial_mask(small, cx / 8, cy / 8, 1.25 * s / 8, 2.35 * s / 8).resize((w, h), Image.BILINEAR)
    alpha = Image.composite(wall_layer.getchannel("A"), Image.new("L", (w, h), 0), mask)
    wall_layer.putalpha(alpha)
    base = Image.alpha_composite(base, glow(wall_layer, 0.06 * s))

    # Rings: the wave front and the two before it.
    ring_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(ring_layer)
    for r, a, wd in ((0.55, 235, 0.05), (0.95, 150, 0.04), (1.35, 80, 0.032)):
        rr = r * s
        d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), outline=CYAN + (a,), width=max(1, int(wd * s)))
    base = Image.alpha_composite(base, glow(ring_layer, 0.05 * s))

    # The exit: a small warm star.
    if exit_at is not None:
        ex, ey = cx + exit_at[0] * s, cy + exit_at[1] * s
        ex_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(ex_layer).polygon(star_points(ex, ey, 0.17 * s, 0.05 * s), fill=GOLD + (255,))
        base = Image.alpha_composite(base, glow(ex_layer, 0.08 * s))

    # The player: a four-pointed star with a halo.
    halo = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hr = 0.32 * s
    ImageDraw.Draw(halo).ellipse((cx - hr, cy - hr, cx + hr, cy + hr), fill=CYAN + (120,))
    base = Image.alpha_composite(base, halo.filter(ImageFilter.GaussianBlur(0.16 * s)))
    st = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(st).polygon(star_points(cx, cy, 0.3 * s, 0.075 * s), fill=TEXT + (255,))
    base = Image.alpha_composite(base, glow(st, 0.04 * s))
    return base


# A room in units of the scene's scale, caller at (0, 0).
ICON_WALLS = [
    [(-1.55, -1.55), (1.55, -1.55), (1.55, 1.55), (-1.55, 1.55), (-1.55, -1.55)],
    [(0.55, -1.55), (0.55, -0.75)],
    [(-1.55, 0.7), (-0.8, 0.7)],
]

FEATURE_WALLS = [
    [(-2.6, -1.5), (1.0, -1.5), (1.0, -0.4)],
    [(1.0, 0.4), (1.0, 1.5), (-2.6, 1.5), (-2.6, -1.5)],
    [(1.0, -0.4), (2.4, -0.4)],
    [(1.0, 0.4), (2.4, 0.4)],
    [(-1.3, 1.5), (-1.3, 0.6)],
]


def notification_icon(size):
    """The star inside its first ring. Android keeps only the alpha, so it is plain white."""
    n = size * 8
    c = n / 2
    alpha = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(alpha)
    r = 0.96 * c
    d.ellipse((c - r, c - r, c + r, c + r), outline=255, width=int(0.11 * c))
    d.polygon(star_points(c, c, 0.66 * c, 0.19 * c), fill=255)
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(alpha.resize((size, size), Image.LANCZOS))
    return out


def save(img, path, size, opaque=True):
    out = img.resize(size, Image.LANCZOS)
    if opaque:
        out = out.convert("RGB")
    path.parent.mkdir(parents=True, exist_ok=True)
    out.save(path, optimize=True)
    print(f"wrote {path} {out.size[0]}x{out.size[1]}")


def spaced(draw, xy, text, font, fill, tracking):
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=font, fill=fill)
        x += draw.textlength(ch, font=font) + tracking


def spaced_width(draw, text, font, tracking):
    return sum(draw.textlength(ch, font=font) for ch in text) + tracking * (len(text) - 1)


def main():
    # Store icon and legacy launcher icon: the same 512 picture.
    icon = scene((512, 512), (256, 256), 128, ICON_WALLS, (1.0, -1.0))
    save(icon, ART / "store-icon-512.png", (512, 512))
    save(icon, ICONS / "legacy-icon-512.png", (512, 512))

    # Adaptive icon: the motif inside the central safe zone, on a solid ground layer.
    fg = scene((432, 432), (216, 216), 74, ICON_WALLS, (1.0, -1.0), transparent=True)
    save(fg, ICONS / "adaptive-foreground.png", (432, 432), opaque=False)
    save(Image.new("RGBA", (432, 432), GROUND + (255,)), ICONS / "adaptive-background.png", (432, 432), opaque=False)

    # The small picture in a notification.
    save(notification_icon(96), ICONS / "notification-star.png", (96, 96), opaque=False)

    # Feature graphic: the motif on the left, the name on the right.
    w, h = 1024, 500
    feat = scene((w, h), (300, 250), 112, FEATURE_WALLS, (1.9, 0.0))
    d = ImageDraw.Draw(feat)
    title = ImageFont.truetype(str(FONTS / "SpaceGrotesk-Medium.ttf"), 64 * SS)
    sub = ImageFont.truetype(str(FONTS / "JetBrainsMono-Medium.ttf"), 20 * SS)
    tx = 565 * SS
    tw = spaced_width(d, "ECHOLOCATION", title, 3 * SS)
    scale = min(1.0, (w - 40 - 565) * SS / tw)
    if scale < 1.0:
        title = ImageFont.truetype(str(FONTS / "SpaceGrotesk-Medium.ttf"), int(64 * SS * scale))
    spaced(d, (tx, 196 * SS), "ECHOLOCATION", title, TEXT + (255,), 3 * SS)
    spaced(d, (tx + 4 * SS, 286 * SS), "FIND THE EXIT BY EAR", sub, CYAN + (255,), 5 * SS)
    save(feat, ART / "feature-graphic-1024x500.png", (w, h))
    return 0


if __name__ == "__main__":
    sys.exit(main())
