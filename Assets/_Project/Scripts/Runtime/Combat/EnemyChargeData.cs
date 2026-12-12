using UnityEngine;

namespace Game.Combat
{
    /// <summary>돌진하는 몬스터의 돌진 수치. 돌진을 안 하는 몬스터는 필요 없다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Enemy Charge Data", fileName = "EnemyChargeData")]
    public sealed class EnemyChargeData : ScriptableObject
    {
        [Header("준비")]
        [Tooltip("방향을 굳히고 멈춰 있는 시간 (초). 이 사이 등에서 반응이 터지면 끊긴다")]
        [SerializeField, Min(0.1f)] private float _windupSeconds = 1.2f;
        [Tooltip("대상이 이 거리 사이일 때 준비를 시작한다 (m)")]
        [SerializeField, Min(0f)] private float _minRange = 4f;
        [SerializeField, Min(0f)] private float _maxRange = 12f;
        [Tooltip("갈 수 있는 길이가 이보다 짧으면 시작하지 않는다 (m)")]
        [SerializeField, Min(0f)] private float _minPath = 4f;

        [Header("돌진")]
        [SerializeField, Min(0.1f)] private float _speed = 12f;
        [SerializeField, Min(0.1f)] private float _maxDistance = 14f;
        [SerializeField, Min(0)] private int _damage = 30;
        [Tooltip("플레이어 몸 반지름 (m). 몬스터 반지름에 더해 부딪힘을 본다")]
        [SerializeField, Min(0f)] private float _playerRadius = 0.4f;
        [Tooltip("광맥 반지름 (m)")]
        [SerializeField, Min(0f)] private float _veinRadius = 0.8f;

        [Header("그 뒤")]
        [Tooltip("박거나 끊겼을 때 기절 (초)")]
        [SerializeField, Min(0f)] private float _stunSeconds = 2f;
        [Tooltip("돌진·기절이 끝난 뒤 다음 준비까지 (초)")]
        [SerializeField, Min(0f)] private float _cooldownSeconds = 6f;
        [Tooltip("나타난 뒤 첫 준비까지 (초)")]
        [SerializeField, Min(0f)] private float _firstDelay = 3f;

        public int Damage => _damage;
        public float PlayerRadius => _playerRadius;
        public float VeinRadius => _veinRadius;
        public float FirstDelay => _firstDelay;

        public ChargeParams ToParams() =>
            new ChargeParams(_windupSeconds, _speed, _maxDistance, _minRange, _maxRange, _minPath, _stunSeconds, _cooldownSeconds);
    }
}
