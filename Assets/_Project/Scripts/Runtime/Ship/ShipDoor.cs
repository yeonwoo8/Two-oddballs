using System.Collections.Generic;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 문. 클릭한 플레이어를 서버가 검증한 뒤 현재 행성의 빈 착륙 지점으로 보낸다.
    /// 착륙 지점은 서버의 활성 씬(= 현재 행성)에서 찾는다. 행성이 바뀌어도 문은 그대로 쓴다.
    /// 실행: 판정은 서버, 문 열림 연출은 모두.
    /// </summary>
    public sealed class ShipDoor : NetworkBehaviour, IInteractable
    {
        private const float OccupiedRadius = 1f;

        [SerializeField] private InteractionSettings _settings;
        [Tooltip("거리 검증 기준점 (문틀)")]
        [SerializeField] private Transform _doorPoint;
        [SerializeField] private ShipDoorSlide _doorVisual;
        [Tooltip("열린 뒤 다시 닫힐 때까지 (초)")]
        [SerializeField, Min(0f)] private float _openHoldSeconds = 1.2f;

        /// <summary>거리 검증 기준점 (테스트 봇이 문 앞으로 갈 때도 쓴다).</summary>
        public Transform DoorPoint => _doorPoint;

        private readonly List<float3> _pointPositions = new List<float3>();
        private readonly List<float3> _occupants = new List<float3>();

        // 서버
        public void ServerInteract(PlayerAvatar player)
        {
            if (!IsServer) return;

            PlayerLocation location = player.Location;
            ExitRequestResult result = ExitRequestRules.Validate(
                location.Place, player.transform.position, _doorPoint.position, _settings.InteractRange, player.Health.IsDead,
                PlanetTravel.Current != null && PlanetTravel.Current.IsDoorLocked);
            if (result != ExitRequestResult.Ok)
            {
                Debug.Log($"[ShipDoor] client {player.OwnerClientId} 나가기 거부: {result}");
                return;
            }

            LandingPoint point = PickLandingPoint();
            if (point == null)
            {
                Debug.LogError($"[ShipDoor] 활성 씬 '{SceneManager.GetActiveScene().name}'에 LandingPoint가 없음");
                return;
            }

            location.ServerMoveTo(point.transform.position, point.transform.rotation, PlayerPlace.OnPlanet);
            PlayOpenRpc();
            Debug.Log($"[ShipDoor] client {player.OwnerClientId} → {point.name}");
        }

        // 서버: 행성 착륙 지점 중 비어 있는 곳 (드문 이벤트라 목록 생성 허용)
        private LandingPoint PickLandingPoint()
        {
            var points = new List<LandingPoint>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                points.AddRange(root.GetComponentsInChildren<LandingPoint>());

            _pointPositions.Clear();
            foreach (LandingPoint p in points) _pointPositions.Add(p.transform.position);

            _occupants.Clear();
            foreach (NetworkClient c in NetworkManager.ConnectedClientsList)
                if (c.PlayerObject != null) _occupants.Add(c.PlayerObject.transform.position);

            int index = SpawnPointPicker.PickIndex(_pointPositions, _occupants, OccupiedRadius);
            return index >= 0 ? points[index] : null;
        }

        // 모두: 연출만
        [Rpc(SendTo.Everyone)]
        private void PlayOpenRpc()
        {
            if (_doorVisual == null) return;
            _doorVisual.SetOpen(true);
            CancelInvoke(nameof(CloseDoor));
            Invoke(nameof(CloseDoor), _openHoldSeconds);
        }

        private void CloseDoor() => _doorVisual.SetOpen(false);
    }
}
