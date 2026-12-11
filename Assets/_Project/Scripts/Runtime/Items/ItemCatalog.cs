using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 아이템 목록. 네트워크로는 이 목록의 번호만 보낸다 (<see cref="Game.Player.SkinCatalog"/>와 같은 방식).
    /// 순서를 바꾸면 번호가 바뀌므로 새 아이템은 뒤에 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Item Catalog", fileName = "ItemCatalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private ItemData[] _items;

        public int Count => _items != null ? _items.Length : 0;

        /// <summary>번호에 맞는 아이템. 범위 밖이면 null.</summary>
        public ItemData Get(int id) => id >= 0 && id < Count ? _items[id] : null;

        /// <summary>아이템의 번호. 목록에 없으면 -1.</summary>
        public int IdOf(ItemData item)
        {
            for (int i = 0; i < Count; i++)
                if (_items[i] == item) return i;
            return -1;
        }
    }
}
