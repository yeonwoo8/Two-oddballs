using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 탄·조준선을 그릴 높이. 행성의 둥근 모양은 따라가고 파인 구덩이는 무시해 그 위를 곧게 지나간다.
    /// 구덩이 안에서 쏘면 낮은 총구에서 시작해 몇 m에 걸쳐 원래 높이로 올라온다.
    /// 그림 전용 (판정은 XZ 평면). 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public readonly struct ShotPath
    {
        private readonly float2 _muzzle;
        private readonly float _height;
        private readonly float _drop;
        private readonly float _riseDistance;

        /// <param name="height">총구가 발밑 땅에서 떠 있는 높이.</param>
        /// <param name="drop">총구 자리가 파인 깊이 (구덩이 밖이면 0).</param>
        /// <param name="riseDistance">이 거리(m)에 걸쳐 올라온다.</param>
        public ShotPath(float2 muzzle, float height, float drop, float riseDistance)
        {
            _muzzle = muzzle;
            _height = height;
            _drop = drop;
            _riseDistance = math.max(riseDistance, 1e-3f);
        }

        /// <summary>그 자리에서 "파이기 전 땅" 위로 얼마나 떠 있나 (m).</summary>
        public float HeightAt(float2 xz)
        {
            if (_drop <= 0f) return _height;
            float left = 1f - math.saturate(math.distance(xz, _muzzle) / _riseDistance);
            return _height - _drop * left * left; // 갈수록 완만하게: 꺾인 데 없이 원래 높이에 닿는다
        }
    }
}
