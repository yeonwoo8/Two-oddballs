using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 고를 수 있는 스킨 목록. 순서 = 접속 순서대로 주는 순서 (0번이 첫 플레이어).
    /// 네트워크로는 이 목록의 번호만 보낸다.
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Skin Catalog", fileName = "SkinCatalog")]
    public sealed class SkinCatalog : ScriptableObject
    {
        [SerializeField] private SkinData[] _skins;

        public int Count => _skins != null ? _skins.Length : 0;

        /// <summary>번호에 맞는 스킨. 범위 밖이면 null.</summary>
        public SkinData Get(int index) => index >= 0 && index < Count ? _skins[index] : null;
    }
}
