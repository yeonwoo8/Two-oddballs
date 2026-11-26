using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>Player 네트워크 프리팹의 연결 검증 (빠진 참조는 플레이해 봐야 NullReference로 드러난다).</summary>
    public class PlayerPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";

        private GameObject _prefab;

        [OneTimeSetUp]
        public void Load() => _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        [Test]
        public void HasLocationAndInteractor()
        {
            Assert.IsNotNull(_prefab.GetComponent<PlayerLocation>());
            Assert.IsNotNull(_prefab.GetComponent<PlayerInteractor>());
        }

        [Test]
        public void Interactor_ReferencesAreSet()
        {
            var so = new SerializedObject(_prefab.GetComponent<PlayerInteractor>());
            Assert.IsNotNull(so.FindProperty("_settings").objectReferenceValue, "_settings");
            Assert.IsNotNull(so.FindProperty("_primaryAction").objectReferenceValue, "_primaryAction");
            Assert.IsNotNull(so.FindProperty("_pointAction").objectReferenceValue, "_pointAction");
        }

        [Test]
        public void PlaceStartsInShip()
        {
            // 첫 스폰은 우주선 안: 기본값이 InShip이어야 문으로 나갈 수 있다
            Assert.AreEqual(PlayerPlace.InShip, default(PlayerPlace));
        }
    }
}
