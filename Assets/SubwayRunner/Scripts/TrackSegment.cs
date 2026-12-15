using System.Collections.Generic;
using UnityEngine;

namespace SubwayRunner
{
    public class TrackSegment : MonoBehaviour
    {
        [SerializeField] private float length = 30f;

        private readonly List<GameObject> spawnedObstacles = new List<GameObject>();
        private readonly List<GameObject> spawnedCoins = new List<GameObject>();

        public float Length => length;
        public float StartZ => transform.position.z;
        public float EndZ => transform.position.z + length;

        public void RegisterObstacle(GameObject obstacle)
        {
            if (obstacle != null)
            {
                spawnedObstacles.Add(obstacle);
            }
        }

        public void RegisterCoin(GameObject coin)
        {
            if (coin != null)
            {
                spawnedCoins.Add(coin);
            }
        }

        public void ClearItems()
        {
            for (int i = 0; i < spawnedObstacles.Count; i++)
            {
                if (spawnedObstacles[i] != null)
                {
                    Destroy(spawnedObstacles[i]);
                }
            }
            spawnedObstacles.Clear();

            for (int i = 0; i < spawnedCoins.Count; i++)
            {
                if (spawnedCoins[i] != null)
                {
                    Destroy(spawnedCoins[i]);
                }
            }
            spawnedCoins.Clear();
        }

        private void OnDestroy()
        {
            ClearItems();
        }
    }
}
