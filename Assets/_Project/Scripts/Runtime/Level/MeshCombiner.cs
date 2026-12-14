using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Level
{
    /// <summary>
    /// 작은 메시 여러 개를 자리·회전·크기를 주어 하나로 이어 붙인다 (벽 하나 = 렌더러 하나).
    /// <c>Mesh.CombineMeshes</c>는 부를 때마다 배열을 새로 만들어야 해서, 원본을 한 번만 읽어 두고 버퍼를 다시 쓴다.
    /// 실행: 모두, 로컬. 메인 스레드 전용.
    /// </summary>
    public sealed class MeshCombiner
    {
        private sealed class Source
        {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uvs;
            public int[] Triangles;
        }

        private readonly Dictionary<Mesh, Source> _sources = new Dictionary<Mesh, Source>();
        private Matrix4x4 _toLocal;
        private Vector3[] _vertices = new Vector3[4096];
        private Vector3[] _normals = new Vector3[4096];
        private Vector2[] _uvs = new Vector2[4096];
        private int[] _triangles = new int[8192];
        private int _vertexCount, _indexCount;

        /// <summary>새로 모으기 시작. 결과는 target 기준 좌표가 된다 (target이 축마다 다른 크기여도 모양이 그대로 보이게).</summary>
        public void Begin(Transform target)
        {
            _toLocal = target.worldToLocalMatrix;
            _vertexCount = 0;
            _indexCount = 0;
        }

        /// <summary>월드 좌표로 놓는다. 크기는 축마다 달라도 된다 (법선은 바로잡는다).</summary>
        public void Add(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (!_sources.TryGetValue(mesh, out Source s))
            {
                s = new Source { Vertices = mesh.vertices, Normals = mesh.normals, Uvs = mesh.uv, Triangles = mesh.triangles };
                _sources.Add(mesh, s);
            }

            // 원본 → 결과 좌표를 행렬 하나로 합쳐 정점마다 곱셈 한 번
            Matrix4x4 m = _toLocal * Matrix4x4.TRS(position, rotation, scale);
            Matrix4x4 n = m.inverse.transpose;
            int count = s.Vertices.Length;
            Reserve(_vertexCount + count, _indexCount + s.Triangles.Length);
            for (int i = 0; i < count; i++)
            {
                Vector3 v = s.Vertices[i], d = s.Normals[i];
                ref Vector3 outV = ref _vertices[_vertexCount + i];
                outV.x = m.m00 * v.x + m.m01 * v.y + m.m02 * v.z + m.m03;
                outV.y = m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13;
                outV.z = m.m20 * v.x + m.m21 * v.y + m.m22 * v.z + m.m23;
                float x = n.m00 * d.x + n.m01 * d.y + n.m02 * d.z;
                float y = n.m10 * d.x + n.m11 * d.y + n.m12 * d.z;
                float z = n.m20 * d.x + n.m21 * d.y + n.m22 * d.z;
                float inverseLength = 1f / Mathf.Sqrt(x * x + y * y + z * z);
                ref Vector3 outN = ref _normals[_vertexCount + i];
                outN.x = x * inverseLength;
                outN.y = y * inverseLength;
                outN.z = z * inverseLength;
            }
            Array.Copy(s.Uvs, 0, _uvs, _vertexCount, count);
            for (int i = 0; i < s.Triangles.Length; i++) _triangles[_indexCount + i] = _vertexCount + s.Triangles[i];
            _vertexCount += count;
            _indexCount += s.Triangles.Length;
        }

        public void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = _vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices, 0, _vertexCount);
            mesh.SetNormals(_normals, 0, _vertexCount);
            mesh.SetUVs(0, _uvs, 0, _vertexCount);
            mesh.SetTriangles(_triangles, 0, _indexCount, 0); // 경계 상자도 같이 계산된다
        }

        private void Reserve(int vertices, int indices)
        {
            if (vertices > _vertices.Length)
            {
                int size = Mathf.NextPowerOfTwo(vertices);
                Array.Resize(ref _vertices, size);
                Array.Resize(ref _normals, size);
                Array.Resize(ref _uvs, size);
            }
            if (indices > _triangles.Length) Array.Resize(ref _triangles, Mathf.NextPowerOfTwo(indices));
        }
    }
}
