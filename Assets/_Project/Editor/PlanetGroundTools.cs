using System.Collections.Generic;
using Game.Level;
using Unity.AI.Navigation;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 행성 씬 작업 도구 (Tools > Planet). 땅 모양은 <see cref="PlanetGround"/>의 값이 원본이고 메시는 거기서 굽는다.
    ///   Rebuild Ground: 열린 씬의 PlanetGround 값으로 땅 메시 에셋을 다시 굽고 MeshFilter·MeshCollider에 연결한 뒤,
    ///                   <see cref="GroundAnchor"/> 물건을 전부 땅에 다시 맞추고 NavMesh를 다시 굽는다 (지형을 바꾸면 이것 하나만 누른다)
    ///   Snap All Anchors: 땅은 두고 표식 물건만 다시 맞춘다
    ///   Snap Selection: 고른 물건을 땅 높이에 놓는다 (Tilted: 경사에 맞춰 기울임 = 소품 / Upright: 세운 채 = 지점)
    /// 실행: 에디터 전용.
    /// </summary>
    public static class PlanetGroundTools
    {
        private const string MeshFolder = "Assets/_Project/Art/Models/Planets/Generated";
        private const float DefaultCell = 0.5f; // 땅 모양에 저폴리 격자가 없을 때 (m)

        [MenuItem("Tools/Planet/Rebuild Ground")]
        private static void RebuildGround()
        {
            foreach (PlanetGround ground in Object.FindObjectsByType<PlanetGround>(FindObjectsSortMode.None))
            {
                Rebuild(ground);
                int moved = SnapAnchors(ground);
                BakeNavMesh(ground);
                Debug.Log($"[Planet] {ground.gameObject.scene.name}: 땅 다시 굽기, 표식 물건 {moved}개 맞춤, NavMesh 다시 굽기");
            }
        }

        [MenuItem("Tools/Planet/Snap All Anchors")]
        private static void SnapAllAnchors()
        {
            foreach (PlanetGround ground in Object.FindObjectsByType<PlanetGround>(FindObjectsSortMode.None))
                Debug.Log($"[Planet] {ground.gameObject.scene.name}: 표식 물건 {SnapAnchors(ground)}개 맞춤 (NavMesh는 Rebuild Ground에서)");
        }

        /// <summary>땅과 같은 씬의 GroundAnchor를 전부 땅에 맞춘다. 맞춘 개수를 돌려준다.</summary>
        public static int SnapAnchors(PlanetGround ground)
        {
            PlanetSurface surface = ground.CreateSurface();
            int count = 0;
            foreach (GroundAnchor anchor in Object.FindObjectsByType<GroundAnchor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (anchor.gameObject.scene != ground.gameObject.scene) continue;
                Undo.RecordObject(anchor.transform, "Snap anchors to planet ground");
                anchor.Snap(surface);
                count++;
            }
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
            return count;
        }

        // 물건을 옮긴 뒤에 굽는다 (장애물이 걸을 수 있는 곳을 깎으므로 순서가 중요)
        private static void BakeNavMesh(PlanetGround ground)
        {
            foreach (NavMeshSurface nav in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
            {
                if (nav.gameObject.scene != ground.gameObject.scene) continue;
                // BuildNavMesh는 메모리에 새 데이터를 만든다 → 예전 에셋 경로에 덮어 써야 씬·빌드에 남는다
                string path = nav.navMeshData != null ? AssetDatabase.GetAssetPath(nav.navMeshData) : null;
                nav.BuildNavMesh();
                if (!string.IsNullOrEmpty(path)) AssetDatabase.CreateAsset(nav.navMeshData, path);
                else Debug.LogWarning($"[Planet] {nav.name}: NavMesh 에셋 경로가 없어 저장하지 못함 (Navigation 창에서 한 번 Bake)");
                EditorUtility.SetDirty(nav);
            }
        }

        /// <summary>땅 메시를 설정값으로 다시 굽는다. 끝나면 NavMesh도 다시 구워야 한다.</summary>
        public static Mesh Rebuild(PlanetGround ground)
        {
            Mesh mesh = BuildTop(ground.CreateSurface(), ground.Terrain);
            mesh.name = ground.gameObject.scene.name + "_Ground";
            if (!AssetDatabase.IsValidFolder(MeshFolder))
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(MeshFolder).Replace('\\', '/'), System.IO.Path.GetFileName(MeshFolder));
            string path = $"{MeshFolder}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                existing = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, existing); // 같은 에셋을 유지해 씬 연결이 끊기지 않게
                Object.DestroyImmediate(mesh);
            }
            AssetDatabase.SaveAssetIfDirty(existing);

            if (ground.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = existing;
            if (ground.TryGetComponent(out MeshCollider collider))
            {
                collider.sharedMesh = null; // 같은 에셋이면 다시 넣어야 충돌 모양이 갱신된다
                collider.sharedMesh = existing;
            }
            EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
            return existing;
        }

        [MenuItem("Tools/Planet/Snap Selection (Tilted)")]
        private static void SnapTilted() => SnapSelection(true);

        [MenuItem("Tools/Planet/Snap Selection (Upright)")]
        private static void SnapUpright() => SnapSelection(false);

        private static void SnapSelection(bool tilt)
        {
            var ground = Object.FindFirstObjectByType<PlanetGround>();
            if (ground == null) return;
            PlanetSurface surface = ground.CreateSurface();
            foreach (Transform t in Selection.transforms)
            {
                Undo.RecordObject(t, "Snap to planet ground");
                Place(t, surface, 0f, tilt);
            }
        }

        /// <summary>땅 위 height에 놓는다. tilt면 지금 위쪽을 땅이 보는 방향으로 돌린다 (여러 번 해도 같은 결과).</summary>
        public static void Place(Transform t, in PlanetSurface surface, float height, bool tilt)
        {
            Vector3 p = t.position;
            var xz = new float2(p.x, p.z);
            t.position = new Vector3(p.x, surface.HeightAt(xz) + height, p.z);
            if (tilt) t.rotation = Quaternion.FromToRotation(t.up, surface.NormalAt(xz)) * t.rotation;
        }

        // 땅 메시 (게임 중 GroundChunks와 같은 모양: 같은 LowPolyGrid — 흔든 격자점, 칸마다 섞인 대각선, 행성 밖 점은 테두리 원 위).
        // 삼각형마다 꼭짓점을 따로 둬 면 법선과 한 색(GroundTone)으로 칠한다.
        private static Mesh BuildTop(in PlanetSurface surface, TerrainSettings terrain)
        {
            LowPolyGrid grid = surface.IsLowPoly ? surface.Grid : new LowPolyGrid(DefaultCell, 0f, surface.WalkRadius, 1u);
            float cell = grid.Cell;
            int half = (int)math.ceil(surface.WalkRadius / cell);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int z = -half; z < half; z++)
                for (int x = -half; x < half; x++)
                {
                    var c = new int2(x, z);
                    if (!Inside(c, cell, surface) && !Inside(c + new int2(1, 0), cell, surface)
                        && !Inside(c + new int2(0, 1), cell, surface) && !Inside(c + 1, cell, surface)) continue;
                    grid.Triangles(c, out int2 a0, out int2 a1, out int2 a2, out int2 b0, out int2 b1, out int2 b2);
                    AddFace(Point(grid, a0, surface), Point(grid, a1, surface), Point(grid, a2, surface), surface, terrain, vertices, normals, colors, triangles);
                    AddFace(Point(grid, b0, surface), Point(grid, b1, surface), Point(grid, b2, surface), surface, terrain, vertices, normals, colors, triangles);
                }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static bool Inside(int2 index, float cell, in PlanetSurface surface) => math.length((float2)index * cell) < surface.WalkRadius;

        private static Vector3 Point(in LowPolyGrid grid, int2 index, in PlanetSurface surface)
        {
            float2 p = grid.Vertex(index);
            return new Vector3(p.x, surface.SmoothHeightAt(p), p.y);
        }

        private static void AddFace(Vector3 a, Vector3 b, Vector3 c, in PlanetSurface surface, TerrainSettings terrain,
            List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vector3 mid = (a + b + c) / 3f;
            Color color = terrain != null
                ? terrain.ToneColor(GroundTone.At(new float2(mid.x, mid.z), surface.Relief.Offset, terrain.PatchSize))
                : Color.white;
            foreach (Vector3 v in new[] { a, b, c })
            {
                triangles.Add(vertices.Count);
                vertices.Add(v);
                normals.Add(n);
                colors.Add(color);
            }
        }
    }
}
