using System;
using System.Collections;
using System.Diagnostics;
using Game.Combat;
using Game.Core;
using Game.Player;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 동시 탄 수별 프레임 시간과 탄 시스템 스크립트 시간. 호스트 혼자, 수직동기 끔, 몬스터 없음.
    /// 탄 시스템의 Update는 여기서 직접 불러 그 시간만 따로 잰다 (컴포넌트는 꺼 두어 두 번 돌지 않는다).
    /// </summary>
    public static class BoltPerf
    {
        private static readonly int[] Counts = { 0, 10, 50, 100, 200, 256, 0 };
        private const float WarmSeconds = 3f;
        private const float RecordSeconds = 10f;
        private const int MaxFrames = 60000;

        public static IEnumerator Run(MeasureLog log, PlayerAvatar me)
        {
            var probe = new BoltProbe();
            BoltParams p = BoltProbe.ParamsOf(me.GetComponent<PlayerShooter>());
            Action step = probe.UpdateDelegate();
            var random = new Unity.Mathematics.Random(5);
            var frames = new float[MaxFrames];
            var scripts = new float[MaxFrames];
            ushort shotId = 0;
            log.Row("INFO", SystemInfo.processorType, SystemInfo.graphicsDeviceName, Screen.width + "x" + Screen.height);
            yield return new WaitForSeconds(8f); // 로딩·셰이더 준비가 끝날 때까지

            foreach (int target in Counts)
            {
                int n = 0;
                long sum = 0;
                float recordAt = Time.realtimeSinceStartup + WarmSeconds;
                float end = recordAt + RecordSeconds;
                int collections = -1;
                while (Time.realtimeSinceStartup < end && n < MaxFrames)
                {
                    while (probe.Count < target)
                    {
                        float2 direction = random.NextFloat2Direction();
                        // 처음 채울 때 한꺼번에 사라지지 않게 앞당길 틱을 흩뜨린다
                        int before = probe.Count;
                        BoltRequests.Spawn(new BoltSpawn(0, shotId++, random.NextFloat2(-8f, 8f), direction, 0.5f, p, random.NextInt(0, 20), 0, Color.cyan, 0));
                        if (probe.Count == before) break; // 바로 장애물에 맞음: 다음 프레임에 다시
                    }
                    probe.System.enabled = false;
                    long t = Stopwatch.GetTimestamp();
                    step();
                    float ms = (Stopwatch.GetTimestamp() - t) * 1000f / Stopwatch.Frequency;
                    probe.System.enabled = false;

                    if (Time.realtimeSinceStartup >= recordAt)
                    {
                        if (collections < 0) collections = GC.CollectionCount(0);
                        frames[n] = Time.unscaledDeltaTime * 1000f;
                        scripts[n] = ms;
                        sum += probe.Count;
                        n++;
                    }
                    yield return null;
                }
                if (n == 0) continue;
                int gcs = GC.CollectionCount(0) - collections;
                Array.Sort(frames, 0, n);
                Array.Sort(scripts, 0, n);
                log.Row("PERF", target, (double)sum / n, n, Mean(frames, n), frames[n / 2], frames[(int)(n * 0.99f)],
                    Mean(scripts, n), scripts[n / 2], scripts[(int)(n * 0.99f)], gcs);
            }
        }

        private static float Mean(float[] values, int n)
        {
            double s = 0;
            for (int i = 0; i < n; i++) s += values[i];
            return (float)(s / n);
        }
    }
}
