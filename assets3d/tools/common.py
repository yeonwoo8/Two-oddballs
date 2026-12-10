"""
Two Oddballs Blender 생성기 공용 함수. 규칙은 "Two Oddballs 아트 스타일 가이드" 문서를 따른다.

- 단위 1 = 1m. Blender에서 정면 = -Y, 위 = +Z, 캐릭터의 오른손 = -X. FBX Forward -Z / Up Y
  → Unity에서 정면 +Z, 오른손 +X, 위 +Y (2026-11-30 테스트 내보내기로 확인).
- 머티리얼 슬롯은 M_Palette 하나. 면 UV를 팔레트 칸 중앙 한 점에 모아 색을 고른다.
- 플랫 셰이딩. 윗면(노멀 z > 0.6)은 _light, 아랫면(z < -0.2)은 _dark (shade_by_normal).
- 원점: 소품 = 바닥 중앙, 떠 있는 것 = 중심.

실행: blender --background --factory-startup --python <gen_xxx.py>
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# ---------------------------------------------------------------- 경로

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))          # assets3d/
REPO = os.path.abspath(os.path.join(ROOT, ".."))
MODELS = os.path.join(REPO, "Assets", "_Project", "Art", "Models")
SOURCE = os.path.join(ROOT, "Source")

# ---------------------------------------------------------------- 팔레트 (T_Palette.png 8열 x 4행)
# 가이드의 행 번호는 이미지 위에서부터: 0 기본, 1 밝게, 2 그림자, 3 발광. UV v는 아래에서부터라 뒤집는다.
PALETTE_COLS, PALETTE_ROWS = 8, 4
BASE = ["cream", "pink", "peach", "lemon", "mint", "sky", "lilac", "stone"]
GLOW = ["g_pink", "g_coral", "g_gold", "g_aqua", "g_cyan", "g_violet", "g_white", "ink"]  # ink는 발광 안 함

PALETTE = {}
for _c, _name in enumerate(BASE):
    PALETTE[_name] = (_c, 0)
    PALETTE[_name + "_light"] = (_c, 1)
    PALETTE[_name + "_dark"] = (_c, 2)
for _c, _name in enumerate(GLOW):
    PALETTE[_name] = (_c, 3)


def palette_uv(color):
    col, row = PALETTE[color]
    return ((col + 0.5) / PALETTE_COLS, (PALETTE_ROWS - row - 0.5) / PALETTE_ROWS)


def is_shadeable(color):
    """밝게/그림자 변형이 있는 기본색인가 (발광·ink·이미 변형된 색은 그대로)."""
    return color in BASE


# ---------------------------------------------------------------- 장면

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.fps = 30
    return scene


def palette_material():
    return bpy.data.materials.get("M_Palette") or bpy.data.materials.new("M_Palette")


# ---------------------------------------------------------------- 메시

class Builder:
    """bmesh에 부품을 쌓고 부품마다 팔레트 색을 칠한 뒤 오브젝트 하나로 만든다."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.base_color = {}  # face -> 기본색 (윗면/아랫면 자동 칠하기용)

    # -- 색

    def paint(self, faces, color):
        u, v = palette_uv(color)
        for f in faces:
            for loop in f.loops:
                loop[self.uv].uv = (u, v)
            self.base_color[f] = color

    def shade_by_normal(self, faces=None, up=0.6, down=-0.2):
        """가이드 규칙: 위를 향한 면은 _light, 아래를 향한 면은 _dark."""
        for f in faces if faces is not None else list(self.base_color):
            color = self.base_color.get(f)
            if color is None or not is_shadeable(color):
                continue
            n = f.normal
            if n.z > up:
                self.paint([f], color + "_light")
                self.base_color[f] = color
            elif n.z < down:
                self.paint([f], color + "_dark")
                self.base_color[f] = color

    # -- 부품

    def _added(self, create):
        before = set(self.bm.faces)
        create()
        return [f for f in self.bm.faces if f not in before]

    def _finish(self, faces, color, matrix):
        verts = list({v for f in faces for v in f.verts})
        bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        for f in faces:
            f.normal_update()
        self.paint(faces, color)
        return faces

    def ico(self, color, radius=1.0, subdiv=2, matrix=Matrix()):
        """icosphere. subdiv 1 = 20면, 2 = 80면 (가이드의 기본 덩어리)."""
        faces = self._added(lambda: bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=radius))
        return self._finish(faces, color, matrix)

    def cylinder(self, color, radius=1.0, depth=1.0, segments=6, radius_top=None, matrix=Matrix()):
        """원기둥/원뿔 (가이드: 6~10각, 우주선 16각). 바닥 중심이 원점, +Z로 depth."""
        r2 = radius if radius_top is None else radius_top
        faces = self._added(lambda: bmesh.ops.create_cone(
            self.bm, cap_ends=True, cap_tris=False, segments=segments, radius1=radius, radius2=r2,
            depth=depth, matrix=Matrix.Translation((0, 0, depth * 0.5))))
        return self._finish(faces, color, matrix)

    def box(self, color, size=(1, 1, 1), matrix=Matrix()):
        """중심이 원점인 상자."""
        def create():
            res = bmesh.ops.create_cube(self.bm, size=1.0)
            bmesh.ops.scale(self.bm, vec=Vector(size), verts=res["verts"])
        faces = self._added(create)
        return self._finish(faces, color, matrix)

    def torus(self, color, major=1.0, minor=0.1, seg_major=16, seg_minor=6, matrix=Matrix()):
        """XY 평면의 고리."""
        def create():
            rows = []
            for i in range(seg_major):
                a = 2 * math.pi * i / seg_major
                row = []
                for j in range(seg_minor):
                    b = 2 * math.pi * j / seg_minor
                    r = major + minor * math.cos(b)
                    row.append(self.bm.verts.new((r * math.cos(a), r * math.sin(a), minor * math.sin(b))))
                rows.append(row)
            for i in range(seg_major):
                a, b = rows[i], rows[(i + 1) % seg_major]
                for j in range(seg_minor):
                    k = (j + 1) % seg_minor
                    self.bm.faces.new((a[j], b[j], b[k], a[k]))
        faces = self._added(create)
        return self._finish(faces, color, matrix)

    def eye(self, position, outward, size=0.08, look=(0.0, 0.0)):
        """
        가이드의 눈: 흰 구 + 납작한 ink 동공 + 작은 g_white 하이라이트. 표면에 딱 붙인다.
        position: 눈 중심(표면 위), outward: 표면 바깥 방향.
        """
        out = Vector(outward).normalized()
        rot = out.to_track_quat("-Y", "Z").to_matrix().to_4x4()  # 로컬 -Y가 바깥을 향하게
        base = Matrix.Translation(position) @ rot
        # 흰자: 절반 넘게 표면 밖으로 (묻히면 흰자가 안 보인다)
        self.ico("cream_light", radius=1.0, subdiv=1,
                 matrix=base @ Matrix.Translation((0, -size * 0.25, 0)) @ Matrix.Diagonal((size, size * 0.6, size * 1.15, 1)))
        # 동공: 흰자 앞면에 납작하게
        pupil = base @ Matrix.Translation((look[0] * size * 0.3, -size * 0.8, look[1] * size * 0.3 - size * 0.08))
        self.ico("ink", radius=1.0, subdiv=1, matrix=pupil @ Matrix.Diagonal((size * 0.6, size * 0.14, size * 0.72, 1)))
        self.ico("g_white", radius=1.0, subdiv=1,
                 matrix=pupil @ Matrix.Translation((size * 0.2, -size * 0.12, size * 0.3)) @ Matrix.Diagonal((size * 0.2, size * 0.08, size * 0.2, 1)))

    def blush(self, position, outward, size=0.06):
        out = Vector(outward).normalized()
        rot = out.to_track_quat("-Y", "Z").to_matrix().to_4x4()
        self.ico("pink", radius=1.0, subdiv=1,
                 matrix=Matrix.Translation(position + out * size * 0.12) @ rot @ Matrix.Diagonal((size, size * 0.25, size * 0.6, 1)))

    def build(self, name, collection=None):
        mesh = bpy.data.meshes.new(name)
        self.bm.normal_update()
        self.bm.to_mesh(mesh)
        self.bm.free()
        for p in mesh.polygons:
            p.use_smooth = False
        mesh.materials.append(palette_material())
        obj = bpy.data.objects.new(name, mesh)
        (collection or bpy.context.scene.collection).objects.link(obj)
        return obj


