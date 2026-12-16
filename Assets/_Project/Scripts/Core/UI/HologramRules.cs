using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 마우스를 올렸을 때만 열리는 표시의 여닫기: 잠깐 스친 것은 무시하고, 벗어나도 조금 늦게 닫는다 (전투 중 깜빡임 방지).
    /// 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public struct HoverGate
    {
        private float _pending;

        public bool IsOpen { get; private set; }

        /// <summary>한 프레임 진행. 반환: 지금 열려 있나.</summary>
        public bool Step(bool hovering, float deltaTime, float openDelay, float closeDelay)
        {
            if (hovering == IsOpen)
            {
                _pending = 0f;
                return IsOpen;
            }
            _pending += deltaTime;
            if (_pending >= (IsOpen ? closeDelay : openDelay))
            {
                IsOpen = hovering;
                _pending = 0f;
            }
            return IsOpen;
        }

        /// <summary>바로 닫는다 (사망, 엔진 화면 등).</summary>
        public void Close() => this = default;
    }

    /// <summary>가방 홀로그램의 호버 판정과 자리. 실행: 각자 로컬. 순수 C#.</summary>
    public static class HologramRules
    {
        /// <summary>커서가 캐릭터 위인가: 화면의 발~머리 선에서 (키 × 비율) 안. 카메라 거리와 무관하다.</summary>
        public static bool IsOver(float2 pointer, float2 foot, float2 head, float radiusPerHeight)
        {
            float2 body = head - foot;
            float lengthSq = math.lengthsq(body);
            if (lengthSq < 1e-4f) return false;
            float t = math.saturate(math.dot(pointer - foot, body) / lengthSq);
            return math.distancesq(pointer, foot + body * t) <= lengthSq * radiusPerHeight * radiusPerHeight;
        }

        /// <summary>패널을 둘 쪽: 왼쪽(-1)이 기본, 왼쪽 화면 밖으로 나가면 오른쪽(+1).</summary>
        public static int Side(float sourceX, float gap, float panelWidth, float canvasHalfWidth, float margin) =>
            sourceX - gap - panelWidth < -canvasHalfWidth + margin ? 1 : -1;

        /// <summary>패널 가운데 (캔버스 가운데가 원점). 위아래로는 화면 안에 들어오게 민다.</summary>
        public static float2 Center(float2 source, int side, float gap, float2 panelSize, float canvasHalfHeight, float margin)
        {
            float limit = math.max(0f, canvasHalfHeight - margin - panelSize.y * 0.5f);
            return new float2(source.x + side * (gap + panelSize.x * 0.5f), math.clamp(source.y, -limit, limit));
        }
    }
}
