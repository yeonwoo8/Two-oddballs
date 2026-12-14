using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 벽이 부서질 때 튀는 돌조각과 먼지. 파티클 시스템은 미리 만들어 둔 입자를 돌려 쓰므로 따로 풀을 두지 않고 Emit만 한다.
    /// 무엇이 언제 부서졌는지는 이벤트로만 안다.
    /// 실행: 모두, 로컬 (연출용 난수).
    /// </summary>
    public sealed class DestructionFx : MonoBehaviour
    {
        [SerializeField] private WallDamage _walls;
        [SerializeField] private ParticleSystem _stones;
        [SerializeField] private ParticleSystem _dust;

        [Header("벽 겉조각 하나가 떨어질 때")]
        [SerializeField, Min(0)] private int _stonesPerPiece = 9;
        [SerializeField, Min(0)] private int _dustPerPiece = 4;
        [Tooltip("벽 바깥으로 튀는 빠르기 (m/s)")]
        [SerializeField] private Vector2 _outSpeed = new Vector2(2f, 6f);
        [SerializeField] private Vector2 _upSpeed = new Vector2(1f, 4.5f);

        private void OnEnable() => _walls.PieceFell += HandlePieceFell;
        private void OnDisable() => _walls.PieceFell -= HandlePieceFell;

        private void HandlePieceFell(Vector3 center, Vector3 normal)
        {
            var side = new Vector3(normal.z, 0f, -normal.x);
            for (int i = 0; i < _stonesPerPiece; i++)
                Emit(_stones, center + side * Random.Range(-0.45f, 0.45f) + Vector3.up * Random.Range(-0.4f, 0.4f),
                    normal * Range(_outSpeed) + side * Random.Range(-2f, 2f) + Vector3.up * Range(_upSpeed));
            for (int i = 0; i < _dustPerPiece; i++)
                Emit(_dust, center + side * Random.Range(-0.5f, 0.5f) + Vector3.up * Random.Range(-0.5f, 0.2f),
                    normal * Random.Range(0.6f, 2f) + side * Random.Range(-0.8f, 0.8f) + Vector3.up * Random.Range(0.2f, 1f));
        }

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity) =>
            system.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity }, 1);

        private static float Range(Vector2 range) => Random.Range(range.x, range.y);
    }
}
