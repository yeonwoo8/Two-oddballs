using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 누르고 있어야 열리는 표시: 잠깐 누르면 열리지 않고, 떼면 바로 닫힌다.
    /// 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public struct HoldGate
    {
        private float _held;

        /// <summary>한 프레임 진행. 반환: 지금 열려 있나.</summary>
        public bool Step(bool holding, float deltaTime, float openDelay)
        {
            _held = holding ? _held + deltaTime : 0f;
            return holding && _held >= openDelay;
        }
    }

    /// <summary>가방 홀로그램의 자리. 실행: 각자 로컬. 순수 C#.</summary>
    public static class HologramRules
    {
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
