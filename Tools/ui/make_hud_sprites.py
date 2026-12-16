"""UIKit에 없는 HUD 그림: 초상화를 정사각형으로 줄인다 (Pillow).

실행: python Tools/ui/make_hud_sprites.py <초상화 원본 폴더>
원본은 모델을 투명 배경으로 찍은 Pip.png / Bloop.png (동그라미는 UIKit의 Hud_PortraitMask가 자른다).
"""
import os, sys
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Art", "UI", "Hud")

for name in ("Pip", "Bloop"):
    src = os.path.join(sys.argv[1], name + ".png")
    Image.open(src).convert("RGBA").resize((320, 320), Image.LANCZOS).save(os.path.join(OUT, "Hud_Portrait_" + name + ".png"))
