using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터 드롭 테이블. 항목마다 따로 추첨한다 (<see cref="DropRoller"/>): 골드 100% + 보석 30%면 30%는 둘 다 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Drop Table", fileName = "DropTable")]
    public sealed class DropTable : ScriptableObject
    {
        [System.Serializable]
        private struct Row
        {
            public ItemData Item;
            [Range(0f, 1f)] public float Chance;
            [Min(0)] public int Min;
            [Min(0)] public int Max;
        }

        [SerializeField] private Row[] _rows;

        private DropEntry[] _entries;

        /// <summary>추첨용 항목 (카탈로그 번호로 바꾼 것, 처음 한 번 만들어 둔다). 실행: 서버.</summary>
        public DropEntry[] GetEntries(ItemCatalog catalog)
        {
            if (_entries != null) return _entries;
            int rowCount = _rows != null ? _rows.Length : 0;
            _entries = new DropEntry[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                int id = catalog.IdOf(_rows[i].Item);
                if (id < 0) Debug.LogError($"[DropTable] {name}: {_rows[i].Item} 이(가) ItemCatalog에 없음", this);
                // 카탈로그에 없으면 확률 0으로 (추첨 순서는 유지)
                _entries[i] = new DropEntry(id, id < 0 ? 0f : _rows[i].Chance, _rows[i].Min, _rows[i].Max);
            }
            return _entries;
        }

#if UNITY_EDITOR
        private void OnValidate() => _entries = null;
#endif
    }
}
