using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// 사격: 행성에 있을 때 왼쪽 버튼을 누르고 있으면 조준(<see cref="PlayerAim"/>) 방향으로 연사한다 (우주선 안에서는 상호작용).
    /// 몸도 같은 조준 방향을 보므로(<see cref="FacingRule"/>) 탄은 항상 캐릭터 앞에서 나간다.
    /// 1단계: 내 화면에만 탄을 띄운다. 2단계에서 발사 이벤트를 서버로 보낸다.
    /// 발사 위치는 외형의 총구 뼈가 아니라 게임 데이터(<see cref="WeaponData"/>)로 정한다 (결정성).
    /// 실행: 소유자.
    /// </summary>
    [RequireComponent(typeof(PlayerLocation), typeof(PlayerAim))]
    public sealed class PlayerShooter : NetworkBehaviour
    {
        [SerializeField] private WeaponData _weapon;
        [Tooltip("주 행동 버튼 (Player/Attack, 왼쪽 클릭)")]
        [SerializeField] private InputActionReference _fireAction;

        private PlayerLocation _location;
        private PlayerAim _aim;
        private BoltParams _params;
        private float _nextFireTime;
        private bool _waitForRelease;
        private PlayerPlace _lastPlace;

        private void Awake()
        {
            _location = GetComponent<PlayerLocation>();
            _aim = GetComponent<PlayerAim>();
            enabled = false; // 소유자만
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _params = _weapon.ToParams();
            _fireAction.action.Enable();
            _lastPlace = _location.Place;
            enabled = true;
        }

        public override void OnNetworkDespawn() => enabled = false;

        private void Update()
        {
            // 문을 누른 클릭이 착륙 직후 사격으로 이어지지 않게, 장소가 바뀌면 버튼을 한 번 뗄 때까지 쏘지 않는다
            PlayerPlace place = _location.Place;
            if (place != _lastPlace)
            {
                _lastPlace = place;
                _waitForRelease = true;
            }

            if (!_fireAction.action.IsPressed())
            {
                _waitForRelease = false;
                return;
            }
            if (_waitForRelease) return;
            if (place != PlayerPlace.OnPlanet) return; // 우주선 안: 같은 버튼이 상호작용
            if (Time.time < _nextFireTime) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!_aim.TryGetDirection(out float2 direction)) return;

            _nextFireTime = Time.time + _weapon.FireInterval;
            Vector3 p = transform.position;
            float2 origin = new float2(p.x, p.z) + direction * _weapon.MuzzleDistance;
            LocalFireRequests.Raise(new BoltSpawn(origin, direction, p.y + _weapon.MuzzleHeight, _params));
        }
    }
}
