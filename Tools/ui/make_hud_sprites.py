"""UIKit에 없는 HUD 그림만 만든다 (Pillow): 골드 숫자 띠, 바퀴 그늘, 초상화.

실행: python Tools/ui/make_hud_sprites.py [초상화 원본 폴더]
초상화는 모델을 찍은 Pip.png / Bloop.png가 있을 때만 정사각형으로 줄인다 (동그라미는 UIKit의 Hud_PortraitMask가 자른다).
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets")
OUT = os.path.join(ROOT, "_Project", "Art", "UI", "Hud")
FONT = os.path.join(ROOT, "TextMesh Pro", "Fonts", "LiberationSans.ttf")  # OFL
S = 4  # 크게 그리고 줄인다 (계단 현상 없이)
BACK, EDGE, TEXT = (27, 40, 47, 255), (74, 100, 112, 255), (214, 246, 250, 255)  # UIKit의 어두운 청록
os.makedirs(OUT, exist_ok=True)


def save(im, name):
    im.resize((im.width // S, im.height // S), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


# 숫자 띠: 아래 0, 위 9 (세로 반복)
CW, CH = 76, 84
im = Image.new("RGBA", (CW * S, CH * 10 * S), BACK)
d = ImageDraw.Draw(im)
font = ImageFont.truetype(FONT, 78 * S)
for n in range(10):
    d.text((CW * S / 2, (CH * (9 - n) + CH / 2) * S), str(n), font=font, fill=TEXT, anchor="mm", stroke_width=S, stroke_fill=TEXT)
d.rectangle([0, 0, S, im.height], fill=EDGE)
d.rectangle([im.width - S, 0, im.width, im.height], fill=EDGE)
save(im, "Hud_Digits")

# 바퀴가 둥글어 보이게 위아래를 어둡게
im = Image.new("RGBA", (8 * S, 116 * S))
for y in range(im.height):
    k = abs(y / im.height * 2 - 1)
    for x in range(im.width):
        im.putpixel((x, y), (14, 21, 26, int(230 * k ** 3)))
save(im, "Hud_WheelShade")

if len(sys.argv) > 1:
    for name in ("Pip", "Bloop"):
        src = os.path.join(sys.argv[1], name + ".png")
        if os.path.exists(src):
            Image.open(src).convert("RGBA").resize((320, 320), Image.LANCZOS).save(os.path.join(OUT, "Hud_Portrait_" + name + ".png"))
