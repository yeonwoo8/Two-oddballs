using Game.Level;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 벽(Obstacle_* 상자)에 돌덩이를 씌운다 (Tools > Planet > Dress Obstacles). 판정은 상자 콜라이더가 그대로 맡고
    /// (탄은 XZ 사각형, 길찾기는 콜라이더) 돌은 그림만이다 → 상자를 옮기거나 크기를 바꾼 뒤 다시 누르면 된다.
    /// 돌은 상자 바닥을 벗어나지 않게 맞춘다: 삐져나오면 탄이 돌을 뚫고, 모자라면 허공에서 막힌다.
    /// 같은 상자에는 늘 같은 돌이 놓인다 (자리로 정한 난수).
    /// 실행: 에디터 전용.
    /// </summary>
    public static class ObstacleDresser
    {
        /// <summary>돌을 담는 자식 이름.</summary>
        public const string RocksName = "Rocks";

        private const string Folder = "Assets/_Project/Art/Models/Environment/Planet/";
        private const string PebblesName = "Pebbles";
        private const float CornerSize = 0.42f; // 짧은 변 대비 모서리·이음매 돌 크기
        private const float Overlap = 0.3f;     // 이웃한 큰 돌끼리 겹치는 비율 (사이가 벌어지면 허공에서 탄이 막혀 보인다)

        private static readonly string[] Long = { "SM_PlanetCliff_A", "SM_PlanetCliff_B" };
        private static readonly string[] Wide = { "SM_PlanetRock_L_A", "SM_PlanetRock_L_B" };
        private static readonly string[] Round = { "SM_PlanetRock_M_A", "SM_PlanetRock_M_B", "SM_PlanetRock_M_C" };
        private static readonly string[] Loose = { "SM_PlanetPebbles_A", "SM_PlanetPebbles_B", "SM_PlanetRock_S_A", "SM_PlanetRock_S_B", "SM_PlanetRock_S_C" };

        [MenuItem("Tools/Planet/Dress Obstacles")]
        private static void DressOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) Dress(SceneManager.GetSceneAt(i));
        }

        /// <summary>이 씬의 벽을 전부 다시 씌운다. 반환: 씌운 벽 수.</summary>
        public static int Dress(Scene scene)
        {
            PlanetGround ground = null;
            Transform props = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (ground == null) ground = root.GetComponentInChildren<PlanetGround>();
                if (root.name == "Props") props = root.transform;
            }
            if (ground == null) return 0;

            Transform loose = props != null ? RemakeChild(props, PebblesName) : null;
            int layer = LayerMask.NameToLayer(Game.Combat.ObstacleFieldBuilder.ObstacleLayer);
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>())
                {
                    if (box.gameObject.layer != layer || !box.name.StartsWith("Obstacle_")) continue;
                    var random = new Unity.Mathematics.Random(math.hash(math.round(((float3)box.transform.position).xz * 10f)) | 1u);
                    DressBox(box, ref random);
                    if (loose != null) ScatterLoose(box.bounds, loose, ground.CreateSurface(), ref random);
                    count++;
                }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Planet] {scene.name}: 벽 {count}개에 돌을 씌움");
            return count;
        }

        private static void DressBox(BoxCollider box, ref Unity.Mathematics.Random random)
        {
            if (box.TryGetComponent(out MeshRenderer cube)) cube.enabled = false;
            Transform rocks = RemakeChild(box.transform, RocksName);
            Bounds b = box.bounds;
            bool alongX = b.size.x >= b.size.z;
            float length = math.max(b.size.x, b.size.z), width = math.min(b.size.x, b.size.z);
            float tall = math.min(b.size.y, width * 1.1f + 0.6f); // 가느다란 기둥처럼 늘어나지 않게

            // 큰 돌: 긴 변을 나눠 바닥을 꽉 채운다
            int parts = math.max(1, (int)math.round(length / (width * 1.7f)));
            float part = length / parts;
            for (int i = 0; i < parts; i++)
            {
                float from = -length * 0.5f + part * (i == 0 ? 0f : i - Overlap);
                float to = -length * 0.5f + part * (i == parts - 1 ? parts : i + 1 + Overlap);
                float along = (from + to) * 0.5f;
                float ratio = (to - from) / width;
                string[] set = ratio > 1.6f ? Long : ratio > 1.2f ? Wide : Round;
                float height = tall * (i == 0 ? 1f : random.NextFloat(0.75f, 0.95f));
                Vector3 center = b.center + (alongX ? new Vector3(along, 0f, 0f) : new Vector3(0f, 0f, along));
                Vector3 size = alongX ? new Vector3(to - from, height, width) : new Vector3(width, height, to - from);
                Fit(Pick(set, ref random), rocks, center, b.min.y, size, alongX, random.NextBool());
            }

            // 모서리 돌: 큰 돌은 둥글어 상자 모서리가 비어 보인다
            foreach (int2 corner in new[] { new int2(-1, -1), new int2(1, -1), new int2(-1, 1), new int2(1, 1) })
            {
                float s = width * CornerSize * random.NextFloat(0.85f, 1.15f);
                var center = new Vector3(b.center.x + corner.x * (b.extents.x - s * 0.5f), 0f, b.center.z + corner.y * (b.extents.z - s * 0.5f));
                Fit(Pick(Round, ref random), rocks, center, b.min.y, new Vector3(s, tall * random.NextFloat(0.4f, 0.6f), s), random.NextBool(), random.NextBool());
            }

            // 이음매 돌: 큰 돌 사이의 오목한 곳을 양쪽에서 메운다
            for (int i = 1; i < parts; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float s = width * CornerSize * random.NextFloat(1f, 1.2f);
                    float along = -length * 0.5f + part * i, across = side * (width * 0.5f - s * 0.5f);
                    Vector3 center = b.center + (alongX ? new Vector3(along, 0f, across) : new Vector3(across, 0f, along));
                    Fit(Pick(Round, ref random), rocks, center, b.min.y, new Vector3(s, tall * random.NextFloat(0.55f, 0.75f), s), random.NextBool(), random.NextBool());
                }
        }

        // 벽 밑 자갈 (밟고 지나가는 장식). Props 아래라 땅이 파이면 같이 내려간다 → 정적 배칭 끔
        private static void ScatterLoose(Bounds b, Transform parent, in PlanetSurface surface, ref Unity.Mathematics.Random random)
        {
            for (int i = 0; i < 3; i++)
            {
                float2 dir = random.NextFloat2Direction();
                float2 edge = dir / math.cmax(math.abs(dir) / new float2(b.extents.x, b.extents.z)); // 상자 테두리 위 한 점
                float2 p = new float2(b.center.x, b.center.z) + edge + dir * random.NextFloat(0.4f, 0.9f);
                GameObject rock = Spawn(Pick(Loose, ref random), parent);
                rock.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, random.NextFloat(360f), 0f));
                var anchor = rock.AddComponent<GroundAnchor>();
                var so = new SerializedObject(anchor);
                so.FindProperty("_tilt").enumValueIndex = (int)GroundAnchor.Tilt.FollowSlope;
                so.FindProperty("_sink").floatValue = 0.02f;
                so.FindProperty("_useModelBottom").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                anchor.Snap(surface);
            }
        }

        // 모델을 size에 딱 맞게 늘려 놓는다. 회전은 90° 단위만: 상자 스케일 아래에서 비뚤어지지 않게
        private static void Fit(string model, Transform parent, Vector3 center, float bottom, Vector3 size, bool alongX, bool flip)
        {
            GameObject rock = Spawn(model, null);
            Transform t = rock.transform;
            t.rotation = Quaternion.Euler(0f, (alongX ? 0f : 90f) + (flip ? 180f : 0f), 0f);
            Vector3 raw = Bounds(rock).size;
            t.localScale = alongX
                ? new Vector3(size.x / raw.x, size.y / raw.y, size.z / raw.z)
                : new Vector3(size.z / raw.z, size.y / raw.y, size.x / raw.x);
            Bounds now = Bounds(rock);
            t.position += new Vector3(center.x - now.center.x, bottom - now.min.y, center.z - now.center.z);
            GameObjectUtility.SetStaticEditorFlags(rock, GameObjectUtility.GetStaticEditorFlags(parent.parent.gameObject));
            t.SetParent(parent, worldPositionStays: true);
        }

        private static string Pick(string[] set, ref Unity.Mathematics.Random random) => set[random.NextInt(set.Length)];

        private static GameObject Spawn(string model, Transform parent) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + model + ".fbx"), parent);

        private static Bounds Bounds(GameObject model) => model.GetComponentInChildren<Renderer>().bounds;

        private static Transform RemakeChild(Transform parent, string name)
        {
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
    }
}
