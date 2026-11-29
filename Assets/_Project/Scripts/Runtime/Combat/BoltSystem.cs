using Game.Core;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>발사 요청 하나: 어디서, 어느 방향으로, 어떤 탄을.</summary>
    public readonly struct BoltSpawn
    {
        public readonly float2 Origin;
        public readonly float2 Direction;
        /// <summary>그려지는 높이 (시뮬레이션은 XZ 2D).</summary>
        public readonly float Height;
        public readonly BoltParams Params;

        public BoltSpawn(float2 origin, float2 direction, float height, BoltParams p)
        {
            Origin = origin;
            Direction = direction;
            Height = height;
            Params = p;
        }
    }

    /// <summary>
    /// 이 화면의 에너지탄들을 고정 틱으로 시뮬레이션하고 그린다. 탄은 네트워크 오브젝트가 아니라
    /// 상태 배열(struct) + 풀링한 겉모습이다. 장애물은 활성 씬(현재 행성)에서 한 번 뽑는다.
    /// 1단계: 내가 쏜 탄만 (발사 요청은 <see cref="LocalFireRequests"/>). 2단계에서 네트워크 발사 이벤트도 여기로 온다.
    /// 실행: 각자 로컬. 탄이 있을 때만 Update.
    /// </summary>
    public sealed class BoltSystem : MonoBehaviour
    {
        [SerializeField] private BoltView _boltPrefab;
        [Tooltip("동시에 날 수 있는 탄 수 (넘으면 새 발사를 무시)")]
        [SerializeField, Min(16)] private int _capacity = 256;

        private BoltState[] _bolts;
        private BoltParams[] _params;
        private float[] _heights;
        private BoltView[] _views;
        private int _count;

        private ObstacleField _field = ObstacleField.Empty;
        private FixedTickClock _clock;
        private ObjectPool<BoltView> _pool;

        /// <summary>지금 날고 있는 탄 수.</summary>
        public int ActiveCount => _count;

        /// <summary>현재 장애물 수 (확인용).</summary>
        public int ObstacleCount => _field.Count;

        private void Awake()
        {
            _bolts = new BoltState[_capacity];
            _params = new BoltParams[_capacity];
            _heights = new float[_capacity];
            _views = new BoltView[_capacity];
            _clock = new FixedTickClock(CombatTick.Rate);
            _pool = new ObjectPool<BoltView>(
                createFunc: () => Instantiate(_boltPrefab, transform),
                actionOnGet: v => v.gameObject.SetActive(true),
                actionOnRelease: v => v.gameObject.SetActive(false),
                actionOnDestroy: v => Destroy(v.gameObject),
                collectionCheck: false,
                defaultCapacity: 32,
                maxSize: _capacity);

            // 구독은 Awake에서: 아래에서 컴포넌트를 끄면 Start가 불리지 않는다
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
            LocalFireRequests.Requested += Spawn;
            _field = ObstacleFieldBuilder.Build(SceneManager.GetActiveScene());
            enabled = false; // 탄이 생기면 켠다 (Update는 탄이 있을 때만)
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            LocalFireRequests.Requested -= Spawn;
        }

        // 행성이 바뀌면 장애물을 다시 뽑고 날던 탄은 지운다
        private void HandleActiveSceneChanged(Scene previous, Scene current)
        {
            _field = ObstacleFieldBuilder.Build(current);
            Clear();
            Debug.Log($"[BoltSystem] 장애물 {_field.Count}개 ({current.name})");
        }

        /// <summary>탄 하나를 시작한다.</summary>
        public void Spawn(BoltSpawn spawn)
        {
            if (_count >= _capacity) return;

            int i = _count++;
            _bolts[i] = BoltState.Spawn(spawn.Origin, spawn.Direction, spawn.Params);
            _params[i] = spawn.Params;
            _heights[i] = spawn.Height;
            _views[i] = _pool.Get();
            _views[i].Place(ToWorld(spawn.Origin, spawn.Height));
            enabled = true;
        }

        private void Update()
        {
            int ticks = _clock.Advance(Time.deltaTime);
            for (int tick = 0; tick < ticks; tick++)
            {
                for (int i = 0; i < _count; i++) BoltSimulation.Step(ref _bolts[i], _params[i], _field);
                RemoveDead();
            }

            // 틱 사이 프레임은 직전·현재 틱 위치를 보간해 부드럽게
            float alpha = _clock.Alpha;
            for (int i = 0; i < _count; i++)
            {
                float2 p = math.lerp(_bolts[i].PreviousPosition, _bolts[i].Position, alpha);
                _views[i].MoveTo(ToWorld(p, _heights[i]));
            }

            if (_count == 0) enabled = false;
        }

        // 죽은 탄은 마지막 탄과 자리를 바꿔 지운다 (순서는 상관없음, 할당 없음)
        private void RemoveDead()
        {
            for (int i = _count - 1; i >= 0; i--)
            {
                if (_bolts[i].Alive) continue;
                _pool.Release(_views[i]);
                int last = --_count;
                _bolts[i] = _bolts[last];
                _params[i] = _params[last];
                _heights[i] = _heights[last];
                _views[i] = _views[last];
                _views[last] = null;
            }
        }

        private void Clear()
        {
            for (int i = 0; i < _count; i++) _pool.Release(_views[i]);
            _count = 0;
            enabled = false;
        }

        private static Vector3 ToWorld(float2 xz, float height) => new Vector3(xz.x, height, xz.y);
    }
}
