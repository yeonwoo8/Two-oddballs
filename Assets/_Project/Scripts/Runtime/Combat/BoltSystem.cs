using System.Collections.Generic;
using Game.Core;
using Game.Level;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>발사 요청 하나: 누가(몇 번째 발사), 어디서, 어느 방향으로, 어떤 탄을, 몇 틱 앞당겨.</summary>
    public readonly struct BoltSpawn
    {
        public readonly ulong Shooter;
        public readonly ushort ShotId;
        public readonly float2 Origin;
        public readonly float2 Direction;
        /// <summary>땅에서 잰 높이. 그릴 때만 쓰고 땅 높이는 각자 공식으로 더한다 (시뮬레이션은 XZ 2D).</summary>
        public readonly float Height;
        public readonly BoltParams Params;
        /// <summary>늦게 받은 만큼 바로 진행할 틱 수 (<see cref="FireRules.CatchUpTicks"/>).</summary>
        public readonly int CatchUpTicks;
        /// <summary>맞혔을 때 피해 (서버에서만 적용).</summary>
        public readonly int Damage;
        /// <summary>겉모습 색 (쏜 사람의 스킨 에너지 색). 시뮬레이션과 무관.</summary>
        public readonly Color Color;
        /// <summary>반응 색 = 쏜 사람의 스킨 번호 (두 색 반응 판정, 서버).</summary>
        public readonly int ColorIndex;
        /// <summary>쏠 때 커서로 머리를 노린 몬스터 번호 (없으면 0). 그 몬스터를 맞히면 헤드샷.</summary>
        public readonly ulong HeadTarget;
        /// <summary>헤드샷일 때 피해.</summary>
        public readonly int HeadshotDamage;
        /// <summary>그림이 시작할 자리 (이 화면에 보이는 총구). 판정은 <see cref="Origin"/>만 쓴다.</summary>
        public readonly float2 VisualOrigin;

        public BoltSpawn(ulong shooter, ushort shotId, float2 origin, float2 direction, float height, BoltParams p, int catchUpTicks,
            int damage, Color color, int colorIndex, ulong headTarget = 0, int headshotDamage = 0, float2? visualOrigin = null)
        {
            VisualOrigin = visualOrigin ?? origin;
            HeadTarget = headTarget;
            HeadshotDamage = headshotDamage;
            Damage = damage;
            Color = color;
            ColorIndex = colorIndex;
            Shooter = shooter;
            ShotId = shotId;
            Origin = origin;
            Direction = direction;
            Height = height;
            Params = p;
            CatchUpTicks = catchUpTicks;
        }
    }

    /// <summary>
    /// 이 화면의 에너지탄들을 고정 틱으로 시뮬레이션하고 그린다. 탄은 네트워크 오브젝트가 아니라
    /// 상태 배열(struct) + 풀링한 겉모습이다. 장애물은 활성 씬(현재 행성)에서 한 번 뽑는다.
    /// 내 예측 탄, 서버가 승인한 남의 탄 모두 <see cref="BoltRequests"/>로 들어온다. 호스트에서는 이 시뮬레이션이 곧 서버의 정답.
    /// 실행: 각자 로컬. 탄이 있을 때만 Update.
    /// </summary>
    public sealed class BoltSystem : MonoBehaviour
    {
        [SerializeField] private BoltView _boltPrefab;
        [Tooltip("동시에 날 수 있는 탄 수 (넘으면 새 발사를 무시)")]
        [SerializeField, Min(16)] private int _capacity = 256;
        [Tooltip("한 번에 볼 수 있는 표적(몬스터) 수")]
        [SerializeField, Min(1)] private int _targetCapacity = 64;

        [Header("늦게 받은 탄의 그림 (판정과 무관)")]
        [Tooltip("보이는 총구에서 시작하게 한다. 끄면 판정 위치에 바로 나타난다")]
        [SerializeField] private bool _startAtMuzzle = true;
        [Tooltip("그림 속도 ÷ 탄속. 1이면 끝까지 탄속 그대로 (판정보다 늦게 닿음), 크면 초반에 빨라져 판정을 따라잡는다")]
        [SerializeField, Min(1f)] private float _visualSpeedScale = 1f;
        [Tooltip("판정이 끝난 뒤 남은 거리를 날 때 마지막 속도 ÷ 시작 속도. 서서히 빨라진다. 1이면 그대로, 클수록 표적이 먼저 반응하는 시간이 짧다")]
        [SerializeField, Min(1f)] private float _visualEndScale = 2f;
        [Tooltip("움직이며 쏠 때 몸과 실제 발사 위치가 옆으로 어긋난 만큼을 없애는 시간 (초)")]
        [SerializeField, Min(0f)] private float _visualSideSeconds = 0.35f;
        [Tooltip("보이는 총구가 실제 발사 위치에서 이보다 멀면 실제 위치에서 시작 (m). 이동 중 보간 지연보다 넉넉하게")]
        [SerializeField, Min(0f)] private float _maxVisualGap = 2.5f;

        private BoltState[] _bolts;
        private BoltParams[] _params;
        private ShotPath[] _paths;
        private BoltView[] _views;
        private ulong[] _shooters;
        private ushort[] _shotIds;
        private int[] _damages;
        private int[] _colorIndices;
        private ulong[] _headTargets;
        private int[] _headshotDamages;
        // 서버가 명중을 확인한 탄: 남은 틱(-1 = 확인 안 됨)과 닿았을 때 낼 명중
        private int[] _finishTicks;
        private BoltHit[] _finishHits;
        private IBoltTarget[] _finishTargets;
        // 그림이 판정 위치에서 처음 어긋난 만큼과 그 뒤 지난 시간
        private float2[] _visualOffsets;
        private float[] _visualTimes;
        private bool[] _hitPending; // 맞아서 끝남: 그림이 닿을 때 _finishHits를 보여 준다
        private BoltTails _tails;

        private TargetField _targets;
        private IBoltTarget[] _targetRefs;
        private int _targetsFrame = -1;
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
            _paths = new ShotPath[_capacity];
            _views = new BoltView[_capacity];
            _shooters = new ulong[_capacity];
            _shotIds = new ushort[_capacity];
            _damages = new int[_capacity];
            _colorIndices = new int[_capacity];
            _headTargets = new ulong[_capacity];
            _headshotDamages = new int[_capacity];
            _finishTicks = new int[_capacity];
            _finishHits = new BoltHit[_capacity];
            _finishTargets = new IBoltTarget[_capacity];
            _visualOffsets = new float2[_capacity];
            _visualTimes = new float[_capacity];
            _hitPending = new bool[_capacity];
            _tails = new BoltTails(_capacity);
            _targets = new TargetField(_targetCapacity);
            _targetRefs = new IBoltTarget[_targetCapacity];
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
            BoltRequests.SpawnRequested += Spawn;
            BoltRequests.RemoveRequested += Remove;
            BoltRequests.ConfirmRequested += Confirm;
            _field = ObstacleFieldBuilder.Build(SceneManager.GetActiveScene());
            enabled = false; // 탄이 생기면 켠다 (Update는 탄이 있을 때만)
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            BoltRequests.SpawnRequested -= Spawn;
            BoltRequests.RemoveRequested -= Remove;
            BoltRequests.ConfirmRequested -= Confirm;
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

            // 늦게 받은 탄: 지난 틱만큼 바로 진행 (결정적이라 쏜 쪽과 같은 자리). 그 사이 사라졌으면 만들지 않는다.
            // 앞당기는 사이 몬스터를 지나치면 그때 맞은 것으로 본다.
            RefreshTargets();
            BoltState bolt = BoltState.Spawn(spawn.Origin, spawn.Direction, spawn.Params);
            float2 visualStart = BoltVisualRules.Start(spawn.Origin, spawn.VisualOrigin, _maxVisualGap);
            ShotPath path = PlanetGround.ShotFrom(visualStart, spawn.Height);
            if (!FireRules.Advance(ref bolt, spawn.Params, _field, _targets, spawn.CatchUpTicks, out int hit))
            {
                BoltHit? reported = null;
                if (hit >= 0) reported = ReportHit(hit, spawn.Shooter, spawn.ShotId, spawn.Damage, spawn.HeadTarget, spawn.HeadshotDamage, spawn.ColorIndex, bolt.Position, path);
                // 앞당기는 사이 끝난 탄: 판정은 위에서 끝, 그림만 총구에서 끝난 자리까지 (너무 짧거나 보정이 꺼져 있으면 생략)
                float tailSeconds = _startAtMuzzle ? BoltVisualRules.TailSeconds(visualStart, bolt.Position, spawn.Params.Speed * _visualSpeedScale, _visualEndScale) : 0f;
                if (tailSeconds <= 0f)
                {
                    if (reported.HasValue) BoltRequests.RaiseHitShown(reported.Value);
                    return;
                }
                BoltView shown = _pool.Get();
                shown.SetLook(spawn.Color, spawn.ColorIndex);
                shown.Place(PlanetGround.PointOn(path, visualStart));
                _tails.Add(shown, visualStart, bolt.Position, path, tailSeconds, reported);
                enabled = true;
                return;
            }
            bolt.PreviousPosition = bolt.Position; // 원점에서 끌려오지 않게 보간 시작점도 맞춘다

            int i = _count++;
            _bolts[i] = bolt;
            _params[i] = spawn.Params;
            _paths[i] = path;
            _shooters[i] = spawn.Shooter;
            _shotIds[i] = spawn.ShotId;
            _damages[i] = spawn.Damage;
            _colorIndices[i] = spawn.ColorIndex;
            _headTargets[i] = spawn.HeadTarget;
            _headshotDamages[i] = spawn.HeadshotDamage;
            _finishTicks[i] = -1;
            _visualOffsets[i] = _startAtMuzzle ? visualStart - bolt.Position : float2.zero;
            _visualTimes[i] = 0f;
            _hitPending[i] = false;
            _views[i] = _pool.Get();
            _views[i].SetLook(spawn.Color, spawn.ColorIndex);
            _views[i].Place(PlanetGround.PointOn(path, bolt.Position + _visualOffsets[i]));
            enabled = true;
        }

        /// <summary>탄 하나를 지운다 (서버가 거부한 예측 탄). 이미 사라졌으면 아무것도 안 함.</summary>
        public void Remove(ulong shooter, ushort shotId)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_shooters[i] != shooter || _shotIds[i] != shotId) continue;
                _bolts[i].Alive = false;
                RemoveDead();
                return;
            }
        }

        /// <summary>
        /// 서버가 명중을 확인한 탄을 맞은 자리까지 마저 날린다. 닿으면 명중 연출을 낸다.
        /// 내 화면에서 먼저 맞아 이미 사라진 탄이면 아무것도 안 함 → 어느 쪽이 먼저 와도 연출은 한 번.
        /// </summary>
        /// <returns>닿기까지 남은 시간 (초). 탄이 없거나 이미 지나쳤으면 0.</returns>
        private float Confirm(BoltConfirm confirm)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_shooters[i] != confirm.Shooter || _shotIds[i] != confirm.ShotId) continue;
                bool headshot = HeadshotRules.IsHeadshot(_headTargets[i], confirm.Target.BoltTargetId);
                _finishHits[i] = new BoltHit(confirm.Shooter, confirm.ShotId, headshot ? _headshotDamages[i] : _damages[i],
                    _colorIndices[i], confirm.Point, headshot);
                _finishTargets[i] = confirm.Target;
                _finishTicks[i] = BoltFinishRules.TicksLeft(_bolts[i].Position, _bolts[i].Direction,
                    new float2(confirm.Point.x, confirm.Point.z), _params[i].Speed);
                float seconds = _finishTicks[i] * CombatTick.Delta;
                if (_finishTicks[i] > 0) return seconds;
                Finish(i);
                RemoveDead();
                return 0f;
            }
            return 0f;
        }

        // 확인된 탄의 한 틱: 어디서 끝날지 이미 정해졌으므로 몬스터는 보지 않는다
        private void StepConfirmed(int i)
        {
            if (--_finishTicks[i] > 0)
            {
                BoltSimulation.Step(ref _bolts[i], _params[i], _field);
                if (_bolts[i].Alive) return;
            }
            Finish(i);
        }

        // 확인된 명중의 연출. 몬스터가 그 한 발로 이미 사라졌으면 불꽃·히트 마커만
        private void Finish(int i)
        {
            _bolts[i].Alive = false;
            _hitPending[i] = true;
            if (_finishTargets[i].IsBoltTargetActive) _finishTargets[i].HandleBoltHit(_finishHits[i]);
            BoltRequests.RaiseHit(_finishHits[i]);
        }

        private void Update()
        {
            int ticks = _clock.Advance(Time.deltaTime);
            if (ticks > 0) RefreshTargets();
            for (int tick = 0; tick < ticks; tick++)
            {
                for (int i = 0; i < _count; i++)
                {
                    if (_finishTicks[i] >= 0)
                    {
                        StepConfirmed(i);
                        continue;
                    }
                    BoltSimulation.Step(ref _bolts[i], _params[i], _field, _targets, out int hit);
                    if (hit < 0) continue;
                    _hitPending[i] = true;
                    _finishHits[i] = ReportHit(hit, _shooters[i], _shotIds[i], _damages[i], _headTargets[i], _headshotDamages[i], _colorIndices[i], _bolts[i].Position, _paths[i]);
                }
                RemoveDead();
            }

            // 틱 사이 프레임은 직전·현재 틱 위치를 보간해 부드럽게
            float alpha = _clock.Alpha;
            for (int i = 0; i < _count; i++)
            {
                float2 p = math.lerp(_bolts[i].PreviousPosition, _bolts[i].Position, alpha);
                p += BoltVisualRules.Offset(_visualOffsets[i], _bolts[i].Direction, _params[i].Speed, _visualSpeedScale, _visualTimes[i], _visualSideSeconds);
                _visualTimes[i] += Time.deltaTime; // 그린 뒤에 더해 첫 프레임은 총구에서 시작
                _views[i].MoveTo(PlanetGround.PointOn(_paths[i], p));
            }

            _tails.Advance(Time.deltaTime, _visualEndScale);
            while (_tails.TryTakeFinished(out BoltView done)) _pool.Release(done);

            if (_count == 0 && _tails.Count == 0) enabled = false;
        }

        // 죽은 탄은 마지막 탄과 자리를 바꿔 지운다 (순서는 상관없음, 할당 없음)
        private void RemoveDead()
        {
            for (int i = _count - 1; i >= 0; i--)
            {
                if (_bolts[i].Alive) continue;
                ReleaseView(i);
                int last = --_count;
                _bolts[i] = _bolts[last];
                _params[i] = _params[last];
                _paths[i] = _paths[last];
                _views[i] = _views[last];
                _shooters[i] = _shooters[last];
                _shotIds[i] = _shotIds[last];
                _damages[i] = _damages[last];
                _colorIndices[i] = _colorIndices[last];
                _headTargets[i] = _headTargets[last];
                _headshotDamages[i] = _headshotDamages[last];
                _finishTicks[i] = _finishTicks[last];
                _finishHits[i] = _finishHits[last];
                _finishTargets[i] = _finishTargets[last];
                _visualOffsets[i] = _visualOffsets[last];
                _visualTimes[i] = _visualTimes[last];
                _hitPending[i] = _hitPending[last];
                _finishTargets[last] = null;
                _views[last] = null;
            }
        }

        // 죽은 탄의 그림: 아직 뒤처져 있으면 끝난 자리까지 점점 빠르게 마저 날리고(닿을 때 불꽃), 아니면 바로 풀로
        private void ReleaseView(int i)
        {
            if (math.any(_visualOffsets[i] != 0f))
            {
                Vector3 p = _views[i].transform.position;
                var shown = new float2(p.x, p.z);
                float seconds = BoltVisualRules.TailSeconds(shown, _bolts[i].Position, _params[i].Speed * _visualSpeedScale, _visualEndScale);
                if (seconds > 0f)
                {
                    _tails.Add(_views[i], shown, _bolts[i].Position, _paths[i], seconds, _hitPending[i] ? _finishHits[i] : (BoltHit?)null);
                    return;
                }
            }
            _pool.Release(_views[i]);
            if (_hitPending[i]) BoltRequests.RaiseHitShown(_finishHits[i]);
        }

        // 몬스터는 움직이므로 프레임마다 위치를 다시 모은다 (한 프레임 안의 틱 동안은 멈춰 있다고 본다)
        private void RefreshTargets()
        {
            if (_targetsFrame == Time.frameCount) return;
            _targetsFrame = Time.frameCount;
            _targets.Clear();
            IReadOnlyList<IBoltTarget> all = BoltTargets.All;
            for (int t = 0; t < all.Count; t++) // foreach는 인터페이스 열거자를 박싱해 매 프레임 할당
            {
                IBoltTarget target = all[t];
                if (!target.IsBoltTargetActive) continue;
                int index = _targets.Count;
                if (!_targets.Add(target.BoltTargetPosition, target.BoltTargetRadius)) break;
                _targetRefs[index] = target;
            }
        }

        // 맞은 표적에 알린다. 그 피해로 죽었으면 이번 프레임 남은 틱에서 시체에 탄이 막히지 않게 뺀다.
        // 헤드샷: 머리를 노린 바로 그 몬스터를 맞혔을 때만 (호스트에서는 이 판정이 곧 서버 판정)
        private BoltHit ReportHit(int targetIndex, ulong shooter, ushort shotId, int damage, ulong headTarget, int headshotDamage,
            int colorIndex, float2 position, in ShotPath path)
        {
            IBoltTarget target = _targetRefs[targetIndex];
            bool headshot = HeadshotRules.IsHeadshot(headTarget, target.BoltTargetId);
            var boltHit = new BoltHit(shooter, shotId, headshot ? headshotDamage : damage, colorIndex, PlanetGround.PointOn(path, position), headshot);
            target.HandleBoltHit(boltHit);
            BoltRequests.RaiseHit(boltHit);
            if (!target.IsBoltTargetActive) _targets.Disable(targetIndex);
            return boltHit;
        }

        private void Clear()
        {
            for (int i = 0; i < _count; i++) _pool.Release(_views[i]);
            while (_tails.TryTakeFinished(out BoltView view, all: true)) _pool.Release(view);
            _count = 0;
            enabled = false;
        }
    }
}
