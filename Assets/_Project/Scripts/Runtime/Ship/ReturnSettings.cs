using UnityEngine;

namespace Game.Ship
{
    /// <summary>우주선 귀환 수치 (행성 위 우주선 앞에서 E).</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Ship/Return Settings", fileName = "ReturnSettings")]
    public sealed class ReturnSettings : ScriptableObject
    {
        [Tooltip("귀환 지점에서 E가 먹는 거리 (m, XZ)")]
        [SerializeField, Min(0.1f)] private float _range = 2.2f;
        [Tooltip("서버 검증 여유 (m). 서버가 보는 플레이어 위치는 보간 때문에 조금 늦다")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        public float Range => _range;
        public float ServerRange => _range + _serverTolerance;
    }
}
