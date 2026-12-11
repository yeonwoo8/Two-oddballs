using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>광맥 수치 (VeinSettings에서 만든다).</summary>
    public readonly struct VeinParams
    {
        /// <summary>혼자 캘 때 0 → 다 캐기까지 (초).</summary>
        public readonly float SoloSeconds;
        /// <summary>둘이 캘 때 (초).</summary>
        public readonly float DuoSeconds;
        /// <summary>아무도 안 캘 때 가득 → 0까지 줄어드는 시간 (초).</summary>
        public readonly float DecaySeconds;
        /// <summary>다 캔 뒤 다시 생기기까지 (초).</summary>
        public readonly float RespawnSeconds;

        public VeinParams(float soloSeconds, float duoSeconds, float decaySeconds, float respawnSeconds)
        {
            SoloSeconds = soloSeconds;
            DuoSeconds = duoSeconds;
            DecaySeconds = decaySeconds;
            RespawnSeconds = respawnSeconds;
        }
    }

    /// <summary>
    /// 광맥 상태: 마지막 기록 시각(<see cref="Since"/>)의 진행도와 그때부터의 채굴자 수.
    /// 채굴자 수가 바뀔 때만 다시 기록하고, 그 사이 진행도는 시각으로 계산한다 (과열과 같은 방식).
    /// </summary>
    public struct VeinState
    {
        public float Progress;
        public double Since;
        public int Miners;
        public bool Completed;
        public double RespawnAt;
    }

    /// <summary>
    /// Y1 광맥 손채굴 규칙. 혼자 3초·둘 1.5초(초안), 손을 놓으면 서서히 줄어듦, 완료는 한 번만
    /// (손채굴과 등껍질 돌진이 같은 틱에 와도 보상 1회), 다 캔 뒤 일정 시간 뒤 다시 생김.
    /// 프레임 시간에 의존하지 않는다 (시각만 본다).
    /// 실행: 서버 판정, 모두 표시(같은 식으로 진행 막대). 순수 C#, 할당 없음.
    /// </summary>
    public static class VeinMiningRules
    {
        /// <summary>채굴자 수에 따른 초당 진행 변화 (0명이면 음수 = 줄어듦).</summary>
        public static float RateFor(int miners, in VeinParams p)
        {
            if (miners <= 0) return p.DecaySeconds > 0f ? -1f / p.DecaySeconds : 0f;
            return miners == 1 ? 1f / p.SoloSeconds : 1f / p.DuoSeconds;
        }

        /// <summary>지금 진행도 (0~1). 다 캔 광맥은 1.</summary>
        public static float ProgressAt(in VeinState s, double now, in VeinParams p)
        {
            if (s.Completed) return 1f;
            double elapsed = math.max(0.0, now - s.Since);
            return math.saturate(s.Progress + RateFor(s.Miners, p) * (float)elapsed);
        }

        /// <summary>채굴자 수가 바뀜: 지금까지의 진행을 확정하고 새 속도로. 다 캔 광맥은 무시.</summary>
        public static void SetMiners(ref VeinState s, double now, int miners, in VeinParams p)
        {
            if (s.Completed) return;
            s.Progress = ProgressAt(s, now, p);
            s.Since = now;
            s.Miners = miners < 0 ? 0 : miners;
        }

        /// <summary>손채굴로 다 캤나 (서버가 매 프레임 확인 → 맞으면 <see cref="TryComplete"/>).</summary>
        public static bool IsMinedOut(in VeinState s, double now, in VeinParams p) =>
            !s.Completed && s.Miners > 0 && ProgressAt(s, now, p) >= 1f;

        /// <summary>
        /// 완료 (손채굴·돌진 공통). 이미 완료됐으면 false → 보상은 한 번만.
        /// </summary>
        public static bool TryComplete(ref VeinState s, double now, in VeinParams p)
        {
            if (s.Completed) return false;
            s.Completed = true;
            s.Progress = 1f;
            s.Miners = 0;
            s.Since = now;
            s.RespawnAt = now + p.RespawnSeconds;
            return true;
        }

        /// <summary>다시 생길 시각이 지났으면 새 광맥으로 (진행 0). 바뀌었으면 true.</summary>
        public static bool TryRespawn(ref VeinState s, double now)
        {
            if (!s.Completed || now < s.RespawnAt) return false;
            s = new VeinState { Since = now };
            return true;
        }
    }
}
