#!/usr/bin/env python3
"""Render the Rigvet icon (same design as site/favicon.svg) to a multi-size Windows .ico.

    python packaging/icon/make_icon.py            # -> src/Rigvet.App/Assets/rigvet.ico (+ rigvet-256.png preview)

Needs Pillow. The geometry mirrors favicon.svg (32x32 units); keep the two in sync.
"""

from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT_ICO = ROOT / "src" / "Rigvet.App" / "Assets" / "rigvet.ico"
OUT_PNG = Path(__file__).resolve().parent / "rigvet-256.png"

BG = "#0E0B14"
ACCENT = "#B14EFF"
LIGHT = "#ECE8F3"
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def render(px: int) -> Image.Image:
    """Draw at 8x and downsample for smooth edges."""
    ss = px * 8
    u = ss / 32  # one SVG unit
    img = Image.new("RGBA", (ss, ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    def box(x, y, w, h):
        return [x * u, y * u, (x + w) * u - 1, (y + h) * u - 1]

    # <rect width="32" height="32" rx="7" fill=BG/>
    d.rounded_rectangle(box(0, 0, 32, 32), radius=7 * u, fill=BG)
    # filled square, top left
    d.rounded_rectangle(box(6, 6, 9, 9), radius=2 * u, fill=ACCENT)

    # outlined squares: SVG strokes are centred on the edge (width 2 -> 1 unit outside, 1 inside)
    def outlined(x, y, colour):
        d.rounded_rectangle(box(x - 1, y - 1, 11, 11), radius=3 * u, outline=colour, width=round(2 * u))

    outlined(17, 6, ACCENT)
    outlined(6, 17, ACCENT)
    outlined(17, 17, LIGHT)
    return img.resize((px, px), Image.LANCZOS)


def main() -> None:
    images = [render(s) for s in SIZES]
    OUT_ICO.parent.mkdir(parents=True, exist_ok=True)
    images[-1].save(OUT_ICO, format="ICO", sizes=[(s, s) for s in SIZES], append_images=images[:-1])
    images[-1].save(OUT_PNG)
    print(f"wrote {OUT_ICO.relative_to(ROOT)} ({OUT_ICO.stat().st_size} bytes) and {OUT_PNG.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
