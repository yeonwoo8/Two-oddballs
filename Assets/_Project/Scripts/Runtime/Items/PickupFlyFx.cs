using System.Collections.Generic;
using Game.Player;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Combat
{
    /// <summary>
    /// 주운 뭉치가 주운 사람 쪽으로 쏙 빨려 들어가는 연출. 판정은 서버가 이미 끝냈고(<see cref="Pickup.Collected"/>),
    /// 여기서는 그 자리에 모양 복사본(네트워크 오브젝트 아님, 풀)을 띄워 날린다. 동료가 주우면 동료 쪽으로, 자석펫이 주우면 펫 쪽으로 날아간다.
    /// 실행: 모두, 로컬.
    /// </summary>
    public sealed class PickupFlyFx : MonoBehaviour
    {
        [Tooltip("날아가는 시간 (초)")]
        [SerializeField, Min(0.05f)] private float _duration = 0.25f;
        [Tooltip("위로 휘는 높이 (m)")]
        [SerializeField] private float _arcHeight = 0.6f;
        [Tooltip("도착 지점 높이 (m, 발 기준)")]
        [SerializeField] private float _targetHeight = 1f;
        [Tooltip("도착할 때 크기 배율")]
        [SerializeField, Range(0f, 1f)] private float _endScale = 0.2f;

        private struct Flyer
        {
            public Transform Body;
            public Transform Target;
            public float TargetHeight;
            public Vector3 From;
            public Vector3 StartScale;
            public float StartTime;
        }

        private readonly List<Flyer> _active = new List<Flyer>();
        private ObjectPool<GameObject> _pool;

        private void Awake()
        {
            _pool = new ObjectPool<GameObject>(Create, g => g.SetActive(true), g => g.SetActive(false), Destroy, false, 8);
            Pickup.Collected += HandleCollected;
            enabled = false;
        }

        private void OnDestroy() => Pickup.Collected -= HandleCollected;

        private GameObject Create()
        {
            var go = new GameObject("PickupFlyer", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            return go;
        }

        private void HandleCollected(Pickup pickup, PlayerAvatar picker, int taken, bool byPet)
        {
            Transform pet = byPet ? picker.MagnetPet.CatchPoint : null;
            GameObject go = _pool.Get();
            go.GetComponent<MeshFilter>().sharedMesh = pickup.VisualMesh; // 줍는 순간 한 번 (매 프레임 아님)
            go.GetComponent<MeshRenderer>().sharedMaterial = pickup.VisualMaterial;
            Transform visual = pickup.Visual;
            go.transform.SetPositionAndRotation(visual.position, visual.rotation);
            go.transform.localScale = visual.lossyScale;

            _active.Add(new Flyer
            {
                Body = go.transform,
                Target = pet != null ? pet : picker.transform,
                TargetHeight = pet != null ? 0f : _targetHeight,
                From = visual.position,
                StartScale = visual.lossyScale,
                StartTime = Time.time,
            });
            enabled = true;
        }

        // 날아가는 게 있을 때만 켜진다
        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Flyer f = _active[i];
                float t = Mathf.Clamp01((Time.time - f.StartTime) / _duration);
                float eased = t * t; // 처음엔 천천히, 끝에 확 빨려 들어간다

                if (f.Target != null)
                {
                    Vector3 target = f.Target.position + Vector3.up * f.TargetHeight; // 캐릭터가 움직여도 따라간다
                    Vector3 pos = Vector3.LerpUnclamped(f.From, target, eased);
                    pos.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
                    f.Body.position = pos;
                    f.Body.localScale = f.StartScale * Mathf.Lerp(1f, _endScale, eased);
                }

                if (t < 1f && f.Target != null) continue;
                _pool.Release(f.Body.gameObject);
                _active.RemoveAt(i);
            }
            if (_active.Count == 0) enabled = false;
        }
    }
}
