using System.Linq;
using Game.Combat;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>합체 구체 네트워크 프리팹 연결 검증.</summary>
    public class FusionOrbPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Combat/FusionOrb.prefab";

        private GameObject _prefab;

        [OneTimeSetUp]
        public void Load() => _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        [Test]
        public void ServerAuthoritative_PositionOnly()
        {
            Assert.IsNotNull(_prefab.GetComponent<NetworkObject>());
            var nt = _prefab.GetComponent<NetworkTransform>();
            Assert.AreEqual(NetworkTransform.AuthorityModes.Server, nt.AuthorityMode, "유도 구간은 서버 권한");
            Assert.IsTrue(nt.SyncPositionX && nt.SyncPositionZ);
            Assert.IsFalse(nt.SyncPositionY || nt.SyncRotAngleY || nt.SyncScaleX, "평면 위치만 보낸다");
        }

        [Test]
        public void References_AreSet()
        {
            var so = new SerializedObject(_prefab.GetComponent<FusionOrb>());
            foreach (string field in new[] { "_settings", "_weapon", "_body", "_tracerA", "_tracerB", "_blastPrefab", "_shake" })
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void IsRegisteredAsNetworkPrefab()
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            Assert.IsTrue(list.PrefabList.Any(p => p.Prefab == _prefab));
        }
    }
}
