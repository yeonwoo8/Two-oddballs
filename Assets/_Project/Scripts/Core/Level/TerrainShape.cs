using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 땅의 기복(언덕) 설정값. 시드로 정해지는 노이즈라 모두 같은 언덕을 본다 (동기화 없음).
    /// <see cref="FlatCenter"/>에서 <see cref="FlatCenterRadius"/> 안은 평지(Y1 착륙 지점, Y2 중앙), 바깥 <see cref="EdgeWidth"/>는 언덕이 사라지며 <see cref="EdgeDrop"/>만큼 내려간다.
    /// <see cref="Cell"/>이 있으면 저폴리: 높이는 그 간격 격자점에서만 재고 칸마다 삼각형 두 개의 평면으로 잇는다 (<see cref="PlanetSurface"/>).
    /// 기본값(default)은 기복 없음. 실행: 모두. 순수 C#.
    /// </summary>
    public readonly struct TerrainShape
    {
        /// <summary>언덕 높이 (m, ±).</summary>
        public readonly float Amplitude;
        /// <summary>언덕 하나의 폭 (m). 클수록 완만하다.</summary>
        public readonly float Wavelength;
        /// <summary>평지의 중심 (XZ, m).</summary>
        public readonly float2 FlatCenter;
        /// <summary>평지 반경 (m). 0 = 평지 없음.</summary>
        public readonly float FlatCenterRadius;
        /// <summary>평지에서 언덕으로 넘어가는 거리 (m).</summary>
        public readonly float FlatBlend;
        /// <summary>가장자리에서 언덕이 사라지고 내려가는 폭 (m).</summary>
        public readonly float EdgeWidth;
        /// <summary>가장자리 끝이 가운데보다 낮은 정도 (m).</summary>
        public readonly float EdgeDrop;
        /// <summary>저폴리 격자 간격 (m). 0 = 매끈한 공식.</summary>
        public readonly float Cell;
        /// <summary>저폴리 격자점마다 더하는 잔 울퉁불퉁함 (m, ±). 이웃 면이 조금씩 다른 방향을 봐 면이 드러난다. 격자가 있을 때만.</summary>
        public readonly float Bump;
        /// <summary>저폴리 격자점을 XZ로 흔드는 정도 (칸 크기의 ±비율). 격자 티를 없앤다.</summary>
        public readonly float Jitter;
        /// <summary>시드로 정한 노이즈 시작점.</summary>
        public readonly float2 Offset;

        public TerrainShape(float amplitude, float wavelength, int seed,
            float flatCenterRadius = 0f, float flatBlend = 0f, float edgeWidth = 0f, float edgeDrop = 0f, float2 flatCenter = default, float cell = 0f, float bump = 0f, float jitter = 0f)
        {
            Jitter = math.clamp(jitter, 0f, LowPolyGrid.MaxJitter);
            Cell = math.max(0f, cell);
            Bump = math.max(0f, bump);
            FlatCenter = flatCenter;
            Amplitude = math.max(0f, amplitude);
            Wavelength = math.max(0f, wavelength);
            FlatCenterRadius = math.max(0f, flatCenterRadius);
            FlatBlend = math.max(0f, flatBlend);
            EdgeWidth = math.max(0f, edgeWidth);
            EdgeDrop = math.max(0f, edgeDrop);
            // 좌표가 너무 크면 float 정밀도가 떨어지므로 ±100 안에서 고른다
            Offset = new Random(math.hash(new int2(seed, 0x5EED)) | 1u).NextFloat2(-100f, 100f);
        }

        /// <summary>언덕이 있나 (가장자리 내려감만 있어도 기복으로 본다).</summary>
        public bool HasRelief => (Amplitude > 0f && Wavelength > 0f) || (EdgeWidth > 0f && EdgeDrop > 0f) || (Cell > 0f && Bump > 0f);

        /// <summary>
        /// 행성 중심에서 distance 떨어진 xz의 기복 높이 (m). 평지 = 0, 가장자리 끝 = −EdgeDrop.
        /// </summary>
        public float HeightAt(float2 xz, float distance, float walkRadius)
        {
            float edge = EdgeWidth > 0f ? math.smoothstep(walkRadius - EdgeWidth, walkRadius, distance) : 0f;
            float center = FlatCenterRadius > 0f
                ? math.smoothstep(FlatCenterRadius, FlatCenterRadius + math.max(FlatBlend, 1e-3f), math.distance(xz, FlatCenter))
                : 1f;
            float hills = 0f;
            if (Amplitude > 0f && Wavelength > 0f)
                hills = Amplitude * noise.snoise(xz / Wavelength + Offset);
            // 격자점마다 거의 제멋대로인 값 (격자 간격보다 촘촘한 노이즈를 격자점에서만 읽는다)
            if (Cell > 0f && Bump > 0f)
                hills += Bump * noise.snoise(xz * (0.61f / Cell) + Offset.yx);
            return hills * center * (1f - edge) - EdgeDrop * edge;
        }
    }
}
