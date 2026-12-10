using System;

namespace Game.Combat
{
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

        public static void Spawn(in BoltSpawn spawn) => SpawnRequested?.Invoke(spawn);

        public static void RaiseHit(in BoltHit hit) => HitSimulated?.Invoke(hit);

        public static void Remove(ulong shooter, ushort shotId) => RemoveRequested?.Invoke(shooter, shotId);
    }
}
