using System;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// <see cref="BoltSystem"/>의 탄 배열을 읽기만 한다. 측정 때문에 게임 코드에 공개 API를 늘리지 않으려고 반사(reflection)를 쓴다.
    /// 배열 참조는 한 번만 얻는다.
    /// </summary>
    public sealed class BoltProbe
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        public readonly BoltSystem System;
        private readonly BoltView[] _views;
        private readonly ulong[] _shooters;
        private readonly ushort[] _shotIds;

        public BoltProbe()
        {
            System = UnityEngine.Object.FindFirstObjectByType<BoltSystem>(FindObjectsInactive.Include);
            _views = (BoltView[])Field("_views");
            _shooters = (ulong[])Field("_shooters");
            _shotIds = (ushort[])Field("_shotIds");
        }

        public int Count => System.ActiveCount;

        /// <summary>화면에 보이는 탄 위치 (틱 사이 보간 포함).</summary>
        public void Read(int i, out ulong shooter, out ushort shotId, out float2 position)
        {
            shooter = _shooters[i];
            shotId = _shotIds[i];
            Vector3 p = _views[i].transform.position;
            position = new float2(p.x, p.z);
        }

        /// <summary>탄 시스템의 Update를 직접 부를 수 있게 꺼낸다 (스크립트 비용만 따로 재기).</summary>
        public Action UpdateDelegate() =>
            (Action)Delegate.CreateDelegate(typeof(Action), System, typeof(BoltSystem).GetMethod("Update", Private));

        /// <summary>플레이어 무기의 탄 수치.</summary>
        public static BoltParams ParamsOf(PlayerShooter shooter) =>
            (BoltParams)typeof(PlayerShooter).GetField("_params", Private).GetValue(shooter);

        private object Field(string name) => typeof(BoltSystem).GetField(name, Private).GetValue(System);
    }
}
