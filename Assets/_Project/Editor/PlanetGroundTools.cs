using System.Collections.Generic;
using Game.Level;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 둥근 행성 씬 작업 도구 (Tools > Planet). 땅 모양은 <see cref="PlanetGround"/>의 값이 원본이고 메시는 거기서 굽는다.
    ///   Rebuild Ground: 열린 씬의 PlanetGround 값으로 땅 메시 에셋을 다시 굽고 MeshFilter·MeshCollider에 연결
    ///   Snap Selection: 고른 물건을 땅 높이에 놓는다 (Tilted: 경사에 맞춰 기울임 = 소품 / Upright: 세운 채 = 지점)
    /// 실행: 에디터 전용.
    /// </summary>
    public static class PlanetGroundTools
    {
        private const string MeshFolder = "Assets/_Project/Art/Models/Planets/Generated";
        private const int Segments = 96;
        private const int Rings = 40;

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

        // 높이 공식의 단면을 세로축으로 돌린 윗면
        private static Mesh BuildTop(in PlanetSurface surface)
        {
            const int columns = Segments + 1;
            var vertices = new Vector3[(Rings + 1) * columns];
            var normals = new Vector3[vertices.Length];
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s < columns; s++)
                {
                    math.sincos(2f * math.PI * (s % Segments) / Segments, out float sin, out float cos);
                    float2 xz = new float2(cos, sin) * (surface.WalkRadius * r / Rings);
                    vertices[r * columns + s] = new Vector3(xz.x, surface.HeightAt(xz), xz.y);
                    normals[r * columns + s] = surface.NormalAt(xz);
                }

            var triangles = new List<int>(Rings * Segments * 6);
            for (int r = 0; r < Rings; r++)
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * columns + s, b = a + 1, c = a + columns, d = c + 1;
                    if (r > 0) { triangles.Add(a); triangles.Add(b); triangles.Add(c); } // 가운데 고리는 a와 b가 같은 점
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }

            var mesh = new Mesh { vertices = vertices, normals = normals };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
