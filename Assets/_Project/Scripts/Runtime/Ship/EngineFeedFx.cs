using System.Collections.Generic;
using Game.Combat;
using Game.Player;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Ship
{
    /// <summary>
    /// 보석이 넣은 사람 가슴에서 투입구로 포물선을 그리며 날아 들어가는 연출. 개수는 서버가 이미 정했다 (<see cref="ShipEngine.Fed"/>).
    /// 모양은 지금 행성 보석의 바닥 뭉치 모양. 풀링.
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(ShipEngine))]
    public sealed class EngineFeedFx : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float _duration = 0.35f;
        [SerializeField] private float _arcHeight = 1.2f;
        [Tooltip("출발 높이 (m, 발 기준)")]
        [SerializeField] private float _fromHeight = 0.9f;
        [Tooltip("한 번에 여러 개면 이 간격으로 출발 (초)")]
        [SerializeField, Min(0f)] private float _stagger = 0.04f;
        [SerializeField, Min(0.01f)] private float _scale = 0.9f;

        private struct Flyer
        {
            public Transform Body;
            public Vector3 From;
            public float StartTime;
        }

        private readonly List<Flyer> _active = new List<Flyer>();
        private ShipEngine _engine;
        private ObjectPool<GameObject> _pool;

        private void Awake()
        {
            _engine = GetComponent<ShipEngine>();
            _pool = new ObjectPool<GameObject>(Create, g => g.SetActive(true), g => g.SetActive(false), Destroy, false, 8);
            _engine.Fed += HandleFed;
            enabled = false;
        }

        private void OnDestroy() => _engine.Fed -= HandleFed;

        private GameObject Create()
        {
            var go = new GameObject("EngineGemFlyer", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            return go;
        }

        private void HandleFed(ulong clientId, int count)
        {
            PlayerAvatar feeder = FindPlayer(clientId);
            if (feeder == null || _engine.Hopper == null) return;
            ItemData gem = _engine.CurrentPlanet != null ? _engine.CurrentPlanet.GemItem : null;
            if (gem == null) return;

            Vector3 from = feeder.transform.position + Vector3.up * _fromHeight;
            for (int i = 0; i < count; i++)
            {
                GameObject go = _pool.Get();
                go.GetComponent<MeshFilter>().sharedMesh = gem.PileMesh; // 들어갈 때 한 번 (매 프레임 아님)
                go.GetComponent<MeshRenderer>().sharedMaterial = gem.PileMaterial;
                go.transform.SetPositionAndRotation(from, Random.rotation); // 연출 전용 로컬 랜덤
                go.transform.localScale = Vector3.one * _scale;
                _active.Add(new Flyer { Body = go.transform, From = from, StartTime = Time.time + i * _stagger });
            }
            enabled = true;
        }

        private static PlayerAvatar FindPlayer(ulong clientId)
        {
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].OwnerClientId == clientId) return all[i];
            return null;
        }

        // 날아가는 게 있을 때만 켜진다
        private void Update()
        {
            Vector3 to = _engine.Hopper.position;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Flyer f = _active[i];
                float t = (Time.time - f.StartTime) / _duration;
                if (t < 0f) continue;
                if (t >= 1f)
                {
                    _pool.Release(f.Body.gameObject);
                    _active.RemoveAt(i);
                    continue;
                }
                Vector3 p = Vector3.Lerp(f.From, to, t);
                p.y += _arcHeight * 4f * t * (1f - t);
                f.Body.position = p;
                f.Body.localScale = Vector3.one * (_scale * (1f - 0.6f * t));
            }
            if (_active.Count == 0) enabled = false;
        }
    }
}
