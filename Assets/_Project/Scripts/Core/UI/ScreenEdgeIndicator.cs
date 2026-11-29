using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 화면 밖 대상을 가리키는 표시의 위치: 화면 중심에서 대상 쪽으로 그은 선이 화면 가장자리(여백 안쪽)와 만나는 점.
    /// 실행: 각자 로컬 (HUD). 순수 C#.
    /// </summary>
    public static class ScreenEdgeIndicator
    {
        /// <summary>
        /// 대상이 화면 안이면 false. 밖이면 가장자리 위치와 방향(라디안, +X 기준 반시계)을 준다.
        /// </summary>
        /// <param name="screenPoint">대상의 화면 좌표 (픽셀, 왼쪽 아래 원점)</param>
        /// <param name="behindCamera">대상이 카메라 뒤 (화면 좌표가 뒤집혀 나오므로 방향을 반대로)</param>
        public static bool TryPlace(float2 screenPoint, bool behindCamera, float2 screenSize, float margin,
            out float2 edgePoint, out float angle)
        {
            edgePoint = float2.zero;
            angle = 0f;
            float2 center = screenSize * 0.5f;
            float2 offset = screenPoint - center;
            if (behindCamera) offset = -offset;

            float2 half = center - margin;
            bool inside = !behindCamera && math.abs(offset.x) <= half.x && math.abs(offset.y) <= half.y;
            if (inside) return false;
            if (math.lengthsq(offset) < 1e-6f) offset = new float2(0f, -1f); // 정확히 뒤: 아래쪽

            // 가장자리 직사각형까지 늘리거나 줄인다 (가까운 변에 닿는 비율)
            float scale = math.min(half.x / math.max(math.abs(offset.x), 1e-6f), half.y / math.max(math.abs(offset.y), 1e-6f));
            edgePoint = center + offset * scale;
            angle = math.atan2(offset.y, offset.x);
            return true;
        }
    }
}
