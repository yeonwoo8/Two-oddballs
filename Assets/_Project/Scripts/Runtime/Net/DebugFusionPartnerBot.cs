using Game.Combat;
using Game.Player;
using Game.Ship;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using Unity.Multiplayer.PlayMode;
#endif

namespace Game.Net
{
    /// <summary>
    /// 에디터 전용 테스트 봇: MPPM 가상 플레이어(클라이언트)가 융합 동료 역할을 혼자 한다.
    ///   1) 착륙: 문 앞으로 순간이동해 문 상호작용을 요청 (사람이 클릭하는 것과 같은 서버 검증 경로)
    ///   2) 조준: 호스트가 우클릭 조준 중이면, 그 조준선 위 한 점을 겨눠 두 선이 교차하게 만든다
    ///   3) 사격: 호스트가 조준 중이 아니면 가장 가까운 몬스터를 쏜다 → 호스트도 같은 몬스터를 쏘면 두 색 반응 → 공명 게이지
    /// 봇이 보내는 조준은 사람 입력과 같은 RPC·서버 판정을 지난다. 그래서 2인 경로를 혼자 확인할 수 있다.
    /// 켜져 있으면 사람 입력 대신 봇이 조준·사격하고 우주선에서 문 앞으로 순간이동하므로 <b>기본은 꺼짐</b>,
    /// 가상 플레이어 창을 누르고 <see cref="_toggleKey"/>로 켜고 끈다 (끄면 바로 사람 조작으로 돌아온다).
    /// 실행: 가상 플레이어(클라이언트)에서만. 메인 에디터·호스트·빌드에서는 아무것도 하지 않는다.
    /// </summary>
    public sealed class DebugFusionPartnerBot : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;
        [Tooltip("가상 플레이어에서 시작하자마자 봇을 켠다. 꺼 두면 사람이 Player 2를 조작할 수 있다")]
        [SerializeField] private bool _startOn;
        [Tooltip("가상 플레이어 창에서 봇을 켜고 끄는 키")]
        [SerializeField] private Key _toggleKey = Key.F8;
        [Tooltip("호스트가 조준 중이 아닐 때 가장 가까운 몬스터를 쏜다 (두 색 반응 확인)")]
        [SerializeField] private bool _shootEnemies = true;
        [Tooltip("이 거리 안의 몬스터만 쏜다 (m)")]
        [SerializeField, Min(1f)] private float _shootRange = 20f;
        [Tooltip("교차를 만들 때 원하는 최소 각도 여유 (도, 판정 최소 각도에 더함)")]
        [SerializeField, Min(0f)] private float _angleMargin = 10f;
        [Tooltip("착륙 요청을 다시 보내는 간격 (초)")]
        [SerializeField, Min(0.2f)] private float _landRetrySeconds = 2f;

        private static readonly float[] AimDistances = { 8f, 11f, 14f, 17f, 20f, 6f, 23f };

        private bool _botOn;
        private float _nextLandTime;
        private FusionSettings _settings;

        // 내 플레이어의 컴포넌트는 플레이어가 바뀔 때만 다시 찾는다 (매 프레임 GetComponent 금지)
        private NetworkObject _me;
        private PlayerFusionAim _myAim;
        private PlayerAvatar _avatar;
        private PlayerInteractor _interactor;
        private PlayerShooter _shooter;

        private void Start()
        {
#if UNITY_EDITOR
            enabled = !CurrentPlayer.IsMainEditor;
#else
            enabled = false;
#endif
            if (enabled) SetBot(_startOn);
        }

        private void SetBot(bool on)
        {
            _botOn = on;
            Debug.Log($"[FusionBot] 융합 동료 봇 {(on ? "켜짐" : "꺼짐 (사람 조작)")} — {_toggleKey}로 전환");
            if (on) return;
            if (_myAim != null) _myAim.DebugReleaseBot();
            if (_shooter != null) _shooter.DebugReleaseBot();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[_toggleKey].wasPressedThisFrame) SetBot(!_botOn);
            if (!_botOn) return;

