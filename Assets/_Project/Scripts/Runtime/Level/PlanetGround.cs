using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 이 행성 땅의 모양 (<see cref="PlanetSurface"/>)을 씬에 둔 것. 행성마다 하나. 땅 메시는 이 값으로 구운 에셋이다
    /// (Tools > Planet > Rebuild Ground). 탄·조준선·몬스터처럼 XZ로 계산하는 것들이 높이를 여기서 묻는다.
    /// 행성이 없으면(우주선만 있을 때) 높이 0인 평지로 본다. 중심은 씬 원점.
    /// 실행: 모두, 로컬 (같은 공식이라 동기화 없음).
    /// </summary>
    public sealed class PlanetGround : MonoBehaviour
    {
        [Tooltip("땅의 곡률 반지름 (m). 작을수록 둥글다. 0 = 평평")]
        [SerializeField, Min(0f)] private float _curvatureRadius = 60f;
        [Tooltip("걸어 다니는 반경 (m)")]
        [SerializeField, Min(1f)] private float _walkRadius = 30f;

        /// <summary>지금 행성의 땅 (없으면 null).</summary>
        public static PlanetGround Current { get; private set; }

        public PlanetSurface Surface { get; private set; }

        private void Awake() => Surface = CreateSurface();
        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>지금 설정값의 땅 모양 (메시 굽기·레벨 검증용. 게임 중에는 <see cref="Surface"/>).</summary>
        public PlanetSurface CreateSurface() => new PlanetSurface(_curvatureRadius, _walkRadius);

        /// <summary>그 자리 땅 높이 (월드 Y).</summary>
        public static float HeightAt(float2 xz) => Current != null ? Current.Surface.HeightAt(xz) : 0f;

        /// <summary>그 자리 땅에서 height만큼 위의 월드 위치.</summary>
        public static Vector3 PointAbove(float2 xz, float height) => new Vector3(xz.x, HeightAt(xz) + height, xz.y);

        /// <summary>월드 위치가 땅에서 얼마나 떠 있나 (m).</summary>
        public static float HeightAbove(Vector3 position) => position.y - HeightAt(new float2(position.x, position.z));
    }
}
