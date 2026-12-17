using System;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 이 행성 땅의 모양 (<see cref="PlanetSurface"/>)을 씬에 둔 것. 행성마다 하나. 땅 메시는 이 값으로 구운 에셋이다
    /// (Tools > Planet > Rebuild Ground). 탄·조준선·몬스터처럼 XZ로 계산하는 것들이 높이를 여기서 묻는다.
    /// 행성이 없으면(우주선만 있을 때) 높이 0인 평지로 본다. 중심은 씬 원점.
    /// 파일 수 있는 행성은 <see cref="CraterSync"/>가 구덩이 목록을 넣어 주고, 그만큼 낮아진 높이를 돌려준다.
    /// 실행: 모두, 로컬 (같은 공식 + 동기화된 구덩이 목록이라 높이는 동기화하지 않음).
    /// </summary>
    public sealed class PlanetGround : MonoBehaviour
    {
        [Tooltip("언덕 모양. 비우면 평평")]
        [SerializeField] private TerrainSettings _terrain;
        [Tooltip("걸어 다니는 반경 (m)")]
        [SerializeField, Min(1f)] private float _walkRadius = 45f;

        [Tooltip("구덩이 안에서 쏜 탄·조준선이 이 거리(m)에 걸쳐 원래 높이로 올라온다 (그림만)")]
        [SerializeField, Min(0.1f)] private float _shotRiseDistance = 6f;

        /// <summary>땅 모양·색 설정 (없으면 null = 평평, 색은 머티리얼 그대로).</summary>
        public TerrainSettings Terrain => _terrain;

        /// <summary>지금 행성의 땅 (없으면 null).</summary>
        public static PlanetGround Current { get; private set; }

        /// <summary>파이기 전의 땅 모양.</summary>
        public PlanetSurface Surface { get; private set; }

        /// <summary>파인 구덩이들 (파이지 않는 행성이면 null).</summary>
        public CraterField Craters { get; private set; }

        /// <summary>새 구덩이가 땅 높이에 반영된 직후. 실행: 모두, 로컬.</summary>
        public event Action<Crater> Dug;

        private void Awake() => Surface = CreateSurface();
        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>지금 설정값의 땅 모양 (메시 굽기·레벨 검증용. 게임 중에는 <see cref="Surface"/>).</summary>
        public PlanetSurface CreateSurface() => new PlanetSurface(_walkRadius, _terrain != null ? _terrain.Shape : default);

        /// <summary>이 행성을 파일 수 있게 한다.</summary>
        public void UseCraters(CraterField craters) => Craters = craters;

        /// <summary>구덩이 하나를 땅에 반영한다 (판정이 끝난 것, <see cref="UseCraters"/> 뒤에).</summary>
        public void Dig(in Crater crater)
        {
            Craters.Add(crater);
            Dug?.Invoke(crater);
        }

        /// <summary>이 땅의 높이 (구덩이 포함).</summary>
        public float GroundHeight(float2 xz) => Surface.HeightAt(xz, Craters);

        /// <summary>커서 광선이 가리키는 땅 위치. 구덩이 안이면 낮아진 바닥까지 광선을 더 따라간다.</summary>
        public bool TryPoint(float3 origin, float3 direction, out float2 xz)
        {
            if (!Surface.TryPoint(origin, direction, out xz)) return false;
            if (Craters == null || direction.y > -0.2f) return true; // 거의 수평이면 조금만 낮아져도 멀리 밀린다
            float2 top = xz;
            for (int i = 0; i < 3; i++) xz = top + direction.xz * (Craters.DepthAt(xz) / -direction.y);
            return true;
        }

        /// <summary>그 자리 땅 높이 (월드 Y).</summary>
        public static float HeightAt(float2 xz) => Current != null ? Current.GroundHeight(xz) : 0f;

        /// <summary>그 자리 땅에서 height만큼 위의 월드 위치.</summary>
        public static Vector3 PointAbove(float2 xz, float height) => new Vector3(xz.x, HeightAt(xz) + height, xz.y);

        /// <summary>그 총구에서 나가는 탄·조준선의 높이. height = 총구가 땅에서 떠 있는 높이.</summary>
        public static ShotPath ShotFrom(float2 muzzle, float height)
        {
            bool dug = Current != null && Current.Craters != null;
            return new ShotPath(muzzle, height, dug ? Current.Craters.DepthAt(muzzle) : 0f, Current != null ? Current._shotRiseDistance : 0f);
        }

        /// <summary>탄·조준선이 그 자리를 지날 때의 월드 위치 (구덩이는 무시하고 곧게).</summary>
        public static Vector3 PointOn(in ShotPath path, float2 xz) => PointAboveUndug(xz, path.HeightAt(xz));

        /// <summary>파이기 전 땅에서 height만큼 위의 월드 위치.</summary>
        public static Vector3 PointAboveUndug(float2 xz, float height) =>
            new Vector3(xz.x, (Current != null ? Current.Surface.HeightAt(xz) : 0f) + height, xz.y);

        /// <summary>월드 위치가 땅에서 얼마나 떠 있나 (m).</summary>
        public static float HeightAbove(Vector3 position) => position.y - HeightAt(new float2(position.x, position.z));
    }
}
