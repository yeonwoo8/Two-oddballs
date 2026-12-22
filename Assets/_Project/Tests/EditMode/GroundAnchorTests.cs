using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>배치물을 땅에 맞추는 규칙: 덮는 땅의 평균 높이, 밑바닥 기준, 여러 번 맞춰도 같은 결과.</summary>
    public sealed class GroundAnchorTests
    {
        private GameObject _go;

        [TearDown]
        public void Clean()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        private static PlanetSurface Hilly() =>
            new PlanetSurface(45f, new TerrainShape(0.6f, 20f, 7, edgeWidth: 5f, edgeDrop: 1f, cell: 3f, bump: 0.2f, jitter: 0.22f));

        [Test]
        public void RestHeight_OnFlatGround_IsZero()
        {
            var flat = new PlanetSurface(45f);
            Assert.AreEqual(0f, flat.RestHeight(new float2(-2f), new float2(2f)), 1e-5f);
        }

        [Test]
        public void RestHeight_IsBetweenLowestAndHighestGroundUnderneath()
        {
            PlanetSurface surface = Hilly();
            for (int i = 0; i < 20; i++)
            {
                var min = new float2(-30f + i * 3f, 10f - i);
                float2 max = min + new float2(3f, 2f);
                float lo = float.MaxValue, hi = float.MinValue;
                for (int z = 0; z < 5; z++)
                    for (int x = 0; x < 5; x++)
                    {
                        float h = surface.HeightAt(math.lerp(min, max, new float2(x, z) / 4f));
                        lo = math.min(lo, h);
                        hi = math.max(hi, h);
                    }
                float rest = surface.RestHeight(min, max);
                Assert.GreaterOrEqual(rest, lo - 1e-4f);
                Assert.LessOrEqual(rest, hi + 1e-4f);
                Assert.AreEqual(lo, surface.LowestHeight(min, max), 1e-5f);
            }
        }

        [Test]
        public void Snap_PutsModelBottomSinkBelowGround()
        {
            _go = GameObject.CreatePrimitive(PrimitiveType.Cube); // 1m 상자, 피벗이 가운데
            _go.transform.position = new Vector3(3f, 5f, 4f);
            GroundAnchor anchor = _go.AddComponent<GroundAnchor>(); // 기본: 밑바닥 기준, 0.1m 파묻힘
            anchor.Snap(new PlanetSurface(45f));
            Assert.AreEqual(-0.1f, _go.GetComponent<Renderer>().bounds.min.y, 1e-4f);
            Assert.AreEqual(0.4f, _go.transform.position.y, 1e-4f, "피벗이 가운데여도 반쯤 묻히지 않아야 함");
        }

        [Test]
        public void Snap_Keep_DoesNotTouchRotation()
        {
            _go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Quaternion art = Quaternion.Euler(12f, 70f, -8f);
            _go.transform.SetPositionAndRotation(new Vector3(-15f, 2f, 9f), art);
            _go.AddComponent<GroundAnchor>().Snap(Hilly());
            Assert.Less(Quaternion.Angle(art, _go.transform.rotation), 0.01f);
        }

        [Test]
        public void Snap_FollowSlope_Twice_DoesNotDrift()
        {
            PlanetSurface surface = Hilly();
            _go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _go.transform.SetPositionAndRotation(new Vector3(20f, 1f, 18f), Quaternion.Euler(0f, 123f, 0f));
            GroundAnchor anchor = _go.AddComponent<GroundAnchor>();
            var so = new UnityEditor.SerializedObject(anchor);
            so.FindProperty("_tilt").enumValueIndex = (int)GroundAnchor.Tilt.FollowSlope;
            so.ApplyModifiedPropertiesWithoutUndo();
            anchor.Snap(surface);
            Quaternion first = _go.transform.rotation;
            for (int i = 0; i < 5; i++) anchor.Snap(surface);
            Assert.Less(Quaternion.Angle(first, _go.transform.rotation), 0.01f);
        }

        [Test]
        public void Snap_Twice_GivesSameResult()
        {
            PlanetSurface surface = Hilly();
            _go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _go.transform.SetPositionAndRotation(new Vector3(12f, 3f, -20f), Quaternion.Euler(10f, 35f, 5f));
            GroundAnchor anchor = _go.AddComponent<GroundAnchor>();
            var so = new UnityEditor.SerializedObject(anchor);
            so.FindProperty("_tilt").enumValueIndex = (int)GroundAnchor.Tilt.Upright;
            so.ApplyModifiedPropertiesWithoutUndo();
            anchor.Snap(surface);
            Vector3 p = _go.transform.position;
            Quaternion r = _go.transform.rotation;
            anchor.Snap(surface);
            Assert.AreEqual(p.y, _go.transform.position.y, 1e-4f);
            Assert.Less(Quaternion.Angle(r, _go.transform.rotation), 0.01f);
            Assert.Less(Vector3.Angle(Vector3.up, _go.transform.up), 0.01f, "똑바로 서야 함");
            Assert.AreEqual(35f, _go.transform.eulerAngles.y, 1f, "보던 방향은 거의 그대로");
        }
    }
}
