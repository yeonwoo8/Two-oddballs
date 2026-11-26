using Game.Player;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>데이터 검증: 스킨 에셋을 추가할 때 빠뜨리기 쉬운 것 (Controller, Avatar, 외형에 로직이 섞임).</summary>
    public class SkinCatalogTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Skins/SkinCatalog.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";

        private SkinCatalog _catalog;

        [OneTimeSetUp]
        public void Load()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(CatalogPath);
            Assert.IsNotNull(_catalog, $"{CatalogPath} 없음");
        }

        [Test]
        public void HasAtLeastTwoSkins_ForTwoPlayers()
        {
            Assert.GreaterOrEqual(_catalog.Count, 2, "2인이 서로 다른 스킨을 받으려면 2개 이상");
        }

        [Test]
        public void EverySkin_HasAnimatedVisual()
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                SkinData skin = _catalog.Get(i);
                Assert.IsNotNull(skin, $"스킨 {i} 비어 있음");
                Assert.IsNotNull(skin.VisualPrefab, $"{skin.name} 외형 프리팹 없음");

                var animator = skin.VisualPrefab.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(animator, $"{skin.name} Animator 없음");
                Assert.IsNotNull(animator.runtimeAnimatorController, $"{skin.name} Animator Controller 없음");
                Assert.IsTrue(animator.avatar != null && animator.avatar.isValid, $"{skin.name} Avatar 없음");
                Assert.IsFalse(animator.applyRootMotion, $"{skin.name} Root Motion이 켜져 있으면 이동과 싸운다");
            }
        }

        [Test]
        public void EverySkinVisual_HasNoLogic()
        {
            // 외형은 로컬에서 생성된다: 네트워크 오브젝트나 콜라이더가 있으면 판정·동기화가 꼬인다
            for (int i = 0; i < _catalog.Count; i++)
            {
                GameObject visual = _catalog.Get(i).VisualPrefab;
                Assert.IsEmpty(visual.GetComponentsInChildren<NetworkObject>(true), $"{visual.name}에 NetworkObject");
                Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true), $"{visual.name}에 Collider");
            }
        }

        [Test]
        public void PlayerPrefab_UsesThisCatalog()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var skin = player.GetComponent<PlayerSkin>();
            Assert.IsNotNull(skin, "Player 프리팹에 PlayerSkin 없음");

            var so = new SerializedObject(skin);
            Assert.AreSame(_catalog, so.FindProperty("_catalog").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("_visualRoot").objectReferenceValue, "VisualRoot 연결 안 됨");
        }
    }
}
