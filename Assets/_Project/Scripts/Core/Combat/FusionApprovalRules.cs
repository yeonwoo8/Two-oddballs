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

        /// <summary>발사 요청: 번호가 지금 승인과 같고 살아 있으면 소모하고 true. 같은 번호의 두 번째 요청은 false.</summary>
        public static bool TryConsume(ref FusionApproval approval, uint requestedId)
        {
            if (!approval.Active || requestedId == 0 || requestedId != approval.Id) return false;
            approval.Active = false;
            return true;
        }
    }
}
