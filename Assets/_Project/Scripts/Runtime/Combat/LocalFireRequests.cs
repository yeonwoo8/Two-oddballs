using System;

namespace Game.Combat
{
    /// <summary>
    /// 이 화면에서 탄을 시작하라는 요청 통로. 쏘는 쪽(<see cref="PlayerShooter"/>)과 그리는 쪽(<see cref="BoltSystem"/>)이
    /// 서로를 모르게 한다. 2단계에서는 네트워크로 받은 발사 이벤트도 같은 통로로 들어온다.
    /// 실행: 각자 로컬.
    /// </summary>
    public static class LocalFireRequests
    {
        public static event Action<BoltSpawn> Requested;

        public static void Raise(in BoltSpawn spawn) => Requested?.Invoke(spawn);
    }
}
