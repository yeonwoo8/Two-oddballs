using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 자석펫이 나르는 뭉치들의 모습 (네트워크 오브젝트가 아닌 복사본, 재사용한다).
    /// 바닥에서 기다림 → 펫에 매달림 → 주인에게 빨려 들어감. 움직임은 <see cref="MagnetPetView"/>가 정한다.
    /// 실행: 모두, 로컬 표시용.
    /// </summary>
    public sealed class MagnetPetCargo
    {
        private const float HangRadius = 0.22f;  // 자석 둘레에 매달리는 반경 (m)
        private const float HangSharpness = 40f; // 매달린 뭉치가 펫을 따라붙는 빠르기
        private const float HangScale = 0.75f;
        private const float DeliverSeconds = 0.22f;
        private const float DeliverScale = 0.15f;
        private const float GoldenAngle = 2.4f;  // 몇 개가 매달려도 고르게 퍼진다

        private enum State { Waiting, Held, Delivering }

        private sealed class Item
        {
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public State State;
            public Vector3 Position; // 부모(주인)가 움직여도 이 자리에 있게 월드 위치를 따로 든다
            public Quaternion Rotation;
            public Vector3 Scale;
            public Vector3 DeliverFrom;
            public float DeliverStart;
        }

        private readonly Transform _parent;
        private readonly List<Item> _items = new List<Item>();
        private readonly Stack<Item> _free = new Stack<Item>();

        public MagnetPetCargo(Transform parent) => _parent = parent;

        /// <summary>아직 바닥에서 펫을 기다리는 수.</summary>
        public int Waiting { get; private set; }

        /// <summary>펫에 매달린 수.</summary>
        public int Held { get; private set; }

        /// <summary>방금 주운 뭉치의 모습을 그 자리에 남긴다.</summary>
        public void Add(Pickup pickup)
        {
            Item item = _free.Count > 0 ? _free.Pop() : Create();
            Transform visual = pickup.Visual;
            item.Filter.sharedMesh = pickup.VisualMesh;
            item.Renderer.sharedMaterial = pickup.VisualMaterial;
            item.State = State.Waiting;
            item.Position = visual.position;
            item.Rotation = visual.rotation;
            item.Scale = visual.lossyScale;
            item.Body.localScale = item.Scale;
            item.Body.SetPositionAndRotation(item.Position, item.Rotation);
            item.Body.gameObject.SetActive(true);
            _items.Add(item);
            Waiting++;
        }

        /// <summary>펫에서 가장 가까운 기다리는 뭉치 자리.</summary>
        public bool TryGetNearest(Vector3 pet, out Vector3 position)
        {
            position = default;
            float best = float.MaxValue;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].State != State.Waiting) continue;
                float sq = (_items[i].Position - pet).sqrMagnitude;
                if (sq >= best) continue;
                best = sq;
                position = _items[i].Position;
            }
            return best < float.MaxValue;
        }

        /// <summary>이 거리 안에서 기다리는 뭉치를 매단다. 반환: 하나라도 매달았나.</summary>
        public bool Grab(Vector3 magnet, float reach)
        {
            bool any = false;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].State != State.Waiting || (_items[i].Position - magnet).sqrMagnitude > reach * reach) continue;
                _items[i].State = State.Held;
                Waiting--;
                Held++;
                any = true;
            }
            return any;
        }

        /// <summary>매달린 것을 주인에게 넘긴다.</summary>
        public void Deliver()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].State != State.Held) continue;
                _items[i].State = State.Delivering;
                _items[i].DeliverFrom = _items[i].Position;
                _items[i].DeliverStart = Time.time;
            }
            Held = 0;
        }

        /// <summary>전부 치운다 (주인이 순간이동).</summary>
        public void Clear()
        {
            for (int i = _items.Count - 1; i >= 0; i--) Release(i);
            Waiting = Held = 0;
        }

        /// <summary>자리를 옮긴다. 매 프레임, 할당 없음.</summary>
        public void Tick(Vector3 magnet, Vector3 owner, float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Item item = _items[i];
                if (item.State == State.Held)
                {
                    float angle = i * GoldenAngle;
                    Vector3 hang = magnet + new Vector3(Mathf.Cos(angle), -0.3f * (i % 3), Mathf.Sin(angle)) * HangRadius;
                    item.Position = Vector3.Lerp(item.Position, hang, 1f - Mathf.Exp(-HangSharpness * dt));
                    item.Body.localScale = Vector3.Lerp(item.Body.localScale, item.Scale * HangScale, 1f - Mathf.Exp(-HangSharpness * dt));
                }
                else if (item.State == State.Delivering)
                {
                    float t = (Time.time - item.DeliverStart) / DeliverSeconds;
                    if (t >= 1f) { Release(i); continue; }
                    item.Position = Vector3.Lerp(item.DeliverFrom, owner, t * t);
                    item.Body.localScale = item.Scale * Mathf.Lerp(HangScale, DeliverScale, t);
                }
                item.Body.SetPositionAndRotation(item.Position, item.Rotation);
            }
        }

        private void Release(int index)
        {
            Item item = _items[index];
            item.Body.gameObject.SetActive(false);
            _items.RemoveAt(index);
            _free.Push(item);
        }

        private Item Create()
        {
            var go = new GameObject("PetCargo", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_parent, false); // 주인과 함께 사라진다
            return new Item { Body = go.transform, Filter = go.GetComponent<MeshFilter>(), Renderer = go.GetComponent<MeshRenderer>() };
        }
    }
}
