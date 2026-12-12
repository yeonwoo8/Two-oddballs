using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 돔 행성 메시 만들기 (시제품). 윗면은 <see cref="PlanetSurface"/> 공식 그대로, 몸통은 가장자리 경사를 이어받아
    /// 둥글게 말려 내려가는 덩어리. 단면(반지름, 높이)을 세로축으로 돌려 만든다.
    /// 실행: 모두, 로컬 (곡률을 바꿀 때만).
    /// </summary>
    public static class PlanetDomeMesh
    {
        private const int Segments = 96;
        private const int TopRings = 40;
        private const int ShoulderRings = 8;
        private const int BellyRings = 16;

        /// <summary>걷는 윗면 (충돌체로도 쓴다).</summary>
        public static Mesh BuildTop(in PlanetSurface surface)
        {
            var profile = new List<float2>(TopRings + 1);
            for (int i = 0; i <= TopRings; i++)
            {
                float r = surface.WalkRadius * i / TopRings;
                profile.Add(new float2(r, surface.HeightAt(new float2(r, 0f))));
            }
            return Revolve("DomeTop", profile);
        }

        /// <summary>윗면 아래 몸통. 어깨(shoulder)만큼 둥글게 꺾인 뒤 아래로 모인다.</summary>
        public static Mesh BuildBody(in PlanetSurface surface, float shoulder, float depthRatio)
        {
            float slope = math.radians(surface.EdgeSlopeDegrees);
            float2 edge = new float2(surface.WalkRadius, surface.HeightAt(new float2(surface.WalkRadius, 0f)));
            var profile = new List<float2>(ShoulderRings + BellyRings + 1);
            for (int i = 0; i <= ShoulderRings; i++)
            {
                float a = math.lerp(slope, math.PI * 0.5f, (float)i / ShoulderRings);
                profile.Add(edge + shoulder * new float2(math.sin(a) - math.sin(slope), math.cos(a) - math.cos(slope)));
            }
            float2 widest = profile[profile.Count - 1];
            for (int i = 1; i <= BellyRings; i++)
            {
                math.sincos(math.PI * 0.5f * i / BellyRings, out float sin, out float cos);
                profile.Add(new float2(widest.x * cos, widest.y - widest.x * depthRatio * sin));
            }
            return Revolve("DomeBody", profile);
        }

        // 바깥(위)에서 보이는 방향으로 감는다
        private static Mesh Revolve(string name, List<float2> profile)
        {
            int columns = Segments + 1;
            var vertices = new Vector3[profile.Count * columns];
            for (int r = 0; r < profile.Count; r++)
                for (int s = 0; s < columns; s++)
                {
                    math.sincos(2f * math.PI * (s % Segments) / Segments, out float sin, out float cos);
                    vertices[r * columns + s] = new Vector3(profile[r].x * cos, profile[r].y, profile[r].x * sin);
                }

            var triangles = new int[(profile.Count - 1) * Segments * 6];
            int t = 0;
            for (int r = 0; r < profile.Count - 1; r++)
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * columns + s, b = a + 1, c = a + columns, d = c + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                    triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
                }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
