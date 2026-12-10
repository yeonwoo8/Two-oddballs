"""
기본 괴물 "Blob" (v2): 보석 에너지를 먹고 자란 꼬마 외계인.
둥근 돔 머리 + 해파리 같은 테 + 촉수 다리 넷 + 눈 셋. 등에서 Y1 보석(산호) 크리스탈이 돋아 있다.
출력: Art/Models/Characters/SK_Blob.fbx  (리지드 스키닝, Generic)
  뼈: Root, Body, Gem(머리 장식), Leg_FL/FR/BL/BR   클립: Idle 48, Run 16, Hit 9, Death 18 (30fps)

실루엣 구분 (가이드 "실루엣으로 구분"): 핑 = 둥근 콩 + 외눈 + 더듬이, 블룹 = 길쭉한 달걀 + 눈자루,
Blob = 넓은 돔 + 촉수 다리 + 세 눈 + 등 크리스탈. 플레이어 색(pink, mint)은 쓰지 않는다.
크기: 키 약 1.0m(크리스탈 포함 1.15m), 폭 약 1.0m. 원점 바닥 중앙.
삼각형: 캐릭터 예산 1,500 이하. 머리는 핑과 면 밀도를 맞추려고 icosphere 3단계.

뼈 공간: 위(+Z)를 향한 뼈의 로컬 (X, Y, Z) = 세계 (X, 위, 정면 쪽 -Y).
  스케일 (폭, 키, 폭), X 회전 + = 앞으로 숙임 (다리는 발이 뒤로 감).
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common as C  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

HEAD_R, HEAD_H, HEAD_Z = 0.48, 0.44, 0.56   # 돔: 가로 반지름, 세로 반지름, 중심 높이
SKIRT_Z = 0.30                               # 테 높이 (머리 아랫면이 여기서 눌린다)
HIP_R, FOOT_R = 0.24, 0.40                   # 다리 시작/끝 반지름 (몸 중심에서)
HIP_Z, FOOT_Z = 0.30, 0.06

# 이름: (x 부호, y 부호). 캐릭터의 왼쪽 = +X, 정면 = -Y
LEGS = {"Leg_FL": (1, -1), "Leg_FR": (-1, -1), "Leg_BL": (1, 1), "Leg_BR": (-1, 1)}


def on_head(x, z, lift=0.0):
    """머리 앞면(-Y) 위의 점과 바깥 방향."""
    t = max(1 - (x / HEAD_R) ** 2 - ((z - HEAD_Z) / HEAD_H) ** 2, 0.0)
    y = -HEAD_R * math.sqrt(t)
    n = Vector((x / HEAD_R ** 2, y / HEAD_R ** 2, (z - HEAD_Z) / HEAD_H ** 2)).normalized()
    return Vector((x, y, z)) + n * lift, n


def leg_points(sx, sy):
    d = Vector((sx, sy, 0)).normalized()
    hip = d * HIP_R + Vector((0, 0, HIP_Z))
    foot = d * FOOT_R + Vector((0, 0, FOOT_Z))
    return hip, foot


def build_body():
    b = C.Builder()
    head = b.ico("lilac", radius=1.0, subdiv=3)
    for v in {v for f in head for v in f.verts}:
        x, y, z = v.co.x * HEAD_R, v.co.y * HEAD_R, v.co.z * HEAD_H + HEAD_Z
        if z < SKIRT_Z + 0.06:  # 아랫면은 눌러서 테 위에 얹힌 돔처럼
            z = SKIRT_Z + 0.06 + (z - SKIRT_Z - 0.06) * 0.25
        v.co = Vector((x, y, z))
    for f in head:
        f.normal_update()
    b.shade_by_normal(head)

    # 해파리 테: 머리 둘레의 통통한 고리 (아래는 그림자 색이 자동으로)
    b.torus("lilac", major=HEAD_R * 0.86, minor=0.075, seg_major=20, seg_minor=6, matrix=Matrix.Translation((0, 0, SKIRT_Z + 0.04)))
    # 배: 테 안쪽 바닥
    b.cylinder("lilac_dark", radius=HEAD_R * 0.8, radius_top=HEAD_R * 0.86, depth=0.06, segments=10, matrix=Matrix.Translation((0, 0, SKIRT_Z - 0.02)))

    # 눈 셋: 가운데 큰 눈 + 양옆 작은 눈 (외계인 느낌, 핑의 외눈과 구분)
    p, n = on_head(0.0, 0.73)
    b.eye(p, n, size=0.13)
    for side in (-1, 1):
        p, n = on_head(0.23 * side, 0.65)
        b.eye(p, n, size=0.075, look=(-0.4 * side, 0))
        p, n = on_head(0.33 * side, 0.52)
        b.blush(p, n, size=0.06)

    # 입: 씩 웃는 ink 입 + 이빨 하나
    p, n = on_head(0.0, 0.53, lift=0.005)
    rot = n.to_track_quat("-Y", "Z").to_matrix().to_4x4()
    mouth = Matrix.Translation(p) @ rot
    b.ico("ink", radius=1.0, subdiv=1, matrix=mouth @ Matrix.Diagonal((0.1, 0.022, 0.045, 1)))
    b.box("cream_light", size=(0.035, 0.022, 0.035), matrix=mouth @ Matrix.Translation((0.03, -0.012, 0.014)))
    return b.build("Blob_Body")


def build_gem():
    """등에서 돋은 Y1 보석 크리스탈 셋 (peach 받침 + g_coral 끝, 6각)."""
    b = C.Builder()
    crystals = [((0.00, 0.18, 0.90), -30, 0, 0.075, 0.30),
                ((0.16, 0.24, 0.80), -40, 30, 0.055, 0.21),
                ((-0.15, 0.25, 0.79), -40, -32, 0.05, 0.19)]
    for pos, tilt_back, tilt_side, r, h in crystals:
        # 뒤(+Y)와 옆으로 기울여 등에서 돋아난 느낌
        base = (Matrix.Translation(pos) @ Matrix.Rotation(math.radians(tilt_back), 4, "X")
                @ Matrix.Rotation(math.radians(tilt_side), 4, "Y"))
        b.cylinder("peach", radius=r, radius_top=r * 0.95, depth=h * 0.3, segments=6, matrix=base @ Matrix.Translation((0, 0, -0.06)))
        b.cylinder("g_coral", radius=r * 0.95, radius_top=0.0, depth=h, segments=6, matrix=base @ Matrix.Translation((0, 0, h * 0.3 - 0.06)))
    b.shade_by_normal()
    return b.build("Blob_Gem")


def build_leg(name, sx, sy):
    b = C.Builder()
    hip, foot = leg_points(sx, sy)
    d = foot - hip
    rot = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
    b.cylinder("lilac", radius=0.085, radius_top=0.05, depth=d.length, segments=6, matrix=Matrix.Translation(hip) @ rot)
    b.ico("lilac_dark", radius=0.065, subdiv=1, matrix=Matrix.Translation(foot) @ Matrix.Diagonal((1.2, 1.2, 0.8, 1)))
    b.shade_by_normal()
    return b.build("Blob_" + name)


def animate(arm):
    def S(w, h):
        return (w, h, w)
    I = (1, 1, 1)  # noqa: E741
    R0 = (0, 0, 0)

    def legs(keys_by_phase):
        """앞왼·뒤오 / 앞오·뒤왼 두 쌍이 번갈아 움직인다."""
        out = {}
        for name in LEGS:
            phase = 0 if name in ("Leg_FL", "Leg_BR") else 1
            out[name] = keys_by_phase[phase]
        return out

    idle = {
        "Body": [(0, None, R0, I), (24, None, R0, S(0.983, 1.035)), (48, None, R0, I)],
        "Gem": [(0, None, (0, 0, -4), None), (6, None, R0, None), (30, None, (0, 0, 5), None), (48, None, (0, 0, -4), None)],
    }
    idle.update(legs({
        0: [(0, None, R0, None), (24, None, (6, 0, 0), None), (48, None, R0, None)],
        1: [(0, None, (6, 0, 0), None), (24, None, R0, None), (48, None, (6, 0, 0), None)],
    }))
    C.new_action(arm, "Idle", 48, idle)

    run = {
        "Root": [(0, (0, 0, 0), None, None), (4, (0, 0.06, 0), None, None), (8, (0, 0, 0), None, None),
                 (12, (0, 0.06, 0), None, None), (16, (0, 0, 0), None, None)],
        "Body": [(0, None, (10, 0, -4), S(1.04, 0.95)), (4, None, (10, 0, 0), S(0.98, 1.03)), (8, None, (10, 0, 4), S(1.04, 0.95)),
                 (12, None, (10, 0, 0), S(0.98, 1.03)), (16, None, (10, 0, -4), S(1.04, 0.95))],
        "Gem": [(0, None, (-8, 0, 0), None), (6, None, (6, 0, 0), None), (14, None, (-8, 0, 0), None), (16, None, (-8, 0, 0), None)],
    }
    # 다리: 앞으로 뻗으며(-X 회전) 들었다가, 뒤로 밀며 내린다
    run.update(legs({
        0: [(0, (0, 0, 0), (-25, 0, 0), None), (4, (0, 0.06, 0), (0, 0, 0), None), (8, (0, 0, 0), (25, 0, 0), None),
            (12, (0, 0, 0), (0, 0, 0), None), (16, (0, 0, 0), (-25, 0, 0), None)],
        1: [(0, (0, 0, 0), (25, 0, 0), None), (4, (0, 0, 0), (0, 0, 0), None), (8, (0, 0, 0), (-25, 0, 0), None),
            (12, (0, 0.06, 0), (0, 0, 0), None), (16, (0, 0, 0), (25, 0, 0), None)],
    }))
    C.new_action(arm, "Run", 16, run)

    hit = {
        "Body": [(0, None, R0, I), (2, None, (-14, 0, 0), S(1.18, 0.80)), (5, None, (5, 0, 0), S(0.93, 1.08)), (9, None, R0, I)],
        "Gem": [(0, None, R0, None), (3, None, (-25, 0, 0), None), (7, None, (10, 0, 0), None), (9, None, R0, None)],
    }
    for name, (sx, sy) in LEGS.items():  # 다리가 바깥으로 쫙 벌어졌다 돌아옴
        hit[name] = [(0, None, R0, None), (2, None, (-18 * sy, 0, 18 * sx), None), (9, None, R0, None)]
    C.new_action(arm, "Hit", 9, hit)

    death = {
        "Body": [(0, None, None, I), (3, None, None, S(0.88, 1.15)), (8, None, None, S(1.40, 0.35)), (18, None, None, S(1.55, 0.12))],
        "Root": [(0, (0, 0, 0), None, None), (18, (0, -0.02, 0), None, None)],
        "Gem": [(0, (0, 0, 0), R0, None), (6, (0, 0.30, 0), (0, 0, 90), None), (12, (0, 0.05, 0), (0, 0, 200), None), (18, (0, -0.05, 0), (0, 0, 260), None)],
    }
    for name, (sx, sy) in LEGS.items():  # 다리가 납작하게 펴짐
        death[name] = [(0, None, R0, None), (8, None, (-50 * sy, 0, 50 * sx), None), (18, None, (-70 * sy, 0, 70 * sx), None)]
    C.new_action(arm, "Death", 18, death)


def main():
    C.reset_scene()
    bones = [
        ("Root", None, (0, 0, 0), (0, 0, 0.2)),
        ("Body", "Root", (0, 0, SKIRT_Z - 0.05), (0, 0, 0.95)),
        ("Gem", "Body", (0, 0.2, 0.85), (0, 0.2, 1.05)),
    ]
    for name, (sx, sy) in LEGS.items():
        hip, _ = leg_points(sx, sy)
        bones.append((name, "Root", tuple(hip), tuple(hip + Vector((0, 0, 0.15)))))  # 위를 향한 뼈: 축 규칙 통일
    arm = C.make_armature("Blob", bones)

    parts = [(build_body(), "Body"), (build_gem(), "Gem")]
    parts += [(build_leg(name, sx, sy), name) for name, (sx, sy) in LEGS.items()]
    for obj, bone in parts:
        C.bind_rigid(obj, arm, bone)
    C.join_meshes([o for o, _ in parts], "SK_Blob")
    animate(arm)
    C.export_fbx("Characters", "SK_Blob", animated=True)


main()
