using UnityEngine;

namespace SubwayRunner
{
    public enum ObstacleType
    {
        FullBlock,
        LowHurdle,
        HighBarrier
    }

    [RequireComponent(typeof(Collider))]
    public class RunnerObstacle : MonoBehaviour
    {
        [SerializeField] private ObstacleType obstacleType = ObstacleType.FullBlock;

        public ObstacleType Type => obstacleType;

        public void SetType(ObstacleType type)
        {
            obstacleType = type;
        }
    }
}
