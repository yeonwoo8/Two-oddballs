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

        public static void Spawn(in BoltSpawn spawn) => SpawnRequested?.Invoke(spawn);

        public static void Remove(ulong shooter, ushort shotId) => RemoveRequested?.Invoke(shooter, shotId);
    }
}
