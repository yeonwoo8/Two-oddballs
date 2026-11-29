using Game.Combat;
using Game.Player;
using Game.Ship;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
#if UNITY_EDITOR
using Unity.Multiplayer.PlayMode;
#endif

namespace Game.Net
{
    /// <summary>
    /// 에디터 전용 테스트 봇: MPPM 가상 플레이어(클라이언트)가 융합 동료 역할을 혼자 한다.
    ///   1) 착륙: 문 앞으로 순간이동해 문 상호작용을 요청 (사람이 클릭하는 것과 같은 서버 검증 경로)
    ///   2) 조준: 호스트가 우클릭 조준 중이면, 그 조준선 위 한 점을 겨눠 두 선이 교차하게 만든다
    ///   3) (옵션) 합체 구체가 생기면 몇 초 뒤 대신 발사 → "둘 중 누구든 발사" 확인
    /// 봇이 보내는 조준·발사는 사람 입력과 같은 RPC·서버 판정을 지난다. 그래서 2인 경로를 혼자 확인할 수 있다.
    /// 실행: 가상 플레이어(클라이언트)에서만. 메인 에디터·호스트·빌드에서는 아무것도 하지 않는다.
    /// </summary>
    public sealed class DebugFusionPartnerBot : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;
        [Tooltip("가상 플레이어에서 봇을 켠다")]
        [SerializeField] private bool _enabledOnVirtualPlayers = true;
        [Tooltip("합체 구체가 생기면 봇이 대신 발사한다 (끄면 사람이 쏘거나 사라지는 것을 확인)")]
        [SerializeField] private bool _autoLaunch;
        [Tooltip("구체가 발사 가능해진 뒤 봇이 쏘기까지 (초)")]
        [SerializeField, Min(0f)] private float _autoLaunchDelay = 1.5f;
        [Tooltip("교차를 만들 때 원하는 최소 각도 여유 (도, 판정 최소 각도에 더함)")]
        [SerializeField, Min(0f)] private float _angleMargin = 10f;
        [Tooltip("착륙 요청을 다시 보내는 간격 (초)")]
        [SerializeField, Min(0.2f)] private float _landRetrySeconds = 2f;

        private static readonly float[] AimDistances = { 8f, 11f, 14f, 17f, 20f, 6f, 23f };

        private bool _active;
        private float _nextLandTime;
        private double _readySince = double.NaN;
        private FusionSettings _settings;

        private void Start()
        {
#if UNITY_EDITOR
            _active = _enabledOnVirtualPlayers && !CurrentPlayer.IsMainEditor;
#endif
            if (_active) Debug.Log("[FusionBot] 가상 플레이어에서 융합 동료 봇 켜짐");
            enabled = _active;
        }

        private void Update()
        {
            if (_networkManager == null || !_networkManager.IsClient || _networkManager.IsServer) return;
            NetworkObject me = _networkManager.LocalClient?.PlayerObject;
            if (me == null) return;
            if (!me.TryGetComponent(out PlayerFusionAim myAim) || !me.TryGetComponent(out PlayerAvatar avatar)) return;
            if (_settings == null) _settings = GetSettings(myAim);

            if (avatar.Location.Place == PlayerPlace.InShip)
            {
                TryLand(me, avatar);
                return;
            }

            AimAtPartnerLine(me, myAim);
            TryAutoLaunch();
        }

        // 사람처럼 문을 누른다: 문 앞으로 가서 같은 상호작용 RPC (서버가 거리·상태를 다시 확인)
        private void TryLand(NetworkObject me, PlayerAvatar avatar)
        {
            if (Time.time < _nextLandTime) return;
            _nextLandTime = Time.time + _landRetrySeconds;

            ShipDoor door = FindFirstObjectByType<ShipDoor>();
            if (door == null || !me.TryGetComponent(out PlayerInteractor interactor)) return;
            Vector3 p = door.DoorPoint.position;
            avatar.Movement.Warp(new Vector3(p.x, me.transform.position.y, p.z), me.transform.rotation);
            interactor.RequestInteractRpc(door.NetworkObject);
            Debug.Log("[FusionBot] 착륙 요청");
        }

        // 호스트(사람)가 조준 중이면, 그 선 위 한 점을 겨눠 교차를 만든다. 아니면 조준을 푼다.
        private void AimAtPartnerLine(NetworkObject me, PlayerFusionAim myAim)
        {
            PlayerFusionAim partner = null;
            foreach (PlayerFusionAim p in PlayerFusionAim.All)
                if (!p.IsOwner) partner = p;

            if (partner == null || !partner.TryGetAimLine(out AimLine theirs))
            {
                myAim.DebugSetBotAim(false, float2.zero);
                return;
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
                return;
            }
            myAim.DebugSetBotAim(false, float2.zero); // 각도가 안 나오는 배치 (거의 일직선)
        }

        private void TryAutoLaunch()
        {
            if (!FusionOrb.TryGetReady(out FusionOrb orb))
            {
                _readySince = double.NaN;
                return;
            }
            double now = _networkManager.ServerTime.Time;
            if (double.IsNaN(_readySince)) _readySince = now;
            if (!_autoLaunch || now - _readySince < _autoLaunchDelay) return;
            orb.RequestLaunch();
            _readySince = double.NaN;
            Debug.Log("[FusionBot] 구체 발사");
        }

        // 봇 플레이어의 융합 설정 (판정 최소 각도). 프리팹 연결을 그대로 읽는다
        private static FusionSettings GetSettings(PlayerFusionAim aim) => aim.Settings;
    }
}
