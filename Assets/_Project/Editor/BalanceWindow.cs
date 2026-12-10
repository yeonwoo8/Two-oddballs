using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 밸런스 창 (Tools > Balance). 왼쪽: Data 폴더의 모든 설정 에셋을 폴더별로, 오른쪽: 고른 에셋의 인스펙터.
    /// 아래: 지금 수치로 계산한 처치 시간·과열·초당 피해 (<see cref="BalanceMath"/>). 에셋을 추가하면 자동으로 뜬다.
    /// 실행: 에디터 전용. 게임 빌드에 들어가지 않는다.
    /// </summary>
    public sealed class BalanceWindow : EditorWindow
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const float ListWidth = 220f;
        private const float StatsHeight = 230f;
        private const float LabelWidth = 190f;
        private const float Margin = 30f; // 세로 스크롤바 + 칸 사이 여백

        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private readonly List<string> _groups = new List<string>();

        private ScriptableObject _selected;
        private Editor _inspector;
        private Vector2 _listScroll;
        private Vector2 _inspectorScroll;
        private Vector2 _statsScroll;

        [MenuItem("Tools/Balance")]
        private static void Open() => GetWindow<BalanceWindow>("Balance").minSize = new Vector2(600f, 450f);

        private void OnEnable() => Reload();
        private void OnProjectChange() { Reload(); Repaint(); }
        private void OnInspectorUpdate() => Repaint(); // 다른 인스펙터에서 바꾼 값도 계산에 반영

        private void OnDisable()
        {
            if (_inspector != null) DestroyImmediate(_inspector);
        }

        private void Reload()
        {
            _assets.Clear();
            _groups.Clear();

            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { DataFolder });
            var paths = new List<string>(guids.Length);
            foreach (string guid in guids) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);

            foreach (string path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset == null) continue;

                string folder = Path.GetDirectoryName(path).Replace('\\', '/');
                _assets.Add(asset);
                _groups.Add(folder.Length > DataFolder.Length ? folder.Substring(DataFolder.Length + 1) : "기타");
            }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList();
                DrawInspector();
            }
            DrawStats();
        }

        private void DrawList()
        {
            // 가로 스크롤바 없이 세로로만
            using (var scroll = new EditorGUILayout.ScrollViewScope(
                _listScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none, GUILayout.Width(ListWidth)))
            {
                _listScroll = scroll.scrollPosition;
                string group = null;
                for (int i = 0; i < _assets.Count; i++)
                {
                    if (_assets[i] == null) continue;
                    if (_groups[i] != group)
                    {
                        group = _groups[i];
                        EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
                    }

                    bool wasSelected = _selected == _assets[i];
                    if (GUILayout.Toggle(wasSelected, _assets[i].name, EditorStyles.miniButton) && !wasSelected)
                    {
                        _selected = _assets[i];
                        GUI.FocusControl(null); // 이전 에셋의 입력칸 값이 남지 않게
                    }
                }
            }
        }

        private void DrawInspector()
        {
            using (var scroll = new EditorGUILayout.ScrollViewScope(
                _inspectorScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none))
            {
                _inspectorScroll = scroll.scrollPosition;
                if (_selected == null)
                {
                    EditorGUILayout.HelpBox("왼쪽에서 설정을 고르세요.", MessageType.Info);
                    return;
                }

                using (new EditorGUILayout.HorizontalScope(GUILayout.Width(position.width - ListWidth - Margin)))
                {
                    GUILayout.Label(_selected.name, EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Project에서 보기", GUILayout.Width(120f))) EditorGUIUtility.PingObject(_selected);
                    if (GUILayout.Button("저장", GUILayout.Width(60f))) AssetDatabase.SaveAssets();
                }

                // Unity는 칸이 아니라 창 전체 폭으로 입력칸을 잡으므로, 목록 폭을 뺀 값으로 직접 정한다
                float labelWidth = EditorGUIUtility.labelWidth;
                bool wideMode = EditorGUIUtility.wideMode;
                EditorGUIUtility.labelWidth = LabelWidth;
                EditorGUIUtility.wideMode = true;
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width - ListWidth - Margin)))
                {
                    Editor.CreateCachedEditor(_selected, null, ref _inspector);
                    _inspector.OnInspectorGUI();
                }
                EditorGUIUtility.labelWidth = labelWidth;
                EditorGUIUtility.wideMode = wideMode;
            }
        }

        private void DrawStats()
        {
            using (var scroll = new EditorGUILayout.ScrollViewScope(_statsScroll, EditorStyles.helpBox, GUILayout.Height(StatsHeight)))
            {
                _statsScroll = scroll.scrollPosition;
                EditorGUILayout.LabelField("계산 (계속 쏘고 전부 명중, 탄 비행 시간 제외)", EditorStyles.boldLabel);

                foreach (ScriptableObject asset in _assets)
                    if (asset is WeaponData weapon) DrawWeapon(weapon);

                foreach (ScriptableObject asset in _assets)
                    if (asset is EnemyData enemy) DrawEnemyAttack(enemy);
            }
        }

        private void DrawWeapon(WeaponData weapon)
        {
            HeatParams heat = weapon.ToHeatParams();
            float interval = weapon.FireInterval;

            int overheatShots = BalanceMath.ShotsToOverheat(interval, heat, out double overheatSeconds);
            string overheat = overheatShots == 0 ? "과열 없음" : $"과열 {overheatShots}발 ({overheatSeconds:0.00}초)";
            double burst = weapon.Damage / interval;
            double sustained = BalanceMath.SustainedDps(weapon.Damage, interval, heat);

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(weapon.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"초당 피해 {burst:0.#}  /  1분 평균 {sustained:0.#}  /  {overheat}");

            foreach (ScriptableObject asset in _assets)
            {
                if (!(asset is EnemyData enemy)) continue;
                EditorGUILayout.LabelField(
                    $"  → {enemy.name}: 몸통 {Kill(enemy.MaxHealth, weapon.Damage, interval, heat)}" +
                    $"  /  헤드샷 {Kill(enemy.MaxHealth, weapon.HeadshotDamage, interval, heat)}");
            }
        }

        private static string Kill(int health, int damage, float interval, in HeatParams heat)
        {
            int shots = BalanceMath.HitsToKill(health, damage);
            return shots == 0 ? "못 죽임" : $"{shots}발 {BalanceMath.SecondsToFire(shots, interval, heat):0.00}초";
        }

        private void DrawEnemyAttack(EnemyData enemy)
        {
            EnemyAttackParams attack = enemy.ToAttackParams();

            foreach (ScriptableObject asset in _assets)
            {
                if (!(asset is PlayerHealthSettings player)) continue;
                int hits = BalanceMath.HitsToKill(player.MaxHealth, attack.Damage);
                string result = hits == 0
                    ? "못 죽임"
                    : $"{hits}대, 계속 붙어 있으면 {BalanceMath.SecondsToStrike(hits, attack):0.0}초";
                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField($"{enemy.name} → 플레이어(체력 {player.MaxHealth}): {result}");
            }
        }
    }
}
