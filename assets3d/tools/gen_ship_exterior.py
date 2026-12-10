"""
착륙한 우주선 외관: Y1에 불시착한 발명가들의 원반 우주선. 행성에서 귀환할 때 들어가는 곳 (ShipSpot).
출력: Art/Models/Ship/SM_Ship_Exterior.fbx  (스태틱, Ship 폴더라 MeshCollider 자동, 원점 = 바닥 중앙)

가이드 대응
- 우주선 색: 크림 선체(윗면 _light / 아랫면 _dark) + 하늘색 돔 + 금색 테(lemon_dark), 발광은 g_cyan 네온 줄
- 우주선 원기둥은 16각, 다리·파이프는 6각, 받침은 8각
- 발광은 의미가 있을 때만: 네온 줄, 들어가는 곳(경사로) 화살표, 더듬이 전구
- 귀여움 포인트: 금색 테 + 리벳, 전구 더듬이
- 크기: 지름 약 6.6m, 높이 약 4.3m (Y1 착륙 패드 10m 안). 입구 경사로 = 정면(-Y) → Unity +Z, 행성 중심 쪽
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common as C  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

SEG = 16
HULL_BOTTOM = 0.9   # 다리 위 선체 바닥 높이
RIM_Z = 1.6
RIM_R = 3.3


def T(x, y, z):
    return Matrix.Translation((x, y, z))


def leg(b, angle_deg):
    a = math.radians(angle_deg)
    top = Vector((math.cos(a) * 1.5, math.sin(a) * 1.5, HULL_BOTTOM + 0.1))
    foot = Vector((math.cos(a) * 2.3, math.sin(a) * 2.3, 0.0))
    d = top - foot
    rot = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
    b.cylinder("stone", radius=0.11, depth=d.length, segments=6, matrix=Matrix.Translation(foot) @ rot)
    b.cylinder("stone", radius=0.32, radius_top=0.26, depth=0.1, segments=8, matrix=Matrix.Translation(foot))  # 발판
    b.cylinder("lemon_dark", radius=0.14, depth=0.08, segments=6,
               matrix=Matrix.Translation(foot + d * 0.55) @ rot)                                           # 금색 관절


def ramp(b):
    """정면 입구 경사로 + 발광 화살표 (들어가는 곳)."""
    start, end = Vector((0, -3.5, 0.02)), Vector((0, -1.9, HULL_BOTTOM + 0.05))
    d = end - start
    pitch = math.atan2(d.z, -d.y)
    mid = (start + end) * 0.5
    rot = Matrix.Rotation(-pitch, 4, "X")
    b.box("cream", size=(1.3, d.length, 0.08), matrix=Matrix.Translation(mid) @ rot)
    for side in (-1, 1):  # 금색 난간 테
        b.box("lemon_dark", size=(0.08, d.length, 0.12), matrix=Matrix.Translation(mid + Vector((0.65 * side, 0, 0.03))) @ rot)
    for i, t in enumerate((0.3, 0.6)):  # 위로 올라가는 쉐브론 두 개
        p = start + d * t + Vector((0, 0, 0.05))
        for side in (-1, 1):
            arm = Matrix.Translation(p + Vector((0.17 * side, 0, 0))) @ rot @ Matrix.Rotation(math.radians(35 * side), 4, "Z")
            b.box("g_cyan", size=(0.08, 0.42, 0.03), matrix=arm)
    # 문 (선체에 붙은 하늘색 판 + 발광 테)
    b.box("sky", size=(1.2, 0.12, 1.0), matrix=T(0, -2.25, HULL_BOTTOM + 0.45) @ Matrix.Rotation(math.radians(-28), 4, "X"))


def main():
    C.reset_scene()
    b = C.Builder()

    # 선체: 아래 깔때기 → 금색 테 → 위 깔때기
    b.cylinder("cream", radius=2.0, radius_top=RIM_R - 0.1, depth=RIM_Z - HULL_BOTTOM, segments=SEG, matrix=T(0, 0, HULL_BOTTOM))
    b.cylinder("lemon_dark", radius=RIM_R, depth=0.25, segments=SEG, matrix=T(0, 0, RIM_Z))
    b.cylinder("g_cyan", radius=RIM_R - 0.12, depth=0.07, segments=SEG, matrix=T(0, 0, RIM_Z + 0.25))        # 네온 줄
    b.cylinder("cream", radius=RIM_R - 0.15, radius_top=2.0, depth=0.6, segments=SEG, matrix=T(0, 0, RIM_Z + 0.32))
    b.cylinder("lemon_dark", radius=2.05, depth=0.08, segments=SEG, matrix=T(0, 0, RIM_Z + 0.92))           # 돔 받침 테

    # 돔 (아래 절반은 선체 안에 묻힘)
    b.ico("sky", radius=1.0, subdiv=2, matrix=T(0, 0, RIM_Z + 0.95) @ Matrix.Diagonal((1.8, 1.8, 1.35, 1)))

    # 리벳: 위 깔때기 둘레
    for i in range(SEG // 2):
        a = 2 * math.pi * (i + 0.5) / (SEG // 2)
        r = RIM_R - 0.45
        b.ico("lemon_dark", radius=0.07, subdiv=1, matrix=T(math.cos(a) * r, math.sin(a) * r, RIM_Z + 0.5))

    # 전구 더듬이 (돔 꼭대기에서 살짝 기울게)
    top = Vector((0.2, 0.15, RIM_Z + 0.95 + 1.3))
    tilt = Matrix.Rotation(math.radians(12), 4, "X") @ Matrix.Rotation(math.radians(-10), 4, "Y")
    b.cylinder("stone", radius=0.05, depth=0.7, segments=6, matrix=Matrix.Translation(top) @ tilt)
    b.ico("g_gold", radius=0.16, subdiv=1, matrix=Matrix.Translation(top) @ tilt @ T(0, 0, 0.75))

    for ang in (90 + 60, 90 + 180, 90 + 300):  # 다리 셋 (정면 -Y 쪽은 경사로라 비운다)
        leg(b, ang)
    ramp(b)

    b.shade_by_normal()
    obj = b.build("SM_Ship_Exterior")
    print("TRIS", C.triangle_count(obj))
    C.export_fbx("Ship", "SM_Ship_Exterior")


main()
