namespace Game.Combat
{
    /// <summary>
    /// 자석펫이 무엇을 줍는지 (정책 PET). 거리는 XZ 제곱으로 받는다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class MagnetRules
    {
        /// <summary>펫이 주워도 되는 뭉치인가. 내가 버린 것을 되주우면 동료에게 건네줄 수 없다.</summary>
        public static bool CanCollect(bool petCollects, bool droppedByMe, double age, double settleSeconds)
            => petCollects && !droppedByMe && age >= settleSeconds;

        /// <summary>범위 안인가 (딱 맞아도 됨).</summary>
        public static bool InRange(float distanceSq, float radius) => distanceSq <= radius * radius;

        /// <summary>둘 다 주울 수 있을 때 내 쪽이 가져가나: 가까운 사람, 같으면 번호가 작은 사람 (처리 순서와 무관하게 한 명).</summary>
        public static bool IsMine(float myDistanceSq, ulong myId, float otherDistanceSq, ulong otherId)
            => myDistanceSq != otherDistanceSq ? myDistanceSq < otherDistanceSq : myId < otherId;
    }
}
