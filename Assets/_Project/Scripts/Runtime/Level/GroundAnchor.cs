using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// "이 물건은 땅에 붙어 있어야 한다"는 표식 + 붙는 방법 (기울임·파묻힘·기준점).
    /// 지형을 바꾸면 에디터의 Tools > Planet > Rebuild Ground가 표식 붙은 물건을 전부 다시 맞추고,
    /// 씬 테스트가 맞춰지지 않은 물건을 잡는다. 게임 중에는 아무 일도 하지 않는다 (Update 없음).
    /// 실행: 에디터 (배치할 때). 판정은 XZ 평면이라 높이만 바꾸는 건 판정에 영향이 없다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GroundAnchor : MonoBehaviour
    {
        /// <summary>맞출 때 회전을 어떻게 할지.</summary>
        public enum Tilt
        {
            /// <summary>회전은 건드리지 않는다 (아트가 일부러 기울여 둔 소품, 이미 세워 둔 판정 물체)</summary>
            Keep,
            /// <summary>Y 회전만 남기고 똑바로 세운다</summary>
            Upright,
            /// <summary>Y 회전은 두고 땅 경사에 맞춰 기울인다 (풀·덤불 같은 장식)</summary>
            FollowSlope,
        }

        [Tooltip("Keep: 회전 그대로 / Upright: 똑바로 / FollowSlope: 경사에 맞춰 (장식만). 판정·상호작용 물체는 기울이지 않는다.")]
        [SerializeField] private Tilt _tilt = Tilt.Keep;
        [Tooltip("모델 밑바닥을 땅보다 이만큼 아래에 둔다 (m)")]
        [SerializeField, Min(0f)] private float _sink = 0.1f;
        [Tooltip("켜면 모델 밑바닥, 끄면 피벗을 땅에 맞춘다. 모델이 원래 땅 아래로 길게 생겼으면 끈다.")]
        [SerializeField] private bool _useModelBottom = true;
        [Tooltip("켜면 덮는 땅 중 가장 낮은 곳에 맞춘다 (밑에 틈이 없어야 하는 큰 장애물: 틈이 보이고 몬스터 길이 그 밑으로 난다). 끄면 평균.")]
        [SerializeField] private bool _noGapUnderneath;

        private const int FootprintSamples = 5;

        /// <summary>땅에 맞춘다: (설정대로) 회전을 정하고, 기준점을 덮는 땅 평균(또는 가장 낮은) 높이 − 파묻힘에 놓는다. 여러 번 해도 같다.</summary>
        public void Snap(in PlanetSurface surface)
        {
            Transform t = transform;
            Vector3 p = t.position;
            if (_tilt != Tilt.Keep)
            {
                // 지금 기울기를 정확히 되돌린 회전 (오일러 Y를 읽으면 기울어진 물건은 매번 조금씩 돌아간다)
                Quaternion yaw = Quaternion.FromToRotation(t.up, Vector3.up) * t.rotation;
                t.rotation = _tilt == Tilt.FollowSlope
                    ? Quaternion.FromToRotation(Vector3.up, (Vector3)surface.NormalAt(new float2(p.x, p.z))) * yaw
                    : yaw;
            }

            Bounds bounds = ModelBounds(out bool hasModel);
            var min = new float2(bounds.min.x, bounds.min.z);
            var max = new float2(bounds.max.x, bounds.max.z);
            float rest = _noGapUnderneath
                ? surface.LowestHeight(min, max, FootprintSamples)
                : surface.RestHeight(min, max, FootprintSamples);
            float reference = _useModelBottom && hasModel ? bounds.min.y : p.y;
            t.position = p + Vector3.up * (rest - _sink - reference);
        }

        // 메시 렌더러만 (파티클·라인·UI는 크기가 들쭉날쭉해 밑바닥 기준으로 못 쓴다). 없으면 피벗 한 점
        private Bounds ModelBounds(out bool found)
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            found = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (found) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                found = true;
            }
            return bounds;
        }
    }
}
