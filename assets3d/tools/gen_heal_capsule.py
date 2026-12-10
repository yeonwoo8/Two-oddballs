"""
회복 캡슐: 발명가가 만든 회복 아이템. 바닥에 떨어진 드롭이자 우주선 상점 상품.
출력: Art/Models/Props/SM_HealCapsule.fbx  (스태틱, 원점 = 바닥 중앙, 높이 약 0.4m)

가이드 대응
- 발명품(인공물)이라 우주선 색: 크림 몸 + 하늘색 뚜껑 + 금색 테(lemon_dark), 발광 g_cyan
- 발광은 의미가 있을 때만: 앞면 십자(주울 수 있는 회복) 하나
- 원기둥 8각(받침대급), 윗면 _light / 아랫면 _dark, 귀여움 포인트 = 금색 테 + 리벳
- 장난감처럼 살짝 크게 (캐릭터 1.3m 기준 손에 쥐면 큰 정도)
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common as C  # noqa: E402
from mathutils import Matrix  # noqa: E402

R = 0.12      # 몸 반지름
SEG = 8


def main():
    C.reset_scene()
    b = C.Builder()
    b.cylinder("sky", radius=R * 1.12, radius_top=R * 1.05, depth=0.06, segments=SEG)                       # 아래 뚜껑
    b.cylinder("cream", radius=R, depth=0.24, segments=SEG, matrix=Matrix.Translation((0, 0, 0.06)))         # 몸
    b.cylinder("sky", radius=R * 1.05, radius_top=R * 0.8, depth=0.06, segments=SEG,
               matrix=Matrix.Translation((0, 0, 0.30)))                                                     # 위 뚜껑
    b.cylinder("sky", radius=R * 0.35, radius_top=R * 0.3, depth=0.04, segments=6,
               matrix=Matrix.Translation((0, 0, 0.36)))                                                     # 손잡이 꼭지
    for z in (0.075, 0.27):
        b.cylinder("lemon_dark", radius=R * 1.04, depth=0.02, segments=SEG, matrix=Matrix.Translation((0, 0, z)))
    # 금색 리벳 (위 뚜껑 둘레)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        b.ico("lemon_dark", radius=0.012, subdiv=1,
              matrix=Matrix.Translation((math.cos(a) * R * 1.02, math.sin(a) * R * 1.02, 0.315)))
    # 앞면(-Y) 발광 십자
    front = Matrix.Translation((0, -R * 0.97, 0.18))
    b.box("g_cyan", size=(0.11, 0.02, 0.035), matrix=front)
    b.box("g_cyan", size=(0.035, 0.02, 0.11), matrix=front)
    b.shade_by_normal()
    obj = b.build("SM_HealCapsule")
    print("TRIS", C.triangle_count(obj))
    C.export_fbx("Props", "SM_HealCapsule")


main()