            if (_networkManager == null || !_networkManager.IsClient || _networkManager.IsServer) return;
            NetworkObject me = _networkManager.LocalClient?.PlayerObject;
            if (me == null) return;
            if (me != _me) CacheParts(me);
            if (_myAim == null || _avatar == null) return;

            if (_avatar.Location.Place == PlayerPlace.InShip)
            {
                TryLand(me, _avatar);
                return;
            }

            bool aimingWithPartner = AimAtPartnerLine(me, _myAim);
            ShootNearestEnemy(me, !aimingWithPartner && _shootEnemies);
        }

        private void CacheParts(NetworkObject me)
        {
            _me = me;
            _myAim = me.GetComponent<PlayerFusionAim>();
            _avatar = me.GetComponent<PlayerAvatar>();
            _interactor = me.GetComponent<PlayerInteractor>();
            _shooter = me.GetComponent<PlayerShooter>();
            _settings = _myAim != null ? _myAim.Settings : null;
        }

        // 사람처럼 문을 누른다: 문 앞으로 가서 같은 상호작용 RPC (서버가 거리·상태를 다시 확인)
        private void TryLand(NetworkObject me, PlayerAvatar avatar)
        {
            if (Time.time < _nextLandTime) return;
            _nextLandTime = Time.time + _landRetrySeconds;

            ShipDoor door = FindFirstObjectByType<ShipDoor>();
            if (door == null || _interactor == null) return;
            PlayerInteractor interactor = _interactor;
            Vector3 p = door.DoorPoint.position;
            avatar.Movement.Warp(new Vector3(p.x, me.transform.position.y, p.z), me.transform.rotation);
            interactor.RequestInteractRpc(door.NetworkObject);
            Debug.Log("[FusionBot] 착륙 요청");
        }

        // 호스트(사람)가 조준 중이면, 그 선 위 한 점을 겨눠 교차를 만든다. 아니면 조준을 푼다.
        private bool AimAtPartnerLine(NetworkObject me, PlayerFusionAim myAim)
        {
            PlayerFusionAim partner = null;
            foreach (PlayerFusionAim p in PlayerFusionAim.All)
                if (!p.IsOwner) partner = p;

            if (partner == null || !partner.TryGetAimLine(out AimLine theirs))
            {
                myAim.DebugSetBotAim(false, float2.zero);
                return false;
            }

            float2 here = new float2(me.transform.position.x, me.transform.position.z);
            float minAngle = (_settings != null ? _settings.MinCrossAngle : 20f) + _angleMargin;
            foreach (float d in AimDistances)
            {
                float2 point = theirs.Origin + theirs.Direction * math.min(d, theirs.Range);
                float2 toPoint = point - here;
                if (math.lengthsq(toPoint) < 1f) continue;
                float2 dir = math.normalize(toPoint);
                var mine = new AimLine(here, dir, theirs.Range); // 같은 무기
                if (FusionRules.TryCross(mine, theirs, minAngle, out _) != FusionRejectReason.None) continue;
                myAim.DebugSetBotAim(true, dir);
                return true;
            }
            myAim.DebugSetBotAim(false, float2.zero); // 각도가 안 나오는 배치 (거의 일직선)
            return false;
        }

        // 가장 가까운 몬스터 쪽으로 연사 (표적 목록은 이 컴퓨터가 아는 몬스터 위치)
        private void ShootNearestEnemy(NetworkObject me, bool allowed)
        {
            if (_shooter == null) return;
            PlayerShooter shooter = _shooter;
            float2 here = new float2(me.transform.position.x, me.transform.position.z);
            float bestSq = _shootRange * _shootRange;
            bool found = false;
            float2 best = float2.zero;
            if (allowed)
            {
                foreach (IBoltTarget t in BoltTargets.All)
                {
                    if (!t.IsBoltTargetActive) continue;
                    float d = math.distancesq(t.BoltTargetPosition, here);
                    if (d >= bestSq) continue;
                    bestSq = d;
                    best = t.BoltTargetPosition;
                    found = true;
                }
            }
            shooter.DebugSetBotFire(found, found ? best - here : float2.zero);
        }


    }
}
