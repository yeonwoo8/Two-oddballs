using System.Linq;
using Game.Combat;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>몬스터 네트워크 프리팹 연결 검증.</summary>
    public class EnemyPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Combat/Enemy_Blob.prefab";
        private const string PrefabListPath = "Assets/DefaultNetworkPrefabs.asset";

        private GameObject _prefab;

        [OneTimeSetUp]
        public void Load() => _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        [Test]
        public void HasNetworkParts_ServerAuthoritative()
        {
            Assert.IsNotNull(_prefab.GetComponent<NetworkObject>());
            var nt = _prefab.GetComponent<NetworkTransform>();
            Assert.IsNotNull(nt);
            Assert.AreEqual(NetworkTransform.AuthorityModes.Server, nt.AuthorityMode, "몬스터 위치는 서버가 정한다");
            Assert.IsFalse(nt.SyncPositionY, "평면 이동: 높이는 보내지 않는다");
            Assert.IsNotNull(_prefab.GetComponent<Game.Level.GroundSnap>(), "높이를 안 보내므로 각자 땅에 맞춰야 둥근 행성에서 뜨거나 묻히지 않는다");
        }

        [Test]
        public void EnemyParts_ReferencesAreSet()
        {
            var enemy = _prefab.GetComponent<Enemy>();
            Assert.IsNotNull(enemy);
            Assert.IsNotNull(enemy.Data, "_data");
            Assert.IsNotNull(_prefab.GetComponent<EnemyMover>());

            var flash = new SerializedObject(_prefab.GetComponent<EnemyHitFlash>()).FindProperty("_renderers");
            Assert.Greater(flash.arraySize, 0, "_renderers");
            Assert.IsNotNull(flash.GetArrayElementAtIndex(0).objectReferenceValue);
        }

        [Test]
        public void ReactionParts_ReferencesAreSet()
        {
            var so = new SerializedObject(_prefab.GetComponent<Enemy>());
            Assert.IsNotNull(so.FindProperty("_reaction").objectReferenceValue, "_reaction");
            Assert.IsNotNull(so.FindProperty("_reactionBlastPrefab").objectReferenceValue, "_reactionBlastPrefab");
            Assert.IsNull(_prefab.transform.Find("MarkRing"), "표식은 머리 위 체력 바의 증표로 (발밑 고리 폐기)");
        }

        [Test]
        public void NoNavMeshAgent()
        {
            // 이동은 EnemyMover가 직접 한다 (경로만 NavMesh에 묻는다)
            Assert.IsNull(_prefab.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>());
        }

        [Test]
        public void IsRegisteredAsNetworkPrefab()
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
            Assert.IsTrue(list.PrefabList.Any(p => p.Prefab == _prefab), "네트워크 프리팹 목록에 없으면 스폰이 실패한다");
        }
    }
}
