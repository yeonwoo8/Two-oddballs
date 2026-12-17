using System.Collections.Generic;
using Game.Level;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 행성 씬 작업 도구 (Tools > Planet). 땅 모양은 <see cref="PlanetGround"/>의 값이 원본이고 메시는 거기서 굽는다.
    ///   Rebuild Ground: 열린 씬의 PlanetGround 값으로 땅 메시 에셋을 다시 굽고 MeshFilter·MeshCollider에 연결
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
            foreach (PlanetGround ground in Object.FindObjectsByType<PlanetGround>(FindObjectsSortMode.None)) Rebuild(ground);
        }

        /// <summary>땅 메시를 설정값으로 다시 굽는다. 끝나면 NavMesh도 다시 구워야 한다.</summary>
        public static Mesh Rebuild(PlanetGround ground)
        {
            Mesh mesh = BuildTop(ground.CreateSurface());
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

        // 격자 땅 (게임 중 GroundChunks와 같은 모양: 같은 격자·대각선, 행성 밖 격자점은 테두리 원 위로 당겨 붙인다).
        // 삼각형마다 꼭짓점을 따로 둬 면 법선으로 칠한다 (저폴리).
        private static Mesh BuildTop(in PlanetSurface surface)
        {
            float cell = surface.Relief.Cell > 0f ? surface.Relief.Cell : DefaultCell;
            int half = (int)math.ceil(surface.WalkRadius / cell);
            int side = 2 * half + 1;
            var grid = new Vector3[side * side];
            var inside = new bool[grid.Length];
            for (int z = 0; z < side; z++)
                for (int x = 0; x < side; x++)
                {
                    int i = z * side + x;
                    float2 p = new float2(x - half, z - half) * cell;
                    float r = math.length(p);
                    inside[i] = r < surface.WalkRadius;
                    if (r > surface.WalkRadius) p *= surface.WalkRadius / r;
                    grid[i] = new Vector3(p.x, surface.SmoothHeightAt(p), p.y);
                }

            var vertices = new List<Vector3>((side - 1) * (side - 1) * 6);
            var normals = new List<Vector3>(vertices.Capacity);
            var triangles = new List<int>(vertices.Capacity);
            for (int z = 0; z < side - 1; z++)
                for (int x = 0; x < side - 1; x++)
                {
                    int a = z * side + x, b = a + 1, d = a + side, e = d + 1;
                    if (!inside[a] && !inside[b] && !inside[d] && !inside[e]) continue;
                    AddFace(grid[a], grid[d], grid[b], vertices, normals, triangles);
                    AddFace(grid[b], grid[d], grid[e], vertices, normals, triangles);
                }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddFace(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            triangles.Add(vertices.Count); vertices.Add(a); normals.Add(n);
            triangles.Add(vertices.Count); vertices.Add(b); normals.Add(n);
            triangles.Add(vertices.Count); vertices.Add(c); normals.Add(n);
        }
    }
}