def jitter(faces, amount, seed=1):
    """꼭짓점을 흔들어 손맛을 낸다 (가이드: 크기의 5~10%). 시드 고정 → 같은 결과."""
    rnd = random.Random(seed)
    verts = sorted({v for f in faces for v in f.verts}, key=lambda v: (round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)))
    for v in verts:
        v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * amount
    for f in faces:
        f.normal_update()


def triangle_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


# ---------------------------------------------------------------- 리그 (리지드 스키닝: 부품마다 뼈 하나 100%)

def make_armature(name, bones):
    """bones: [(이름, 부모 또는 None, head, tail)]"""
    data = bpy.data.armatures.new(name)
    arm = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for bname, parent, head, tail in bones:
        eb = data.edit_bones.new(bname)
        eb.head, eb.tail = Vector(head), Vector(tail)
        if parent:
            eb.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def bind_rigid(mesh_obj, arm, bone_name):
    group = mesh_obj.vertex_groups.new(name=bone_name)
    group.add([v.index for v in mesh_obj.data.vertices], 1.0, "REPLACE")
    mod = mesh_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    mesh_obj.parent = arm


def join_meshes(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    objs[0].name = name
    objs[0].data.name = name
    return objs[0]


def new_action(arm, name, frames, keys):
    """
    keys: {뼈: [(프레임, loc 또는 None, rot_deg 또는 None, scale 또는 None)]}
    뼈 공간 주의: +Z(위)를 향한 뼈의 로컬 축은 X = 세계 X, Y = 세계 위, Z = 세계 -Y(정면).
    """
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = action
    for bone_name, frame_keys in keys.items():
        pb = arm.pose.bones[bone_name]
        pb.rotation_mode = "XYZ"
        for frame, loc, rot, scl in frame_keys:
            if loc is not None:
                pb.location = loc
                pb.keyframe_insert("location", frame=frame)
            if rot is not None:
                pb.rotation_euler = [math.radians(a) for a in rot]
                pb.keyframe_insert("rotation_euler", frame=frame)
            if scl is not None:
                pb.scale = scl
                pb.keyframe_insert("scale", frame=frame)
    action.frame_range = (0, frames)
    for pb in arm.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)
    arm.animation_data.action = None
    return action


# ---------------------------------------------------------------- 내보내기

def export_fbx(subfolder, filename, animated=False):
    """Art/Models/<subfolder>/<filename>.fbx 로 내보내고 assets3d/Source/<filename>.blend 원본을 저장한다."""
    out_dir = os.path.join(MODELS, subfolder)
    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(SOURCE, exist_ok=True)
    path = os.path.join(out_dir, filename + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        object_types={"MESH", "ARMATURE", "EMPTY"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=True,
        bake_anim=animated,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=animated,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
    )
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE, filename + ".blend"))
    tris = sum(triangle_count(o) for o in bpy.data.objects if o.type == "MESH")
    print(f"EXPORTED {path} tris={tris}")
    return path
