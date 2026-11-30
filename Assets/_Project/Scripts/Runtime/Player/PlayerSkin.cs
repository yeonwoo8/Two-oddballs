using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어 스킨. 동기화하는 건 <see cref="SkinCatalog"/> 번호 하나뿐이고, 외형은 각자 로컬에서 만든다.
    /// 실행: 번호는 서버가 정함(<see cref="ServerAssign"/>), 외형 생성은 모두.
    /// </summary>
    public sealed class PlayerSkin : NetworkBehaviour
    {
        /// <summary>아직 스킨이 정해지지 않음.</summary>
        public const int Unassigned = -1;

        [SerializeField] private SkinCatalog _catalog;
        [Tooltip("외형 프리팹이 생성될 자리. 이동·회전은 루트를 따라간다.")]
        [SerializeField] private Transform _visualRoot;

        private readonly NetworkVariable<int> _skinIndex = new NetworkVariable<int>(Unassigned);
        private GameObject _visual;
        private int _pendingIndex = Unassigned; // 스폰 전에 받은 번호. NetworkVariable은 스폰 뒤에만 쓸 수 있다

        /// <summary>외형이 새로 만들어짐 (Animator 등을 다시 잡을 때). 실행: 모두, 로컬.</summary>
        public event Action<GameObject> VisualChanged;

        /// <summary>지금 스킨 번호. 서버가 다른 플레이어와 겹치지 않게 고를 때 읽는다.</summary>
        public int SkinIndex => _skinIndex.Value;

        /// <summary>지금 스킨의 에너지 색 (스킨이 아직 없으면 흰색).</summary>
        public Color EnergyColor
        {
            get
            {
                SkinData skin = _catalog.Get(_skinIndex.Value);
                return skin != null ? skin.EnergyColor : Color.white;
            }
        }

        /// <summary>지금 외형 (없으면 null).</summary>
        public GameObject Visual => _visual;

        /// <summary>
        /// 스킨 번호를 정한다. 서버 전용. 스폰 전에 부르면 스폰 순간(<see cref="OnNetworkSpawn"/>)에 적용된다.
        /// </summary>
        public void ServerAssign(int index)
        {
            if (!IsSpawned)
            {
                _pendingIndex = index;
                return;
            }
            if (!IsServer)
            {
                Debug.LogError("[PlayerSkin] 스킨은 서버만 정한다");
                return;
            }
            _skinIndex.Value = index;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && _pendingIndex != Unassigned)
            {
                _skinIndex.Value = _pendingIndex;
                _pendingIndex = Unassigned;
            }

            _skinIndex.OnValueChanged += HandleSkinChanged;
            ApplyVisual(_skinIndex.Value);
        }

        public override void OnNetworkDespawn()
        {
            _skinIndex.OnValueChanged -= HandleSkinChanged;
        }

        private void HandleSkinChanged(int previous, int current) => ApplyVisual(current);

        private void ApplyVisual(int index)
        {
            if (_visual != null) Destroy(_visual);
            _visual = null;

            SkinData skin = _catalog.Get(index);
            if (skin == null || skin.VisualPrefab == null)
            {
                if (index != Unassigned) Debug.LogWarning($"[PlayerSkin] 스킨 {index} 없음 (카탈로그 {_catalog.Count}개)");
                VisualChanged?.Invoke(null);
                return;
            }

            _visual = Instantiate(skin.VisualPrefab, _visualRoot, false);
            VisualChanged?.Invoke(_visual);
        }
    }
}
