using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 공격 연출: 예고 동안 몸을 뒤로 젖히고(발을 축으로), 치는 순간 앞으로 튕겼다가 돌아온다.
    /// 예고 끝 시각은 서버 시각으로 받아, 늦게 받은 클라도 같은 순간에 치는 모습이 된다.
    /// 아트가 들어오면 이 대신 애니메이터 트리거로 바꾸면 된다 (이벤트는 <see cref="EnemyAttack"/>).
    /// 실행: 모두, 로컬. 움직이는 동안만 Update.
    /// </summary>
    [RequireComponent(typeof(EnemyAttack))]
    public sealed class EnemyAttackView : MonoBehaviour
    {
        [Tooltip("기울일 외형 (발 위치를 축으로 돈다)")]
        [SerializeField] private Transform _visual;
        [Tooltip("예고 때 뒤로 젖히는 각도 (도)")]
        [SerializeField] private float _leanBackAngle = 25f;
        [Tooltip("칠 때 앞으로 숙이는 각도 (도)")]
        [SerializeField] private float _lungeAngle = 20f;
        [Tooltip("친 뒤 원래 자세로 돌아오는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _returnDuration = 0.2f;

        private EnemyAttack _attack;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private double _windupStart;
        private double _strikeAt;
        private bool _windingUp;
        private float _returnTimeLeft;

        private void Awake()
        {
            _attack = GetComponent<EnemyAttack>();
            _restPosition = _visual.localPosition;
            _restRotation = _visual.localRotation;
            _attack.WindupStarted += HandleWindup;
            _attack.Struck += HandleStruck;
            enabled = false;
        }

        private void OnDestroy()
        {
            _attack.WindupStarted -= HandleWindup;
            _attack.Struck -= HandleStruck;
        }

        private void HandleWindup(double strikeServerTime)
        {
            _windupStart = ServerNow();
            _strikeAt = strikeServerTime;
            _windingUp = true;
            enabled = true;
        }

        private void HandleStruck()
        {
            _windingUp = false;
            _returnTimeLeft = _returnDuration;
            enabled = true;
        }

        private void Update()
        {
            if (_windingUp)
            {
                double span = _strikeAt - _windupStart;
                float t = span > 1e-4 ? Mathf.Clamp01((float)((ServerNow() - _windupStart) / span)) : 1f;
                Lean(-_leanBackAngle * EaseOut(t));
                return;
            }

            _returnTimeLeft -= Time.deltaTime;
            float r = Mathf.Clamp01(_returnTimeLeft / _returnDuration); // 1 → 0
            Lean(_lungeAngle * r);
            if (_returnTimeLeft > 0f) return;
            Lean(0f);
            enabled = false;
        }

        // 발(로컬 원점)을 축으로 X축 회전: 음수 = 뒤로 젖힘, 양수 = 앞으로 숙임
        private void Lean(float degrees)
        {
            Quaternion lean = Quaternion.AngleAxis(degrees, Vector3.right);
            _visual.localPosition = lean * _restPosition;
            _visual.localRotation = lean * _restRotation;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private static double ServerNow()
        {
            NetworkManager nm = NetworkManager.Singleton;
            return nm != null ? nm.ServerTime.Time : Time.timeAsDouble;
        }
    }
}
