using UnityEngine;

namespace Game.Combat
{
    /// <summary>자석펫 수치 (정책 PET의 "수치" 표와 같아야 한다).</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Magnet Pet Settings", fileName = "MagnetPetSettings")]
    public sealed class MagnetPetSettings : ScriptableObject
    {
        [Tooltip("주인에게서 이 거리(m, XZ) 안의 뭉치를 줍는다")]
        [SerializeField, Min(0.1f)] private float _radius = 3.5f;
        [Tooltip("한 뭉치를 줍고 다음 뭉치까지 (초)")]
        [SerializeField, Min(0.05f)] private float _interval = 0.25f;
        [Tooltip("막 떨어진 뭉치는 이만큼(초) 기다린다. 떨어지는 모습이 보이게")]
        [SerializeField, Min(0f)] private float _settleSeconds = 0.5f;

        public float Radius => _radius;
        public float Interval => _interval;
        public float SettleSeconds => _settleSeconds;
    }
}
