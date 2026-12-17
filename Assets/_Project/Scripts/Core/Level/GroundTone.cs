using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 땅 삼각형 하나의 색 톤 (0 = 어두운 얼룩, 0.5 = 기본 바닥, 1 = 밝은 모래). 넓은 노이즈로 패치를 만들고,
    /// 삼각형 중심에서 한 번만 읽어 색이 삼각형 경계에서 딱 떨어진다(저폴리). 약간의 면별 흔들림으로 이웃 면도 조금씩 다르다.
    /// 실행: 모두, 로컬 (그림 전용). 순수 C#.
    /// </summary>
    public static class GroundTone
    {
        private const float FaceVariation = 0.12f;

        /// <param name="centroid">삼각형 중심 (XZ).</param>
        /// <param name="offset">행성 시드에서 나온 노이즈 시작점 (<see cref="TerrainShape.Offset"/>).</param>
        /// <param name="patchSize">패치 하나의 대략 크기 (m).</param>
        public static float At(float2 centroid, float2 offset, float patchSize)
        {
            float patch = noise.snoise(centroid / math.max(patchSize, 1e-3f) + offset.yx * 0.37f + 17.3f);
            float face = noise.snoise(centroid * 0.83f + offset * 0.71f);
            return math.saturate(0.5f + 0.5f * patch + FaceVariation * face);
        }
    }
}
