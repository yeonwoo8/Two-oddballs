using System.Collections.Generic;
using Game.Combat;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 몬스터 머리 위 체력 바 + 표식 증표. 화면 캔버스 하나에 바를 풀링해 몬스터 위치를 화면 좌표로 옮겨 그린다
    /// (몬스터마다 월드 캔버스를 두지 않아 가볍고, 거리와 상관없이 같은 크기로 선명).
    /// 증표 = 맞은 쏜 사람 색의 아이콘: "지금 다른 색으로 맞히면 반응 폭발"을 동료도 본다.
    /// 실행: 각자 로컬. 체력·표식 값은 <see cref="Enemy"/>가 동기화.
    /// </summary>
    public sealed class EnemyHealthBarsView : MonoBehaviour
    {
        [Tooltip("복제해서 쓰는 바 하나 (비활성 상태로 둔다)")]
        [SerializeField] private EnemyHealthBarWidget _template;
        [SerializeField] private SkinCatalog _skins;
        [Tooltip("몬스터 발 위치에서 바를 띄우는 높이 (m)")]
        [SerializeField, Min(0f)] private float _heightOffset = 2.4f;
        [Tooltip("화면 밖으로 이만큼은 그려 둔다 (픽셀). 가장자리에서 갑자기 사라지지 않게")]
        [SerializeField, Min(0f)] private float _screenMargin = 40f;

        private readonly List<EnemyHealthBarWidget> _bars = new List<EnemyHealthBarWidget>();
        private Camera _camera;

        private void Awake() => _template.gameObject.SetActive(false);

        private void LateUpdate()
        {
            IReadOnlyList<Enemy> enemies = Enemy.Active;
            if (_camera == null) _camera = Camera.main;

            int used = 0;
            if (_camera != null && enemies.Count > 0)
            {
                NetworkManager nm = enemies[0].NetworkManager;
                double serverTime = nm != null ? nm.ServerTime.Time : 0.0;
                float2 screenSize = new float2(Screen.width, Screen.height);

                foreach (Enemy enemy in enemies)
                {
                    Vector3 screen = _camera.WorldToScreenPoint(enemy.transform.position + Vector3.up * _heightOffset);
                    if (!HealthBarRules.ShouldShow(enemy.CurrentHealth, screen, screenSize, _screenMargin)) continue;

                    EnemyHealthBarWidget bar = Get(used++);
                    bar.transform.position = new Vector3(screen.x, screen.y, 0f);
                    bar.SetFill(HealthBarRules.Fill(enemy.CurrentHealth, enemy.MaxHealth));
                    bar.SetBadge(BadgeColor(enemy.VisibleMarkColor(serverTime)));
                }
            }

            // 남은 바는 숨긴다 (지우지 않고 다음에 다시 쓴다)
            for (int i = used; i < _bars.Count; i++)
                if (_bars[i].gameObject.activeSelf) _bars[i].gameObject.SetActive(false);
        }

        private EnemyHealthBarWidget Get(int index)
        {
            while (_bars.Count <= index)
                _bars.Add(Instantiate(_template, _template.transform.parent));
            EnemyHealthBarWidget bar = _bars[index];
            if (!bar.gameObject.activeSelf) bar.gameObject.SetActive(true);
            return bar;
        }

        private Color? BadgeColor(int markColor)
        {
            if (markColor == ReactionRules.NoColor) return null;
            SkinData skin = _skins.Get(markColor);
            return skin != null ? skin.EnergyColor : Color.white;
        }
    }
}
