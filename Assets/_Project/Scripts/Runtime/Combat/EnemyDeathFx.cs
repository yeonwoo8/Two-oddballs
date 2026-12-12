using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터가 죽으면 그 자리에 모양 복사본(네트워크 오브젝트 아님)을 띄워 Death 클립을 재생하고 치운다.
    /// 서버는 몸을 바로 디스폰하므로(드롭·판정은 즉시), 쓰러지는 건 각자 화면의 연출 — 줍기 날아가기와 같은 방식.
    /// 모양은 몬스터 종류의 <see cref="EnemyData.DeathVisual"/> (종류별 풀).
    /// 실행: 모두, 로컬 (Bootstrap에 하나).
    /// </summary>
    public sealed class EnemyDeathFx : MonoBehaviour
    {
        private static readonly int DieHash = Animator.StringToHash("Die");

        private struct Corpse
        {
            public GameObject Prefab;
            public GameObject Instance;
            public Animator Animator;
            public float FallTime; // 맞힌 탄이 닿을 때까지 서 있다가 쓰러진다
            public bool Fallen;
            public float EndTime;
        }

        private readonly Dictionary<GameObject, ObjectPool<GameObject>> _pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private readonly List<Corpse> _active = new List<Corpse>();

        private void Awake()
        {
            Enemy.LocalDied += HandleDied;
            enabled = false;
        }

        private void OnDestroy() => Enemy.LocalDied -= HandleDied;

        private void HandleDied(Enemy enemy, float fallDelay)
        {
            GameObject prefab = enemy.Data.DeathVisual;
            if (prefab == null) return;
            if (!_pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
            {
                // 몬스터 종류마다 처음 한 번
                pool = new ObjectPool<GameObject>(() => Instantiate(prefab, transform), g => g.SetActive(true), g => g.SetActive(false), Destroy, false, 4);
                _pools.Add(prefab, pool);
            }

            GameObject corpse = pool.Get();
            corpse.transform.SetPositionAndRotation(enemy.transform.position, enemy.transform.rotation);
            Animator animator = corpse.GetComponentInChildren<Animator>(); // 죽을 때 한 번 (매 프레임 아님)
            if (animator != null) animator.Rebind();
            var entry = new Corpse
            {
                Prefab = prefab,
                Instance = corpse,
                Animator = animator,
                FallTime = Time.time + fallDelay,
                EndTime = Time.time + fallDelay + enemy.Data.DeathVisualSeconds,
            };
            if (fallDelay <= 0f) Fall(ref entry);
            _active.Add(entry);
            enabled = true;
        }

        private static void Fall(ref Corpse corpse)
        {
            corpse.Fallen = true;
            if (corpse.Animator != null) corpse.Animator.SetTrigger(DieHash);
        }

        // 쓰러지는 게 있을 때만 켜진다
        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (!_active[i].Fallen && Time.time >= _active[i].FallTime)
                {
                    Corpse corpse = _active[i];
                    Fall(ref corpse);
                    _active[i] = corpse;
                }
                if (Time.time < _active[i].EndTime) continue;
                _pools[_active[i].Prefab].Release(_active[i].Instance);
                _active.RemoveAt(i);
            }
            if (_active.Count == 0) enabled = false;
        }
    }
}
