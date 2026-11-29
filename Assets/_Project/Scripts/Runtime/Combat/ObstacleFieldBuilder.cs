using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Combat
{
    /// <summary>
    /// 씬의 장애물 BoxCollider(Obstacle 레이어)를 XZ 사각형 목록으로 뽑는다. 씬 로드 때 한 번.
    /// 축 정렬 박스만 정확하다 (회전된 박스는 바운드로 근사되므로 레벨 검증 테스트가 막는다).
    /// 실행: 모두, 로컬.
    /// </summary>
    public static class ObstacleFieldBuilder
    {
        /// <summary>장애물 레이어 이름 (Tags and Layers와 일치).</summary>
        public const string ObstacleLayer = "Obstacle";

        public static ObstacleField Build(Scene scene)
        {
            int layer = LayerMask.NameToLayer(ObstacleLayer);
            if (layer < 0 || !scene.IsValid() || !scene.isLoaded) return ObstacleField.Empty;

            var boxes = new List<Aabb2>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>())
                {
                    if (box.gameObject.layer != layer || !box.enabled || box.isTrigger) continue;
                    Bounds b = box.bounds;
                    boxes.Add(new Aabb2(new float2(b.min.x, b.min.z), new float2(b.max.x, b.max.z)));
                }
            }
            return new ObstacleField(boxes.ToArray());
        }
    }
}
