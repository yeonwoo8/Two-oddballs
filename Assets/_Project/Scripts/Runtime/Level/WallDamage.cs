using System;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 이 행성 벽들이 얼마나 부서졌나 (행성 씬에 하나). 벽마다 숫자 하나(<see cref="WallBreakRules"/>)만 동기화한다.
    ///   서버: 무언가 벽에 박으면 <see cref="ServerHit"/> → 규칙으로 새 상태를 구해 목록에 쓴다
    ///   모두: 목록이 바뀐 벽만 다시 만들고, 새로 떨어진 칸마다 <see cref="PieceFell"/> (파편 연출)
    /// 늦게 들어오면 스폰될 때 받은 목록대로 조용히 만든다. 행성을 떠나면 씬과 함께 사라진다.
    /// 실행: 판정 서버, 겉모습 모두.
    /// </summary>
    public sealed class WallDamage : NetworkBehaviour
    {
        [SerializeField] private WallKit _kit;
        [SerializeField] private PlanetGround _ground;
        [Tooltip("순서가 곧 번호 (두 컴퓨터가 같은 씬이라 같다)")]
        [SerializeField] private BreakableWall[] _walls;

        private readonly NetworkList<ulong> _fallen = new NetworkList<ulong>();

        /// <summary>지금 행성의 벽들 (없으면 null).</summary>
        public static WallDamage Current { get; private set; }

        /// <summary>겉조각 하나가 떨어짐 (자리, 벽 바깥 방향). 실행: 모두, 로컬 연출.</summary>
        public event Action<Vector3, Vector3> PieceFell;

        public int Count => _walls.Length;
        public BreakableWall Wall(int index) => _walls[index];

        private void Awake()
        {
            PlanetSurface surface = _ground.CreateSurface();
            for (int i = 0; i < _walls.Length; i++) _walls[i].Init(i, _kit, surface);
        }

        public override void OnNetworkSpawn()
        {
            Current = this;
            _fallen.OnListChanged += HandleChanged;
            if (IsServer)
                for (int i = 0; i < _walls.Length; i++) _fallen.Add(0);
            ShowAll();
        }

        public override void OnNetworkDespawn()
        {
            _fallen.OnListChanged -= HandleChanged;
            if (Current == this) Current = null;
        }

        /// <summary>from에 있는 것이 벽에 박음. reach 안의 가장 가까운 벽이 부서진다 (없으면 false: 우주선 등). 실행: 서버.</summary>
        public bool ServerHit(float2 from, float reach)
        {
            int best = -1;
            float bestDistance = reach;
            for (int i = 0; i < _walls.Length; i++)
            {
                float d = WallBreakRules.Distance(_walls[i].Layout, from);
                if (d > bestDistance) continue;
                bestDistance = d;
                best = i;
            }
            if (best < 0) return false;

            ulong next = WallBreakRules.Break(_fallen[best], _walls[best].Layout, from, _kit.CenterRows, _kit.SideRows);
            if (next != _fallen[best]) _fallen[best] = next;
            return true;
        }

        private void HandleChanged(NetworkListEvent<ulong> change)
        {
            if (change.Type == NetworkListEvent<ulong>.EventType.Value) ShowHit(change.Index, change.Value);
            else if (change.Type == NetworkListEvent<ulong>.EventType.Full) ShowAll();
        }

        private void ShowAll()
        {
            for (int i = 0; i < _walls.Length && i < _fallen.Count; i++)
                if (_walls[i].Shown != _fallen[i]) _walls[i].Show(_fallen[i]);
        }

        private void ShowHit(int index, ulong state)
        {
            BreakableWall wall = _walls[index];
            ulong before = wall.Shown;
            wall.Show(state);
            if (PieceFell == null) return;
            WallLayout layout = wall.Layout;
            for (int c = 0; c < layout.ColumnCount; c++)
            {
                float2 n = WallLayout.Normal(layout.FaceOf(c));
                for (int row = layout.BaseRow(c); row < layout.Rows; row++)
                    if (WallBreakRules.IsFallen(state, layout, c, row) && !WallBreakRules.IsFallen(before, layout, c, row))
                        PieceFell(wall.PieceCenter(c, row), new Vector3(n.x, 0f, n.y));
            }
        }
    }
}
