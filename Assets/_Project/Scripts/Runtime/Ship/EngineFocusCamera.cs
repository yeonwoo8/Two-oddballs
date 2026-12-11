using Game.Player;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 엔진 줌 카메라 (Ship 씬의 시네머신 카메라 오브젝트). 평소엔 꺼 두고, 내 캐릭터가 엔진을 보면 켠다 →
    /// 브레인이 쿼터뷰에서 이 카메라로 블렌드한다 (나중에 켜진 카메라가 이긴다). 상대 화면은 그대로.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class EngineFocusCamera : MonoBehaviour
    {
        [Tooltip("켜고 끌 시네머신 카메라 오브젝트")]
        [SerializeField] private GameObject _virtualCamera;

        private void Awake()
        {
            _virtualCamera.SetActive(PlayerEngineFeeder.LocalFocused);
            PlayerEngineFeeder.LocalFocusChanged += HandleFocusChanged;
        }

        private void OnDestroy() => PlayerEngineFeeder.LocalFocusChanged -= HandleFocusChanged;

        private void HandleFocusChanged(bool focused) => _virtualCamera.SetActive(focused);
    }
}
