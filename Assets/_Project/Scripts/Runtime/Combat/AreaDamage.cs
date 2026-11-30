using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 범위 피해 (반응 폭발, 합체 구체 폭발): 원 안의 표적(몬스터만 등록되어 아군 오사 없음)에게 피해.
    /// 실행: 서버.
    /// </summary>
    public static class AreaDamage
    {
        // 피해로 죽으면 표적 목록이 바뀌므로 복사해서 돈다 (서버 한 곳에서만 쓰므로 공유 버퍼)
        private static readonly List<IBoltTarget> _buffer = new List<IBoltTarget>();

        /// <returns>피해를 받은 표적 수</returns>
        public static int ServerApply(float2 center, float height, float radius, int damage, ulong sourceClientId)
        {
            _buffer.Clear();
            _buffer.AddRange(BoltTargets.All);
            Vector3 point = new Vector3(center.x, height, center.y);
            int count = 0;
            foreach (IBoltTarget target in _buffer)
            {
                if (!target.IsBoltTargetActive || !(target is IDamageable damageable)) continue;
                float reach = radius + target.BoltTargetRadius;
                if (math.distancesq(target.BoltTargetPosition, center) > reach * reach) continue;
                damageable.ServerApplyDamage(new DamageInfo(damage, sourceClientId, point));
                count++;
            }
            _buffer.Clear();
            return count;
        }
    }
}
