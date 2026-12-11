using Game.Combat;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 행성 하나의 데이터. 씬과 엔진에 넣는 보석 종류. 등장 괴물·행성 효과는 필요해질 때 추가한다 (기획서 9장).
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Level/Planet Data", fileName = "PlanetData")]
    public sealed class PlanetData : ScriptableObject
    {
        [SerializeField] private string _displayName = "Y1";
        [Tooltip("빌드 목록에 들어 있는 씬 이름. 서버가 이 이름으로 additive 로드한다.")]
        [SerializeField] private string _sceneName = "Y1";
        [Tooltip("이 행성 엔진 칸에 넣는 보석 (Y1 = 코랄 조각)")]
        [SerializeField] private ItemData _gemItem;

        public string DisplayName => _displayName;
        public string SceneName => _sceneName;
        public ItemData GemItem => _gemItem;
    }
}
