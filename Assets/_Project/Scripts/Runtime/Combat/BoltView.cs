using UnityEngine;

namespace Game.Combat
{
    /// <summary>에너지탄 하나의 겉모습 (풀에서 재사용). 위치는 <see cref="BoltSystem"/>이 넣는다.</summary>
    public sealed class BoltView : MonoBehaviour
    {
        [SerializeField] private TrailRenderer _trail;

        /// <summary>재사용 시작: 위치를 옮기고 이전 궤적 꼬리를 지운다.</summary>
        public void Place(Vector3 position)
        {
            transform.position = position;
            if (_trail != null) _trail.Clear();
        }

        /// <summary>매 프레임 위치.</summary>
        public void MoveTo(Vector3 position) => transform.position = position;
    }
}
