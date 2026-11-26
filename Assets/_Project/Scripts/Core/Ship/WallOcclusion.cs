using Unity.Mathematics;

namespace Game.Ship
{
    /// <summary>
    /// 쿼터뷰에서 카메라와 플레이어 사이를 가리는 벽 조각을 고르는 규칙.
    /// 원형 방의 벽 조각은 방 중심에서 바깥을 향하므로, 조각의 방향이 "카메라 쪽"(카메라 forward의 반대)과
    /// 가까우면 가리는 벽으로 본다. 레이캐스트 없이 각도만 비교한다.
    /// 실행: 각자 로컬 (표시만 바꾼다). 순수 C#.
    /// </summary>
    public static class WallOcclusion
    {
        /// <summary>
        /// 이 벽 조각을 숨길지 정한다.
        /// </summary>
        /// <param name="pieceOffsetXZ">방 중심 → 조각 중심 (수평).</param>
        /// <param name="cameraForwardXZ">카메라가 바라보는 방향 (수평).</param>
        /// <param name="minDot">카메라 쪽 방향과의 cos 값이 이보다 크면 숨긴다. 0.5 = 좌우 60° 안.</param>
        public static bool ShouldHide(float2 pieceOffsetXZ, float2 cameraForwardXZ, float minDot)
        {
            float pieceLenSq = math.lengthsq(pieceOffsetXZ);
            float camLenSq = math.lengthsq(cameraForwardXZ);
            // 중심에 있는 조각이나 바로 위에서 내려다보는 카메라는 방향이 없다: 숨기지 않는다
            if (pieceLenSq < 1e-6f || camLenSq < 1e-6f) return false;

            float2 toCamera = -cameraForwardXZ * math.rsqrt(camLenSq);
            float2 piece = pieceOffsetXZ * math.rsqrt(pieceLenSq);
            return math.dot(piece, toCamera) > minDot;
        }
    }
}
