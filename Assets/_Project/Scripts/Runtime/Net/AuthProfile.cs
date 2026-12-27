using UnityEngine;

namespace Game.Net
{
    /// <summary>
    /// 인증 프로필 이름. 같은 PC에서 여러 인스턴스(Multiplayer Play Mode 가상 플레이어)가 돌면
    /// 같은 익명 계정으로 로그인해 Player ID가 겹치므로, 에디터에서는 인스턴스마다 다른 프로필을 쓴다.
    /// 실행: 각 클라이언트 로컬.
    /// </summary>
    public static class AuthProfile
    {
        private const string DefaultProfile = "default";

        /// <summary>현재 실행 인스턴스에 쓸 프로필 이름 (영숫자, 30자 이하).</summary>
        public static string ForThisInstance()
        {
#if UNITY_EDITOR
            // 가상 플레이어는 Library/VP/<id>/ 아래 복제 프로젝트에서 돌아 dataPath가 서로 다르다.
            return "editor" + StableHash(Application.dataPath).ToString("x8");
#elif ODDBALLS_MEASURE
            // 측정 빌드는 한 PC에서 둘을 띄우므로 실행 인자로 나눈다
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-mprofile");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultProfile;
#else
            return DefaultProfile;
#endif
        }

        // string.GetHashCode는 실행마다 달라질 수 있어 FNV-1a로 고정
        private static uint StableHash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return hash;
        }
    }
}
