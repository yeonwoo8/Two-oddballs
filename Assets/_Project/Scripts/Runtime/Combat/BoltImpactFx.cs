using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 탄이 몬스터에 맞은 자리의 작은 파편. 파티클 시스템 하나에 <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams, int)"/>로
    /// 위치를 바꿔 뿌린다 → 명중마다 오브젝트를 만들지 않아 풀링도 필요 없다. 헤드샷은 더 많이, 빨갛게.
    /// 실행: 각자 로컬 (이 화면 시뮬레이션의 명중, <see cref="BoltRequests.HitSimulated"/>).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class BoltImpactFx : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _count = 6;
        [SerializeField, Min(1)] private int _headshotCount = 14;
        [SerializeField] private Color _color = new Color(1f, 0.95f, 0.8f, 1f);
        [SerializeField] private Color _headshotColor = new Color(1f, 0.3f, 0.25f, 1f);

        [Tooltip("앞 갑옷에 튕길 때 더 뿌리는 파편")]
        [SerializeField, Min(1)] private int _deflectCount = 10;
        [SerializeField] private Color _deflectColor = new Color(0.55f, 0.75f, 1f, 1f);

        private ParticleSystem _particles;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            BoltRequests.HitSimulated += HandleHit;
            Enemy.LocalDeflected += HandleDeflected;
        }

        private void OnDestroy()
        {
            BoltRequests.HitSimulated -= HandleHit;
            Enemy.LocalDeflected -= HandleDeflected;
        }

        private void HandleHit(BoltHit hit) =>
            Emit(hit.Point, hit.Headshot ? _headshotColor : _color, hit.Headshot ? _headshotCount : _count);

        private void HandleDeflected(Vector3 point) => Emit(point, _deflectColor, _deflectCount);

        private void Emit(Vector3 point, Color color, int count)
        {
            var emit = new ParticleSystem.EmitParams { position = point, startColor = color, applyShapeToPosition = true };
            _particles.Emit(emit, count);
        }
    }
}
