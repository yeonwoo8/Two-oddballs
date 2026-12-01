using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>융합 승인 상태 (서버가 관리, 두 화면에 동기화).</summary>
    public struct FusionApproval
    {
        /// <summary>승인 번호. 0은 "승인 없음". 새로 승인될 때마다 바뀐다.</summary>
        public uint Id;
        /// <summary>승인된 교차점 (XZ).</summary>
        public float2 Point;
        /// <summary>마지막으로 조건이 맞았던 서버 시각 (잠깐 흔들려도 유지하는 기준).</summary>
        public double LastValidAt;
        public bool Active;
    }

    /// <summary>승인 번호로 온 융합 발사를 거절하는 이유.</summary>
    public enum FusionFireReject : byte
    {
        None,
        InvalidId,      // 지났거나 이미 쓴 번호
        NotApproved,    // 승인받은 두 사람이 아님
        NotAiming,      // 조준을 풀었음
        GaugeNotFull,   // 공명 게이지 부족
        OrbActive,      // 구체가 이미 떠 있음
    }

    /// <summary>
    /// 융합 승인 규칙. 서버가 조준 입력으로 교차·사거리·공명을 계속 확인해 승인을 주고, 발사 요청은 그 번호로만 받는다.
    ///   - 조건이 새로 맞으면 새 번호 (같은 승인 안에서는 번호 유지, 교차점만 갱신)
    ///   - 조건이 깨져도 잠깐(초안 0.15초)은 유지 → 손이 살짝 떨려도 끊기지 않음
    ///   - 같은 번호는 한 번만 소모 → 둘이 동시에 눌러도 구체 생성·공명 차감은 한 번
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class FusionApprovalRules
    {
        /// <summary>
        /// 이번 확인 결과를 반영한다. 동기화할 만큼 바뀌었으면 true
        /// (승인 생김·사라짐, 또는 교차점이 <paramref name="pointEpsilon"/> 넘게 움직임).
        /// </summary>
        public static bool Update(ref FusionApproval approval, bool valid, float2 point, double now,
            float holdSeconds, float pointEpsilon, ref uint lastIssuedId)
        {
            if (valid)
            {
                if (!approval.Active)
                {
                    lastIssuedId = lastIssuedId == uint.MaxValue ? 1u : lastIssuedId + 1u; // 0은 "없음"이라 건너뛴다
                    approval.Id = lastIssuedId;
                    approval.Active = true;
                    approval.Point = point;
                    approval.LastValidAt = now;
                    return true;
                }

                approval.LastValidAt = now;
                if (math.distancesq(approval.Point, point) <= pointEpsilon * pointEpsilon) return false;
                approval.Point = point;
                return true;
            }

            if (approval.Active && now - approval.LastValidAt > holdSeconds)
            {
                approval.Active = false;
                return true;
            }
            return false;
        }

        /// <summary>번호가 지금 승인과 같고 살아 있는가 (상태를 바꾸지 않는다). 다른 조건을 다 확인한 뒤에 소모하기 위해.</summary>
        public static bool CanConsume(in FusionApproval approval, uint requestedId) =>
            approval.Active && requestedId != 0 && requestedId == approval.Id;

        /// <summary>
        /// 융합 발사 요청을 받아도 되는지 (상태를 바꾸지 않는다). 모두 통과했을 때만 호출한 쪽이 번호 소모·공명 사용·구체 생성을 한꺼번에 한다
        /// → 뒤 조건이 실패해 "번호만 쓰이고 구체는 없는" 상태가 생기지 않는다.
        /// </summary>
        public static FusionFireReject CheckFire(in FusionApproval approval, uint requestedId,
            bool shooterIsApproved, bool shooterIsAiming, bool gaugeFull, bool orbActive)
        {
            if (!CanConsume(approval, requestedId)) return FusionFireReject.InvalidId;
            if (!shooterIsApproved) return FusionFireReject.NotApproved;
            if (!shooterIsAiming) return FusionFireReject.NotAiming;
            if (!gaugeFull) return FusionFireReject.GaugeNotFull;
            if (orbActive) return FusionFireReject.OrbActive;
            return FusionFireReject.None;
        }

        /// <summary>발사 요청: 번호가 지금 승인과 같고 살아 있으면 소모하고 true. 같은 번호의 두 번째 요청은 false.</summary>
        public static bool TryConsume(ref FusionApproval approval, uint requestedId)
        {
            if (!CanConsume(approval, requestedId)) return false;
            approval.Active = false;
            return true;
        }
    }
}
