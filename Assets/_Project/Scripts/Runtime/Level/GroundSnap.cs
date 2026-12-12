using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 높이를 늘 땅에 맞춘다 (몬스터). 네트워크로는 X·Z만 보내고 높이는 각자 땅 공식으로 구한다.
    /// NetworkTransform이 위치를 넣은 뒤여야 하므로 LateUpdate, 체력 바 같은 HUD보다 먼저 돈다.
    /// 실행: 모두, 로컬.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GroundSnap : MonoBehaviour
    {
        private void OnEnable() => Snap();
        private void LateUpdate() => Snap();

        private void Snap()
        {
            Vector3 p = transform.position;
            transform.position = PlanetGround.PointAbove(new float2(p.x, p.z), 0f);
        }
    }
}
