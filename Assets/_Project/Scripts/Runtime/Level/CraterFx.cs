using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 땅이 파일 때 튀는 흙덩이와 먼지. 파티클 시스템이 입자를 돌려 쓰므로 따로 풀을 두지 않고 Emit만 한다.
    /// 실행: 모두, 로컬 (연출용 난수).
    /// </summary>
    public sealed class CraterFx : MonoBehaviour
    {
        [SerializeField] private CraterSync _craters;
        [SerializeField] private ParticleSystem _clods;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField, Min(0)] private int _clodCount = 45;
        [SerializeField, Min(0)] private int _dustCount = 22;
        [Tooltip("흙덩이가 바깥으로·위로 튀는 빠르기 (m/s)")]
        [SerializeField] private Vector2 _outSpeed = new Vector2(1.5f, 6f);
        [SerializeField] private Vector2 _upSpeed = new Vector2(4f, 9f);

        private void OnEnable() => _craters.JustDug += HandleDug;
        private void OnDisable() => _craters.JustDug -= HandleDug;

        private void HandleDug(Crater crater)
        {
            for (int i = 0; i < _clodCount; i++)
            {
                Vector3 outward = Outward();
                Emit(_clods, crater, outward * (crater.Radius * 0.7f * Random.value), 0.1f,
                    outward * Random.Range(_outSpeed.x, _outSpeed.y) + Vector3.up * Random.Range(_upSpeed.x, _upSpeed.y));
            }
            for (int i = 0; i < _dustCount; i++)
            {
                Vector3 outward = Outward();
                Emit(_dust, crater, outward * (crater.Radius * Random.Range(0.3f, 1f)), 0.3f, outward * Random.Range(1f, 3f) + Vector3.up * Random.Range(0.3f, 1.2f));
            }
        }

        private static Vector3 Outward()
        {
            float angle = Random.value * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private static void Emit(ParticleSystem system, in Crater crater, Vector3 offset, float height, Vector3 velocity) =>
            system.Emit(new ParticleSystem.EmitParams
            {
                position = PlanetGround.PointAbove(crater.Center + new Unity.Mathematics.float2(offset.x, offset.z), height),
                velocity = velocity,
            }, 1);
    }
}
