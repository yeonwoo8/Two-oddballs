using System;
using Game.Combat;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Level
{
    /// <summary>구덩이 하나 (네트워크 동기화용, <see cref="Crater"/>와 같은 값. 16바이트).</summary>
    public struct CraterNet : INetworkSerializeByMemcpy, IEquatable<CraterNet>
    {
        public float2 Center;
        public float Radius;
        public float Depth;

        public static CraterNet From(in Crater c) => new CraterNet { Center = c.Center, Radius = c.Radius, Depth = c.Depth };
        public Crater ToCrater() => new Crater { Center = Center, Radius = Radius, Depth = Depth };
        public bool Equals(CraterNet o) => Center.Equals(o.Center) && Radius == o.Radius && Depth == o.Depth;
        public override bool Equals(object obj) => obj is CraterNet o && Equals(o);
        public override int GetHashCode() => Center.GetHashCode();
    }

    /// <summary>
    /// 이 행성에 파인 구덩이 목록 (행성 씬에 하나). 땅 메시는 보내지 않고 "어디에, 얼마나"만 동기화한다.
    ///   서버: 융합 폭발 → <see cref="ServerDig"/> → 규칙으로 깊이를 정해 목록에 더한다
    ///   모두: 목록에 생긴 것을 <see cref="PlanetGround.Dig"/>로 자기 땅에 반영한다
    /// 늦게 들어오면 스폰될 때 받은 목록대로 조용히 판다. 행성을 떠나면 씬과 함께 사라진다.
    /// 이 컴포넌트가 없는 행성은 파이지 않는다.
    /// 실행: 판정 서버, 반영 모두.
    /// </summary>
    public sealed class CraterSync : NetworkBehaviour
    {
        [Serializable]
        private struct KeepFlatSpot
        {
            public Transform Center;
            [Min(0f)] public float Radius;
        }

        [SerializeField] private CraterSettings _settings;
        [SerializeField] private PlanetGround _ground;
        [Tooltip("파이지 않는 자리 (광맥, 우주선). 벽은 Obstacle 레이어에서 저절로 찾는다")]
        [SerializeField] private KeepFlatSpot[] _keepFlat;

        private readonly NetworkList<CraterNet> _craters = new NetworkList<CraterNet>();

        /// <summary>지금 행성의 구덩이 목록 (파이지 않는 행성이면 null).</summary>
        public static CraterSync Current { get; private set; }

        /// <summary>방금 파임 (흙 튀는 연출). 들어올 때 받은 것은 알리지 않는다. 실행: 모두, 로컬.</summary>
        public event Action<Crater> JustDug;

        public int Count => _craters.Count;

        // 장애물은 씬이 다 열린 뒤에야 모을 수 있어 Awake가 아니라 여기서
        public override void OnNetworkSpawn()
        {
            Current = this;
            var keep = new KeepFlat[_keepFlat.Length];
            for (int i = 0; i < keep.Length; i++)
            {
                Vector3 p = _keepFlat[i].Center.position;
                keep[i] = new KeepFlat(new float2(p.x, p.z), _keepFlat[i].Radius);
            }
            _ground.UseCraters(new CraterField(_ground.Surface, ObstacleFieldBuilder.Build(gameObject.scene), keep, _settings.Fade));
            for (int i = 0; i < _craters.Count; i++) _ground.Dig(_craters[i].ToCrater());
            _craters.OnListChanged += HandleChanged;
        }

        public override void OnNetworkDespawn()
        {
            _craters.OnListChanged -= HandleChanged;
            if (Current == this) Current = null;
        }

        /// <summary>그 자리를 판다. 벽·광맥 바로 옆이거나 최대 수에 닿았으면 false. 실행: 서버.</summary>
        public bool ServerDig(float2 center)
        {
            if (_craters.Count >= _settings.MaxCount) return false;
            if (!CraterRules.TryPlan(center, _settings.Radius, _settings.Depth, _settings.MinDepth, _settings.MaxSlopeDegrees,
                    _ground.Surface, _ground.Craters, out Crater crater)) return false;
            _craters.Add(CraterNet.From(crater)); // 호스트 자신의 땅도 HandleChanged에서 파인다
            return true;
        }

        private void HandleChanged(NetworkListEvent<CraterNet> change)
        {
            if (change.Type != NetworkListEvent<CraterNet>.EventType.Add) return;
            Crater crater = change.Value.ToCrater();
            _ground.Dig(crater);
            JustDug?.Invoke(crater);
        }
    }
}
