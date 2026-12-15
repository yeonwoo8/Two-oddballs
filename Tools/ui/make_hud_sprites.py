"""HUD 그림 조각을 만든다 (Pillow). 실행: python Tools/ui/make_hud_sprites.py [초상화 원본 폴더]

흰색으로 그린 조각은 Unity에서 색을 입힌다. 초상화는 모델을 찍은 Pip.png / Bloop.png가 있을 때만 팔각형으로 자른다.
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets")
OUT = os.path.join(ROOT, "_Project", "Art", "UI", "Hud")
FONT = os.path.join(ROOT, "TextMesh Pro", "Fonts", "LiberationSans.ttf")  # OFL
S = 4  # 크게 그리고 줄인다 (계단 현상 없이)
INK, DARK = (58, 38, 72, 255), (70, 50, 92, 255)
os.makedirs(OUT, exist_ok=True)


def canvas(w, h):
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.resize((im.width // S, im.height // S), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


def chamfer(x0, y0, x1, y1, c):
    return [(x * S, y * S) for x, y in ((x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c))]


# 막대 틀: 잉크 선 / 색 테두리(흰색) / 잉크 선 / 어두운 속
im, d = canvas(96, 96)
for inset, c, col in ((0, 22, INK), (4, 20, (255, 255, 255, 255)), (13, 16, INK), (16, 14, DARK)):
    d.polygon(chamfer(inset, inset, 96 - inset, 96 - inset, c), fill=col)
save(im, "Hud_Frame")

# 속 채움: 위는 밝게, 아래는 살짝 어둡게 (색은 Unity에서)
im, d = canvas(48, 48)
d.polygon(chamfer(0, 0, 48, 48, 8), fill=(225, 225, 225, 255))
d.polygon(chamfer(0, 0, 48, 20, 8), fill=(255, 255, 255, 255))
d.rectangle([0, 38 * S, 48 * S, 48 * S], fill=(190, 190, 190, 255))
mask = Image.new("L", im.size, 0)
ImageDraw.Draw(mask).polygon(chamfer(0, 0, 48, 48, 8), fill=255)
im.putalpha(mask)
save(im, "Hud_Fill")

# 빗금 (이어 붙이는 타일)
im, d = canvas(32, 32)
d.rectangle([0, 0, 32 * S, 32 * S], fill=(255, 255, 255, 95))
for k in (-32, 0, 32):
    d.polygon([((k + a) * S, b * S) for a, b in ((0, 32), (16, 32), (48, 0), (32, 0))], fill=(255, 255, 255, 235))
save(im, "Hud_Hatch")


def octagon(size, inset):
    c, r = size / 2, (size / 2 - inset) / math.cos(math.pi / 8)
    return [((c + r * math.cos(math.pi / 8 + i * math.pi / 4)) * S, (c + r * math.sin(math.pi / 8 + i * math.pi / 4)) * S) for i in range(8)]


im, d = canvas(320, 320)
for inset, col in ((0, INK), (8, (255, 255, 255, 255)), (26, INK)):
    d.polygon(octagon(320, inset), fill=col)
hole = Image.new("L", im.size, 255)
ImageDraw.Draw(hole).polygon(octagon(320, 32), fill=0)
im.putalpha(ImageChops.multiply(im.getchannel("A"), hole))
save(im, "Hud_PortraitFrame")

# 하트, 보석
im, d = canvas(96, 96)


def heart(scale, col):
    pts = []
    for i in range(200):
        t = i / 200 * 2 * math.pi
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append(((48 + x * scale) * S, (46 - y * scale) * S))
    d.polygon(pts, fill=col)


heart(2.7, INK)
heart(2.25, (240, 72, 88, 255))
d.ellipse([27 * S, 24 * S, 40 * S, 35 * S], fill=(255, 170, 175, 255))
save(im, "Hud_Heart")

im, d = canvas(96, 96)
P = lambda *pts: [(x * S, y * S) for x, y in pts]
d.polygon(P((48, 2), (80, 48), (48, 94), (16, 48)), fill=INK)
d.polygon(P((48, 11), (73, 48), (48, 85), (23, 48)), fill=(235, 235, 235, 255))
d.polygon(P((48, 11), (48, 48), (23, 48)), fill=(255, 255, 255, 255))
d.polygon(P((48, 85), (73, 48), (48, 48)), fill=(175, 175, 175, 255))
d.polygon(P((48, 85), (23, 48), (48, 48)), fill=(210, 210, 210, 255))
save(im, "Hud_Gem")

# 황동 숫자판 몸통 (560x180 = 화면 280x90). 창 4개
BRASS, LIGHT, SHADE = (214, 158, 84, 255), (246, 206, 132, 255), (160, 106, 58, 255)
WIN_X, WIN_W, WIN_Y, WIN_H = 178, 76, 32, 116
im, d = canvas(560, 180)
R = lambda x0, y0, x1, y1, r, col: d.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], r * S, fill=col)
R(516, 44, 558, 136, 12, INK)
R(520, 49, 553, 131, 9, SHADE)
for y in (58, 76, 94, 112):
    R(520, y, 553, y + 9, 4, LIGHT)
R(4, 4, 526, 176, 34, INK)
R(10, 10, 520, 170, 29, SHADE)
R(10, 10, 520, 160, 29, BRASS)
R(24, 15, 506, 27, 6, LIGHT)
R(WIN_X - 14, WIN_Y - 12, WIN_X + 4 * WIN_W + 14, WIN_Y + WIN_H + 12, 16, INK)
R(WIN_X - 9, WIN_Y - 7, WIN_X + 4 * WIN_W + 9, WIN_Y + WIN_H + 7, 12, SHADE)
d.rectangle([WIN_X * S, WIN_Y * S, (WIN_X + 4 * WIN_W) * S, (WIN_Y + WIN_H) * S], fill=INK)
for x, y in ((30, 34), (30, 146), (502, 34), (502, 146)):
    d.ellipse([(x - 7) * S, (y - 7) * S, (x + 7) * S, (y + 7) * S], fill=INK)
    d.ellipse([(x - 5) * S, (y - 5) * S, (x + 5) * S, (y + 5) * S], fill=LIGHT)
save(im, "Hud_CounterBody")

# 톱니 + 동전
im, d = canvas(128, 128)
for grow, col in ((0, INK), (-5, (232, 172, 72, 255))):
    for i in range(8):
        a = i * math.pi / 4
        ux, uy, half, r = math.cos(a), math.sin(a), 11 + grow * 0.6, 62 + grow
        d.polygon([((64 + ux * s * r - uy * h * half) * S, (64 + uy * s * r + ux * h * half) * S) for s, h in ((0, -1), (1, -1), (1, 1), (0, 1))], fill=col)
    q = 48 + grow
    d.ellipse([(64 - q) * S, (64 - q) * S, (64 + q) * S, (64 + q) * S], fill=col)
for q, col in ((32, INK), (28, (255, 214, 92, 255)), (19, (232, 172, 72, 255)), (15, (255, 226, 128, 255))):
    d.ellipse([(64 - q) * S, (64 - q) * S, (64 + q) * S, (64 + q) * S], fill=col)
save(im, "Hud_Gear")

# 숫자 띠: 아래 0, 위 9 (세로 반복)
CW, CH = 76, 84
im, d = canvas(CW, CH * 10)
d.rectangle([0, 0, im.width, im.height], fill=(252, 244, 226, 255))
font = ImageFont.truetype(FONT, 78 * S)
for n in range(10):
    d.text((CW * S / 2, (CH * (9 - n) + CH / 2) * S), str(n), font=font, fill=INK, anchor="mm", stroke_width=2 * S, stroke_fill=INK)
d.rectangle([0, 0, 2 * S, im.height], fill=(150, 124, 112, 255))
d.rectangle([im.width - 2 * S, 0, im.width, im.height], fill=(150, 124, 112, 255))
save(im, "Hud_Digits")

# 바퀴가 둥글어 보이게 위아래를 어둡게
im = Image.new("RGBA", (8 * S, WIN_H * S))
for y in range(im.height):
    k = abs(y / im.height * 2 - 1)
    for x in range(im.width):
        im.putpixel((x, y), (58, 38, 72, int(215 * k ** 3)))
save(im, "Hud_WheelShade")

if len(sys.argv) > 1:
    for name in ("Pip", "Bloop"):
        src = os.path.join(sys.argv[1], name + ".png")
        if not os.path.exists(src):
            continue
        im = Image.open(src).convert("RGBA").resize((320 * S, 320 * S), Image.LANCZOS)
        mask = Image.new("L", im.size, 0)
        ImageDraw.Draw(mask).polygon(octagon(320, 28), fill=255)
        im.putalpha(mask)
        save(im, "Hud_Portrait_" + name)
print("ok", sorted(os.listdir(OUT)))
