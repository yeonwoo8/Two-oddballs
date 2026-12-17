using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>서버가 확인한 명중 하나 (어느 탄이, 무엇을, 어디서).</summary>
    public readonly struct BoltConfirm
    {
        public readonly ulong Shooter;
        public readonly ushort ShotId;
        public readonly IBoltTarget Target;
        public readonly Vector3 Point;

        public BoltConfirm(ulong shooter, ushort shotId, IBoltTarget target, Vector3 point)
        {
            Shooter = shooter;
            ShotId = shotId;
            Target = target;
            Point = point;
        }
    }

    /// <summary>
    /// 이 화면의 탄을 시작·제거하라는 요청 통로. 쏘는 쪽(<see cref="PlayerShooter"/>, 내 발사·네트워크로 받은 발사 모두)과
    /// 그리는 쪽(<see cref="BoltSystem"/>)이 서로를 모르게 한다.
    /// 실행: 각자 로컬.
    /// </summary>
    public static class BoltRequests
    {
        /// <summary>탄 하나를 시작.</summary>
        public static event Action<BoltSpawn> SpawnRequested;

        /// <summary>탄 하나를 제거 (쏜 사람, 발사 번호). 서버가 거부한 예측 탄.</summary>
        public static event Action<ulong, ushort> RemoveRequested;

        /// <summary>
        /// 이 화면의 시뮬레이션에서 탄이 표적에 맞음 (내 탄이면 히트 마커·명중 불꽃 등 로컬 연출).
        /// 클라에서는 예측, 서버(호스트)에서는 정답. 피해는 표적이 서버에서만 적용한다.
        /// </summary>
        public static event Action<BoltHit> HitSimulated;

        /// <summary>
        /// 서버가 명중을 확인한 탄: 지우지 않고 맞은 자리까지 날려 거기서 명중 연출을 낸다. 실행: 클라이언트, 로컬.
        /// 답은 닿기까지 남은 시간(초) — 그 탄이 이미 없으면 0.
        /// </summary>
        public static event Func<BoltConfirm, float> ConfirmRequested;

        public static float Confirm(in BoltConfirm confirm) => ConfirmRequested?.Invoke(confirm) ?? 0f;

        public static void Spawn(in BoltSpawn spawn) => SpawnRequested?.Invoke(spawn);

        public static void RaiseHit(in BoltHit hit) => HitSimulated?.Invoke(hit);

        /// <summary>맞은 탄의 그림이 맞은 자리에 닿음 (불꽃). 늦게 받은 탄은 <see cref="HitSimulated"/>보다 늦다. 실행: 각자 로컬.</summary>
        public static event Action<BoltHit> HitShown;

        public static void RaiseHitShown(in BoltHit hit) => HitShown?.Invoke(hit);

        public static void Remove(ulong shooter, ushort shotId) => RemoveRequested?.Invoke(shooter, shotId);
    }
}
