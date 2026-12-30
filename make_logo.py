# -*- coding: utf-8 -*-
"""Generate the 503token desktop status widget logo and multi-size Windows icon."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = Path(__file__).resolve().parent
S = 1024

def lerp_color(a, b, t):
    return tuple(int(round(a[i] * (1 - t) + b[i] * t)) for i in range(3))

def make_mask(size, inset, radius):
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle((inset, inset, size - 1 - inset, size - 1 - inset), radius=radius, fill=255)
    return m

def diagonal_gradient(size, c_top, c_bottom):
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    t = (xx + yy) / (2.0 * (size - 1))
    out = np.empty((size, size, 3), dtype=np.uint8)
    for i in range(3):
        out[:, :, i] = (c_top[i] * (1 - t) + c_bottom[i] * t).astype(np.uint8)
    return Image.fromarray(out, "RGB").convert("RGBA")

# Deep midnight square with a soft teal glow, matching the widget's dark UI.
img = diagonal_gradient(S, (18, 31, 55), (7, 13, 26))
glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((40, 40, 760, 760), fill=(20, 184, 166, 36))
glow = glow.filter(ImageFilter.GaussianBlur(165))
img = Image.alpha_composite(img, glow)

# Rounded-square silhouette.
outer = make_mask(S, 26, 224)
img.putalpha(outer)

# Thin cyan-to-emerald rim for a crisp app-icon silhouette.
rim = Image.new("RGBA", (S, S), (0, 0, 0, 0))
rim_pixels = np.empty((S, S, 4), dtype=np.uint8)
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
t = np.clip((xx + (S - yy)) / (2.0 * (S - 1)), 0, 1)
c1 = np.array([34, 211, 238], dtype=np.float32)   # cyan
c2 = np.array([52, 211, 153], dtype=np.float32)   # emerald
for i in range(3):
    rim_pixels[:, :, i] = (c1[i] * (1 - t) + c2[i] * t).astype(np.uint8)
rim_pixels[:, :, 3] = 205
rim = Image.fromarray(rim_pixels, "RGBA")
# Use a simpler ring mask so the gradient shows only between the outer silhouettes.
inner_mask = make_mask(S, 53, 197)
ring_mask = Image.composite(Image.new("L", (S, S), 0), Image.new("L", (S, S), 235), inner_mask)
ring_mask = Image.eval(ring_mask, lambda v: v if v else 0)
# Build the ring mask: outer silhouette minus the inner rounded rectangle.
ring_mask = outer.copy()
inner = Image.new("L", (S, S), 0)
ImageDraw.Draw(inner).rounded_rectangle((53, 53, S - 54, S - 54), radius=197, fill=255)
ring_mask = Image.eval(ring_mask, lambda v: v)
ring_mask = Image.composite(Image.new("L", (S, S), 0), ring_mask, inner)
rim.putalpha(ring_mask)
img = Image.alpha_composite(img, rim)

# Bold geometric "503" wordmark with a soft shadow for depth.
try:
    font = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", 330)
    try:
        font.set_variation_by_name("Bold")
    except Exception:
        pass
except Exception:
    font = ImageFont.truetype(r"C:\Windows\Fonts\segoeuib.ttf", 326)
text = "503"
bbox = font.getbbox(text)
tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
tx = (S - tw) // 2 - bbox[0]
ty = 410 - th // 2 - bbox[1]

shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
sd = ImageDraw.Draw(shadow)
sd.text((tx, ty + 14), text, font=font, fill=(0, 0, 0, 190))
shadow = shadow.filter(ImageFilter.GaussianBlur(18))
img = Image.alpha_composite(img, shadow)

word = Image.new("RGBA", (S, S), (0, 0, 0, 0))
wd = ImageDraw.Draw(word)
wd.text((tx, ty), text, font=font, fill=(248, 250, 252, 255))
img = Image.alpha_composite(img, word)

# Three status lamps: amber (available), emerald (idle / safe to power off), red (do not touch).
lamps = [(414, 748, (245, 158, 11)), (512, 748, (16, 185, 129)), (610, 748, (239, 68, 68))]
lamp_glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
lg = ImageDraw.Draw(lamp_glow)
for x, y, c in lamps:
    lg.ellipse((x - 46, y - 46, x + 46, y + 46), fill=c + (120,))
lamp_glow = lamp_glow.filter(ImageFilter.GaussianBlur(24))
img = Image.alpha_composite(img, lamp_glow)
ld = ImageDraw.Draw(img)
for x, y, c in lamps:
    ld.ellipse((x - 31, y - 31, x + 31, y + 31), fill=c + (255,))
    ld.ellipse((x - 16, y - 19, x + 3, y - 1), fill=tuple(min(255, int(v * 1.24 + 24)) for v in c) + (205,))

# Clip highlights back to the rounded square and save master artwork.
img.putalpha(outer)
img.save(OUT / "logo.png")

# Make the master preview on a neutral dark backdrop for inspection.
backdrop = Image.new("RGBA", (S, S), (7, 13, 26, 255))
backdrop.alpha_composite(img)
backdrop.convert("RGB").save(OUT / "logo-preview.png")

# Multi-resolution Windows icon.
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
img.save(OUT / "app.ico", format="ICO", sizes=[(s, s) for s in sizes])
print("saved", OUT / "logo.png", OUT / "logo-preview.png", OUT / "app.ico")
print("sizes:", sizes)
