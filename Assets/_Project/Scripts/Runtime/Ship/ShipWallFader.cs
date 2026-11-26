using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 내부에서 카메라 쪽 벽·기둥을 숨긴다 (판정은 <see cref="WallOcclusion"/>).
    /// 숨길 때 렌더러를 끄지 않고 그림자만 그리게 바꾼다: 바닥의 벽 그림자는 남고, 머티리얼이 그대로라 SRP Batcher도 깨지지 않는다.
    /// 콜라이더는 건드리지 않으므로 숨긴 벽도 그대로 막는다.
    /// 실행: 각자 로컬 (표시만 바꾸므로 동기화하지 않음).
    /// </summary>
    public sealed class ShipWallFader : MonoBehaviour
    {
        [Tooltip("방 중심. 비우면 이 오브젝트.")]
        [SerializeField] private Transform _center;
        [Tooltip("숨길 수 있는 벽·기둥 조각.")]
        [SerializeField] private Renderer[] _pieces;
        [Tooltip("카메라 쪽 방향과의 cos 값이 이보다 크면 숨긴다. 0.5 = 좌우 60°.")]
        [SerializeField, Range(-1f, 1f)] private float _minDot = 0.5f;

        private Transform _camera;
        private float2 _lastCameraForward = new float2(float.NaN, float.NaN);
        private float2[] _pieceOffsets;

        private void Awake()
        {
            if (_center == null) _center = transform;

            // 벽은 움직이지 않으므로 중심→조각 방향을 한 번만 계산한다
            _pieceOffsets = new float2[_pieces.Length];
            Vector3 c = _center.position;
            for (int i = 0; i < _pieces.Length; i++)
            {
                Vector3 p = _pieces[i].bounds.center;
                _pieceOffsets[i] = new float2(p.x - c.x, p.z - c.z);
            }
        }

        private void LateUpdate()
        {
            // Cinemachine이 카메라를 옮긴 뒤에 본다. 메인 카메라는 씬 전환으로 바뀔 수 있어 없을 때만 다시 찾는다
            if (_camera == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _camera = main.transform;
            }

            Vector3 f = _camera.forward;
            float2 forward = new float2(f.x, f.z);
            // 쿼터뷰 카메라는 yaw가 거의 바뀌지 않는다: 방향이 같으면 다시 계산하지 않는다
            if (math.all(math.abs(forward - _lastCameraForward) < 1e-3f)) return;
            _lastCameraForward = forward;

            for (int i = 0; i < _pieces.Length; i++)
            {
                bool hide = WallOcclusion.ShouldHide(_pieceOffsets[i], forward, _minDot);
                _pieces[i].shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}
