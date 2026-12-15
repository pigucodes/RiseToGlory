"""Renders the Rise to Glory app icon (1024x1024 PNG) in the game's night-pitch palette:
a signal-yellow football rising off the centre spot under floodlight beams, readable down to 16px.
Usage: python Tools/make_icon.py <out.png>   (also writes _256/_48/_16 previews)"""
import sys, math
from PIL import Image, ImageDraw, ImageFilter

S = 4096
NIGHT, PANEL2, TRACK = (11, 20, 16), (21, 36, 28), (30, 49, 39)
CHALK, SIGNAL, INK = (238, 241, 234), (242, 214, 75), (20, 20, 12)

def px(v): return v * S / 1024
def blank(): return Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Tile
tile = blank()
ImageDraw.Draw(tile).rounded_rectangle([px(24), px(24), px(1000), px(1000)], radius=px(210), fill=NIGHT + (255,))
mask = tile.split()[3]
def clip(layer): return Image.composite(layer, blank(), mask)

# Floodlight beams fanning down from the top corners
beams = blank(); bd = ImageDraw.Draw(beams)
for x0, side in ((60, 1), (964, -1)):
    for k, spread in enumerate((150, 260)):
        bd.polygon([(px(x0), px(40)), (px(512 + side * (-spread)), px(1000)), (px(512 + side * (-spread + 170)), px(1000))],
                   fill=(242, 214, 75, 26 if k else 34))
beams = beams.filter(ImageFilter.GaussianBlur(px(18)))

# Pitch: halfway line and centre circle, chalk at low contrast
pitch = blank(); pd = ImageDraw.Draw(pitch)
pd.line([px(24), px(742), px(1000), px(742)], fill=TRACK + (255,), width=int(px(12)))
pd.ellipse([px(312), px(542), px(712), px(942)], outline=TRACK + (255,), width=int(px(12)))
pd.ellipse([px(496), px(726), px(528), px(758)], fill=TRACK + (255,))

# Glow behind the ball
glow = blank()
ImageDraw.Draw(glow).ellipse([px(232), px(150), px(792), px(710)], fill=(242, 214, 75, 70))
glow = glow.filter(ImageFilter.GaussianBlur(px(70)))

# Speed streaks under the ball: it is rising
streaks = blank(); sd = ImageDraw.Draw(streaks)
for x, top, bottom, a in ((432, 610, 700, 150), (512, 640, 735, 210), (592, 610, 700, 150)):
    sd.rounded_rectangle([px(x - 11), px(top), px(x + 11), px(bottom)], radius=px(11), fill=CHALK + (a,))

# The ball
cx, cy, r = 512, 410, 205
ball = blank(); b = ImageDraw.Draw(ball)
b.ellipse([px(cx - r), px(cy - r), px(cx + r), px(cy + r)], fill=SIGNAL + (255,))
def poly(cx_, cy_, rad, rot, n=5):
    return [(px(cx_ + rad * math.cos(rot + k * 2 * math.pi / n)), px(cy_ + rad * math.sin(rot + k * 2 * math.pi / n))) for k in range(n)]
b.polygon(poly(cx, cy, 64, -math.pi / 2), fill=INK + (255,))                     # centre panel
for k in range(5):                                                                 # seams and edge panels
    a = -math.pi / 2 + k * 2 * math.pi / 5
    x1, y1 = cx + 70 * math.cos(a), cy + 70 * math.sin(a)
    x2, y2 = cx + 150 * math.cos(a), cy + 150 * math.sin(a)
    b.line([px(x1), px(y1), px(x2), px(y2)], fill=INK + (255,), width=int(px(16)))
    b.polygon(poly(cx + 205 * math.cos(a), cy + 205 * math.sin(a), 52, a + math.pi / 5), fill=INK + (255,))
ballmask = blank()
ImageDraw.Draw(ballmask).ellipse([px(cx - r), px(cy - r), px(cx + r), px(cy + r)], fill=(255, 255, 255, 255))
ball = Image.composite(ball, blank(), ballmask.split()[3])
# Soft shading: darker lower-right
shade = blank()
ImageDraw.Draw(shade).ellipse([px(cx - r + 60), px(cy - r + 70), px(cx + r + 150), px(cy + r + 170)], fill=(0, 0, 0, 34))
shade = shade.filter(ImageFilter.GaussianBlur(px(40)))
ball = Image.alpha_composite(ball, Image.composite(shade, blank(), ballmask.split()[3]))
ring = blank()
ImageDraw.Draw(ring).ellipse([px(cx - r), px(cy - r), px(cx + r), px(cy + r)], outline=INK + (255,), width=int(px(10)))
ball = Image.alpha_composite(ball, ring)

img = tile
for layer in (beams, pitch, glow, streaks, ball):
    img = Image.alpha_composite(img, clip(layer))

out = img.resize((1024, 1024), Image.LANCZOS)
out.save(sys.argv[1])
for size in (256, 48, 16):
    out.resize((size, size), Image.LANCZOS).save(sys.argv[1].replace(".png", f"_{size}.png"))
print("ok")
