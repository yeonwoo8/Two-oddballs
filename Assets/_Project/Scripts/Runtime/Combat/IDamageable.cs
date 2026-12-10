using UnityEngine;

namespace Game.Combat
{
    /// <summary>피해 한 번의 정보.</summary>
    public readonly struct DamageInfo
    {
        /// <summary>플레이어가 아닌 피해 출처 (몬스터 공격 등).</summary>
        public const ulong NoPlayerSource = ulong.MaxValue;

        public readonly int Amount;
        /// <summary>때린 플레이어 (공명 게이지·기여도 계산용).</summary>
        public readonly ulong SourceClientId;
        /// <summary>맞은 지점 (연출용).</summary>
        public readonly Vector3 Point;

        public DamageInfo(int amount, ulong sourceClientId, Vector3 point)
        {
            Amount = amount;
            SourceClientId = sourceClientId;
            Point = point;
        }
    }

    /// <summary>피해를 받을 수 있는 것 (몬스터, 나중에 플레이어·부서지는 소품). 판정은 서버만.</summary>
    public interface IDamageable
    {
        /// <summary>서버 전용. 클라이언트에서 부르면 아무것도 하지 않는다.</summary>
        void ServerApplyDamage(in DamageInfo info);
    }
}
