using System.Collections.Generic;

namespace Game.Player
{
    /// <summary>
    /// 접속 순서대로 스킨 고르기: 지금 아무도 안 쓰는 가장 작은 번호.
    /// clientId는 재접속할 때마다 늘어나므로 순서로 쓰지 않는다. 이 방식이면 P2가 나갔다 들어와도 같은 스킨을 받는다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class SkinAssigner
    {
        /// <summary>
        /// 비어 있는 가장 작은 스킨 번호. 전부 쓰이고 있으면 사용 수로 돌려 가며 겹치게 준다. 스킨이 없으면 -1.
        /// </summary>
        /// <param name="usedIndices">지금 다른 플레이어가 쓰는 스킨 번호들.</param>
        /// <param name="skinCount">고를 수 있는 스킨 수.</param>
        public static int PickIndex(IReadOnlyList<int> usedIndices, int skinCount)
        {
            if (skinCount <= 0) return -1;

            for (int candidate = 0; candidate < skinCount; candidate++)
            {
                bool used = false;
                for (int i = 0; i < usedIndices.Count; i++)
                {
                    if (usedIndices[i] == candidate)
                    {
                        used = true;
                        break;
                    }
                }

                if (!used) return candidate;
            }

            return usedIndices.Count % skinCount;
        }
    }
}
