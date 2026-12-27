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
        public void HasShopperAndUnlocks()
        {
            Assert.IsNotNull(_prefab.GetComponent<PlayerShopper>());
            Assert.IsNotNull(_prefab.GetComponent<PlayerUnlocks>());
            Assert.IsNotNull(_prefab.GetComponent<PlayerShopStock>());
            var so = new SerializedObject(_prefab.GetComponent<PlayerShopper>());
            foreach (string field in new[] { "_interactAction", "_cancelAction" })
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void HerbUser_AndHealFx_AreWired()
        {
            Assert.IsNotNull(new SerializedObject(_prefab.GetComponent<PlayerHerbUser>()).FindProperty("_useAction").objectReferenceValue);
            var fx = _prefab.GetComponentInChildren<HealFxView>(true);
            Assert.AreSame(_prefab.GetComponent<PlayerHealth>(), new SerializedObject(fx).FindProperty("_health").objectReferenceValue);
        }

        [Test]
        public void MagnetPet_IsWired()
        {
            Assert.IsNotNull(new SerializedObject(_prefab.GetComponent<PlayerMagnetPet>()).FindProperty("_settings").objectReferenceValue);
            var pet = (Animator)new SerializedObject(_prefab.GetComponent<MagnetPetView>()).FindProperty("_petPrefab").objectReferenceValue;
            Assert.IsNotNull(pet);
            CollectionAssert.IsSubsetOf(new[] { "Speed", "Collect" }, System.Array.ConvertAll(
                ((UnityEditor.Animations.AnimatorController)pet.runtimeAnimatorController).parameters, p => p.name));
            Assert.IsEmpty(pet.GetComponentsInChildren<Collider>(true), "펫이 탄이나 이동을 막으면 안 된다");
        }

        [Test]
        public void Rejoin_ComesAfterEverythingItRestores()
        {
            Component[] all = _prefab.GetComponents<Component>();
            int rejoin = System.Array.IndexOf(all, _prefab.GetComponent<PlayerRejoin>());
            foreach (System.Type type in new[] { typeof(PlayerHealth), typeof(PlayerInventory), typeof(PlayerUnlocks), typeof(PlayerShopStock) })
                Assert.Greater(rejoin, System.Array.IndexOf(all, _prefab.GetComponent(type)), type.Name);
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
        public void Shooter_ReferencesAreSet()
        {
            var shooter = _prefab.GetComponent<Game.Combat.PlayerShooter>();
            Assert.IsNotNull(shooter);
            var so = new SerializedObject(shooter);
            Assert.IsNotNull(so.FindProperty("_weapon").objectReferenceValue, "_weapon");
            Assert.IsNotNull(so.FindProperty("_fireAction").objectReferenceValue, "_fireAction");
            Assert.IsNotNull(so.FindProperty("_netSettings").objectReferenceValue, "_netSettings");
        }

        [Test]
        public void Aim_ReferencesAreSet()
        {
            // 사격과 몸 방향이 같은 조준을 쓴다
            var aim = _prefab.GetComponent<PlayerAim>();
            Assert.IsNotNull(aim);
            Assert.IsNotNull(new SerializedObject(aim).FindProperty("_pointAction").objectReferenceValue, "_pointAction");
        }

        [Test]
        public void FusionAim_ReferencesAreSet()
        {
            var aim = _prefab.GetComponent<Game.Combat.PlayerFusionAim>();
            Assert.IsNotNull(aim);
            var so = new SerializedObject(aim);
            foreach (string field in new[] { "_settings", "_weapon", "_aimAction", "_line", "_ring" })
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void PlaceStartsInShip()
        {
            // 첫 스폰은 우주선 안: 기본값이 InShip이어야 문으로 나갈 수 있다
            Assert.AreEqual(PlayerPlace.InShip, default(PlayerPlace));
        }
    }
}
