using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 두 사람 공용 공명 게이지. 반응 폭발로만 차고(<see cref="ReactionEvents"/>), 가득 차면 합체 구체에 전부 쓴다.
    /// 세션 동안 상주하는 Ship 씬에 하나 둔다 (행성을 오가도 유지). 팀 공용 상태라 세션당 하나가 맞아 정적 접근(<see cref="Current"/>)을 둔다.
    /// 실행: 값은 서버가 정하고 모두 읽는다 (HUD).
    /// </summary>
    public sealed class ResonanceMeter : NetworkBehaviour
    {
        [SerializeField] private ReactionSettings _settings;

        private readonly NetworkVariable<int> _value = new NetworkVariable<int>();
        private ResonanceGauge _gauge;

        /// <summary>지금 세션의 게이지 (없으면 null).</summary>
        public static ResonanceMeter Current { get; private set; }

        /// <summary>게이지가 생기거나 사라짐. 실행: 모두, 로컬 (HUD가 붙었다 떨어진다).</summary>
        public static event Action<ResonanceMeter> CurrentChanged;

        /// <summary>값이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> ValueChanged;

        public int Value => _value.Value;
        public int Max => _settings.GaugeMax;
        public bool IsFull => _value.Value >= _settings.GaugeMax;

        public override void OnNetworkSpawn()
        {
            Current = this;
            _value.OnValueChanged += HandleValueChanged;
            if (IsServer)
            {
                _gauge = new ResonanceGauge(_settings.GaugeMax);
                _gauge.Set(_value.Value);
                ReactionEvents.ServerReacted += HandleReacted;
            }
            CurrentChanged?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            _value.OnValueChanged -= HandleValueChanged;
            if (IsServer) ReactionEvents.ServerReacted -= HandleReacted;
            if (Current == this)
            {
                Current = null;
                CurrentChanged?.Invoke(null);
            }
        }

        /// <summary>서버: 가득 차 있으면 전부 쓰고 true (합체 구체).</summary>
        public bool ServerTrySpendAll()
        {
            if (!IsServer || !_gauge.TrySpendAll()) return false;
            _value.Value = _gauge.Current;
            return true;
        }

        private void HandleReacted(Vector3 point, ulong sourceClientId)
        {
            if (_gauge.Add(_settings.GaugePerReaction) > 0) _value.Value = _gauge.Current;
        }

        private void HandleValueChanged(int previous, int current) => ValueChanged?.Invoke(previous, current);
    }

    /// <summary>반응 폭발 알림 통로: 몬스터(반응이 일어난 곳)와 게이지가 서로 모르게. 실행: 서버, 로컬.</summary>
    public static class ReactionEvents
    {
        public static event Action<Vector3, ulong> ServerReacted;

        public static void RaiseServerReacted(Vector3 point, ulong sourceClientId) => ServerReacted?.Invoke(point, sourceClientId);
    }
}
