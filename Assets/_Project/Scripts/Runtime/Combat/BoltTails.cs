using System.Collections.Generic;
using Game.Level;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 판정은 끝났지만 그림이 아직 닿지 않은 탄들. 끝난 자리까지 마저 날린다.
    /// 판정 배열(<see cref="BoltSystem"/>)과 섞지 않아 명중 계산에 끼어들 수 없다. 실행: 각자 로컬.
    /// </summary>
    public sealed class BoltTails
    {
        private struct Tail
        {
            public BoltView View;
            public float2 From;
            public float2 To;
            public ShotPath Path;
            public float Elapsed;
            public float Duration;
            public bool HasHit;
            public BoltHit Hit;
        }

        private readonly List<Tail> _tails;

        public BoltTails(int capacity) => _tails = new List<Tail>(capacity);

        public int Count => _tails.Count;

        /// <summary>그림 하나를 넘겨받는다. 다 날아가면 <see cref="TryTakeFinished"/>로 돌려준다.</summary>
        /// <param name="hit">몬스터에 맞아 끝났으면 그 명중. 닿는 순간 <see cref="BoltRequests.HitShown"/>을 낸다.</param>
        public void Add(BoltView view, float2 from, float2 to, in ShotPath path, float duration, BoltHit? hit = null) =>
            _tails.Add(new Tail
            {
                View = view, From = from, To = to, Path = path, Duration = duration,
                HasHit = hit.HasValue, Hit = hit.GetValueOrDefault(),
            });

        /// <summary>날고 있는 그림을 모두 한 프레임 진행한다. 다 닿은 것은 <see cref="TryTakeFinished"/>로 꺼낸다.</summary>
        /// <param name="endScale">끝에 닿을 때 속도 ÷ 시작 속도 (<see cref="BoltVisualRules.TailSeconds"/>와 같은 값).</param>
        public void Advance(float deltaTime, float endScale = 1f)
        {
            for (int i = 0; i < _tails.Count; i++)
            {
                Tail tail = _tails[i];
                tail.Elapsed += deltaTime;
                bool showHit = tail.HasHit && tail.Elapsed >= tail.Duration;
                if (showHit) tail.HasHit = false; // 한 번만
                _tails[i] = tail;
                if (showHit) BoltRequests.RaiseHitShown(tail.Hit);
                float arrived = BoltVisualRules.TailProgress(1f - BoltVisualRules.Remaining(tail.Elapsed, tail.Duration), endScale);
                tail.View.MoveTo(PlanetGround.PointOn(tail.Path, math.lerp(tail.From, tail.To, arrived)));
            }
        }

        /// <summary>다 날아간 그림 하나를 꺼내면 true. false가 나올 때까지 부른다.</summary>
        /// <param name="view">풀에 돌려줄 그림. 없으면 null.</param>
        /// <param name="all">아직 날고 있어도 꺼낸다 (행성이 바뀌어 모두 지울 때).</param>
        public bool TryTakeFinished(out BoltView view, bool all = false)
        {
            for (int i = _tails.Count - 1; i >= 0; i--)
            {
                if (!all && _tails[i].Elapsed < _tails[i].Duration) continue;
                view = _tails[i].View;
                int last = _tails.Count - 1;
                _tails[i] = _tails[last];
                _tails.RemoveAt(last);
                return true;
            }
            view = null;
            return false;
        }
    }
}
