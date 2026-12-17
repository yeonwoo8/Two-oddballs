using Game.Level;
using Game.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 안의 조명. 우주선 씬에는 해가 없어 행성(활성 씬)의 해·환경광을 같이 받는데, 행성 조명을 밝고 따뜻하게 바꾸면
    /// 우주선까지 쎄진다. 그래서 내 플레이어가 우주선 안에 있는 동안만 우주선 조명(<see cref="LightingProfile"/>)으로 덮고,
    /// 나가면 행성 값으로 되돌린다. 화면만 바꾸므로 동기화하지 않는다.
    /// 실행: 모두, 로컬 (내 플레이어 기준).
    /// </summary>
    public sealed class ShipLighting : MonoBehaviour
    {
        [SerializeField] private LightingProfile _inside;

        private PlayerLocation _location;
        private bool _overriding;

        // 덮기 전 행성 값 (나갈 때 되돌린다)
        private Light _sun;
        private Color _sunColor;
        private float _sunIntensity;
        private Quaternion _sunRotation;
        private UnityEngine.Rendering.AmbientMode _ambientMode;
        private Color _ambientSky, _ambientEquator, _ambientGround;

        private void OnEnable()
        {
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
                if (avatar.IsOwner) Bind(avatar);
        }

        private void OnDisable()
        {
            PlayerAvatar.LocalPlayerSpawned -= Bind;
            PlayerAvatar.LocalPlayerDespawned -= Unbind;
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            if (_location != null) _location.PlaceChanged -= HandlePlaceChanged;
            _location = null;
            Restore();
        }

        private void Bind(PlayerAvatar avatar)
        {
            if (_location != null) _location.PlaceChanged -= HandlePlaceChanged;
            _location = avatar.Location;
            _location.PlaceChanged += HandlePlaceChanged;
            Refresh();
        }

        private void Unbind(PlayerAvatar avatar)
        {
            if (_location == null || _location != avatar.Location) return;
            _location.PlaceChanged -= HandlePlaceChanged;
            _location = null;
            Restore();
        }

        private void HandlePlaceChanged(PlayerPlace from, PlayerPlace to) => Refresh();

        // 다음 행성으로 바뀌면 그 행성의 해가 새로 생긴다: 옛 값은 버리고 새 해를 다시 덮는다
        private void HandleActiveSceneChanged(Scene from, Scene to)
        {
            _overriding = false;
            _sun = null;
            Refresh();
        }

        private void Refresh()
        {
            bool inside = _location != null && _location.Place == PlayerPlace.InShip;
            if (inside) Override();
            else Restore();
        }

        private void Override()
        {
            if (_overriding || _inside == null) return;
            _sun = FindSun();
            if (_sun != null)
            {
                _sunColor = _sun.color;
                _sunIntensity = _sun.intensity;
                _sunRotation = _sun.transform.rotation;
            }
            _ambientMode = RenderSettings.ambientMode;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientEquator = RenderSettings.ambientEquatorColor;
            _ambientGround = RenderSettings.ambientGroundColor;
            _inside.Apply(_sun);
            _overriding = true;
        }

        private void Restore()
        {
            if (!_overriding) return;
            if (_sun != null)
            {
                _sun.color = _sunColor;
                _sun.intensity = _sunIntensity;
                _sun.transform.rotation = _sunRotation;
            }
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientEquatorColor = _ambientEquator;
            RenderSettings.ambientGroundColor = _ambientGround;
            _overriding = false;
        }

        // 활성 씬(행성)의 해. 장소가 바뀔 때만 찾는다 (드문 일)
        private static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional && light.gameObject.scene == SceneManager.GetActiveScene()) return light;
            return null;
        }
    }
}
