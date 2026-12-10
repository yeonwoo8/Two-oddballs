"""
합체 구체: 두 사람의 에너지(Pip g_pink + Bloop g_aqua)가 소용돌이로 섞인 구체. 융합 후 1.5초 떠 있다가 유도탄이 된다.
출력: Art/Models/Props/SM_FusionOrb.fbx  (스태틱, 원점 = 중심)

가이드 대응
- 구슬은 몸 전체가 발광 (g_* 칸). 두 색은 섞지 않고 면 단위로 나눈다
- 귀여움 포인트: 구슬은 눈 (흰 구 + ink 동공 + g_white 하이라이트)
- 삼각형 200 이하 (구슬 기준), 지름 0.7m (지금 FusionOrb 프리팹의 Body 크기)
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common as C  # noqa: E402
from mathutils import Vector  # noqa: E402

RADIUS = 0.35
TWIST = 2.4  # 위아래로 갈수록 경계가 돌아가는 정도 (소용돌이)


def main():
    C.reset_scene()
    b = C.Builder()
    faces = b.ico("g_pink", radius=RADIUS, subdiv=2)
    for f in faces:
        c = f.calc_center_median()
        angle = math.atan2(c.y, c.x) + TWIST * c.z / RADIUS
        b.paint([f], "g_pink" if math.sin(angle) > 0 else "g_aqua")

    for side in (-1, 1):
        x, z = 0.12 * side, 0.06
        y = -math.sqrt(max(RADIUS ** 2 - x ** 2 - z ** 2, 0.0))
        n = Vector((x, y, z)).normalized()
        b.eye(Vector((x, y, z)), n, size=0.075)

    obj = b.build("SM_FusionOrb")
    print("TRIS", C.triangle_count(obj))
    C.export_fbx("Props", "SM_FusionOrb")


main()
