using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>탄 명중 한 번 (누구의 몇 번째 탄이, 얼마의 피해로, 어디서).</summary>
    public readonly struct BoltHit
    {
        public readonly ulong Shooter;
        public readonly ushort ShotId;
        public readonly int Damage;
        /// <summary>반응 색 = 쏜 사람의 스킨 번호.</summary>
        public readonly int ColorIndex;
        public readonly Vector3 Point;
        /// <summary>머리를 노린 바로 그 몬스터를 맞혔나 (<see cref="HeadshotRules"/>). <see cref="Damage"/>에 이미 배율이 들어 있다.</summary>
        public readonly bool Headshot;

        public BoltHit(ulong shooter, ushort shotId, int damage, int colorIndex, Vector3 point, bool headshot)
        {
            Headshot = headshot;
            ColorIndex = colorIndex;
            Shooter = shooter;
            ShotId = shotId;
            Damage = damage;
            Point = point;
        }
    }

    /// <summary>
    /// 에너지탄이 맞힐 수 있는 것 (XZ 원). 몬스터만 등록하므로 아군 오사는 처음부터 없다.
    /// 맞았을 때 무엇을 할지(서버면 피해, 클라면 예측 연출)는 표적이 정한다 — <see cref="BoltSystem"/>은 네트워크를 모른다.
    /// </summary>
    public interface IBoltTarget
    {
        float2 BoltTargetPosition { get; }
        float BoltTargetRadius { get; }
        /// <summary>지금 맞을 수 있는가 (죽었거나 디스폰되면 false).</summary>
        bool IsBoltTargetActive { get; }
        /// <summary>네트워크 전체에서 같은 번호 (헤드샷 대상 비교). 몬스터는 NetworkObjectId.</summary>
        ulong BoltTargetId { get; }
        /// <summary>이 컴퓨터의 시뮬레이션에서 탄이 맞음. 실행: 모두, 로컬.</summary>
        void HandleBoltHit(in BoltHit hit);
    }

    /// <summary>표적 등록 통로. 표적이 스폰·디스폰될 때 스스로 넣고 뺀다. 실행: 각자 로컬.</summary>
    public static class BoltTargets
    {
        private static readonly List<IBoltTarget> _all = new List<IBoltTarget>();

        public static IReadOnlyList<IBoltTarget> All => _all;

        public static void Register(IBoltTarget target)
        {
            if (!_all.Contains(target)) _all.Add(target);
        }

        public static void Unregister(IBoltTarget target) => _all.Remove(target);
    }
}
