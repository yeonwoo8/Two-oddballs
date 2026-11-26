using Unity.Cinemachine;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 쿼터뷰 시네머신 카메라가 이 클라이언트의 플레이어만 따라가게 한다.
    /// 플레이어와 카메라는 서로 모르고, <see cref="PlayerAvatar"/>의 이벤트로만 연결된다.
    /// 실행: 각자 로컬.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class LocalPlayerCameraBinder : MonoBehaviour
    {
        private CinemachineCamera _camera;

        private void Awake() => _camera = GetComponent<CinemachineCamera>();

        private void OnEnable()
        {
            PlayerAvatar.LocalPlayerSpawned += HandleSpawned;
            PlayerAvatar.LocalPlayerDespawned += HandleDespawned;
        }

        private void OnDisable()
        {
            PlayerAvatar.LocalPlayerSpawned -= HandleSpawned;
            PlayerAvatar.LocalPlayerDespawned -= HandleDespawned;
        }

        private void HandleSpawned(PlayerAvatar avatar)
        {
            _camera.Follow = avatar.transform;
            // 먼 곳(메뉴 화면)에서 미끄러져 오지 않고 바로 붙게 댐핑 상태를 버린다
            _camera.PreviousStateIsValid = false;
        }

        private void HandleDespawned(PlayerAvatar avatar)
        {
            if (_camera.Follow == avatar.transform) _camera.Follow = null;
        }
    }
}
