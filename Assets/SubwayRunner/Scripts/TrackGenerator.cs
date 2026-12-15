using System.Collections.Generic;
using UnityEngine;

namespace SubwayRunner
{
    public class TrackGenerator : MonoBehaviour
    {
        private enum LaneSlot
        {
            Free,
            FullBlock,
            LowHurdle,
            HighBarrier
        }

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private TrackSegment segmentPrefab;
        [SerializeField] private GameObject fullBlockPrefab;
        [SerializeField] private GameObject lowHurdlePrefab;
        [SerializeField] private GameObject highBarrierPrefab;
        [SerializeField] private GameObject coinPrefab;

        [Header("Track Settings")]
        [SerializeField] private int activeSegmentCount = 6;
        [SerializeField] private int safeStartSegments = 2;
        [SerializeField] private float recycleOffset = 15f;
        [SerializeField] private float laneDistance = 2.5f;

        [Header("Obstacle & Coin Spacing")]
        [SerializeField] private float minObstacleSpacing = 12f;
        [SerializeField] private float maxObstacleSpacing = 15f;
        [SerializeField] private float segmentEdgeMargin = 4f;
        [SerializeField] private float coinHeight = 1f;
        [SerializeField] private float coinLineSpacing = 1.5f;
        [SerializeField] private float coinArcHeight = 2.2f;
        [SerializeField] private float coinArcSpan = 5f;

        private readonly Queue<TrackSegment> activeSegments = new Queue<TrackSegment>();
        private float nextSpawnZ;
        private int spawnedSegmentIndex;

        private void Awake()
        {
            if (player == null)
            {
                RunnerPlayerController playerController = FindFirstObjectByType<RunnerPlayerController>();
                if (playerController != null)
                {
                    player = playerController.transform;
                }
            }
        }

        private void Start()
        {
            ResetTrack();
        }

        private void Update()
        {
            if (player == null || activeSegments.Count == 0) return;

            TrackSegment oldestSegment = activeSegments.Peek();
            if (player.position.z > oldestSegment.EndZ + recycleOffset)
            {
                activeSegments.Dequeue();
                oldestSegment.ClearItems();
                Destroy(oldestSegment.gameObject);

                SpawnNextSegment();
            }
        }

        public void ResetTrack()
        {
            while (activeSegments.Count > 0)
            {
                TrackSegment segment = activeSegments.Dequeue();
                if (segment != null)
                {
                    segment.ClearItems();
                    Destroy(segment.gameObject);
                }
            }

            nextSpawnZ = 0f;
            spawnedSegmentIndex = 0;

            if (segmentPrefab == null) return;

            for (int i = 0; i < activeSegmentCount; i++)
            {
                SpawnNextSegment();
            }
        }

        private void SpawnNextSegment()
        {
            if (segmentPrefab == null) return;

            TrackSegment segment = Instantiate(
                segmentPrefab,
                new Vector3(0f, 0f, nextSpawnZ),
                Quaternion.identity,
                transform
            );

            activeSegments.Enqueue(segment);

            if (spawnedSegmentIndex >= safeStartSegments)
            {
                PopulateSegment(segment);
            }

            nextSpawnZ += segment.Length;
            spawnedSegmentIndex++;
        }

        private void PopulateSegment(TrackSegment segment)
        {
            float currentZ = segment.StartZ + segmentEdgeMargin;
            float maxZ = segment.EndZ - segmentEdgeMargin;

            while (currentZ <= maxZ)
            {
                SpawnObstacleRow(segment, currentZ);
                currentZ += Random.Range(minObstacleSpacing, maxObstacleSpacing);
            }
        }

        private void SpawnObstacleRow(TrackSegment segment, float rowZ)
        {
            LaneSlot[] lanes = new LaneSlot[3];
            int guaranteedPassableLane = Random.Range(0, 3);

            // Guarantee at least one passable lane (Free most of the time, or LowHurdle/HighBarrier)
            float passableRoll = Random.value;
            if (passableRoll < 0.7f)
            {
                lanes[guaranteedPassableLane] = LaneSlot.Free;
            }
            else if (passableRoll < 0.85f)
            {
                lanes[guaranteedPassableLane] = LaneSlot.LowHurdle;
            }
            else
            {
                lanes[guaranteedPassableLane] = LaneSlot.HighBarrier;
            }

            for (int i = 0; i < 3; i++)
            {
                if (i == guaranteedPassableLane) continue;

                float roll = Random.value;
                if (roll < 0.30f)
                {
                    lanes[i] = LaneSlot.Free;
                }
                else if (roll < 0.65f)
                {
                    lanes[i] = LaneSlot.FullBlock;
                }
                else if (roll < 0.85f)
                {
                    lanes[i] = LaneSlot.LowHurdle;
                }
                else
                {
                    lanes[i] = LaneSlot.HighBarrier;
                }
            }

            int freeLaneForCoins = -1;
            int hurdleLaneForCoins = -1;

            for (int laneIndex = 0; laneIndex < 3; laneIndex++)
            {
                float laneX = (laneIndex - 1) * laneDistance;
                LaneSlot slot = lanes[laneIndex];

                if (slot == LaneSlot.Free)
                {
                    if (freeLaneForCoins == -1 || Random.value < 0.5f)
                    {
                        freeLaneForCoins = laneIndex;
                    }
                    continue;
                }

                if (slot == LaneSlot.LowHurdle && hurdleLaneForCoins == -1)
                {
                    hurdleLaneForCoins = laneIndex;
                }

                GameObject prefab = GetPrefabForSlot(slot);
                if (prefab != null)
                {
                    Vector3 spawnPos = new Vector3(laneX, 0f, rowZ);
                    GameObject obstacle = Instantiate(prefab, spawnPos, Quaternion.identity, segment.transform);
                    segment.RegisterObstacle(obstacle);
                }
            }

            if (coinPrefab == null) return;

            if (hurdleLaneForCoins != -1 && Random.value < 0.65f)
            {
                float laneX = (hurdleLaneForCoins - 1) * laneDistance;
                SpawnCoinArc(segment, laneX, rowZ);
            }
            else if (freeLaneForCoins != -1 && Random.value < 0.7f)
            {
                float laneX = (freeLaneForCoins - 1) * laneDistance;
                SpawnCoinLine(segment, laneX, rowZ);
            }
        }

        private GameObject GetPrefabForSlot(LaneSlot slot)
        {
            switch (slot)
            {
                case LaneSlot.FullBlock:
                    return fullBlockPrefab;
                case LaneSlot.LowHurdle:
                    return lowHurdlePrefab;
                case LaneSlot.HighBarrier:
                    return highBarrierPrefab;
                default:
                    return null;
            }
        }

        private void SpawnCoinLine(TrackSegment segment, float laneX, float centerZ)
        {
            int coinCount = Random.Range(3, 6);
            float startZ = centerZ - (coinCount - 1) * 0.5f * coinLineSpacing;

            for (int i = 0; i < coinCount; i++)
            {
                float z = startZ + i * coinLineSpacing;
                Vector3 pos = new Vector3(laneX, coinHeight, z);
                GameObject coin = Instantiate(coinPrefab, pos, Quaternion.identity, segment.transform);
                segment.RegisterCoin(coin);
            }
        }

        private void SpawnCoinArc(TrackSegment segment, float laneX, float centerZ)
        {
            int coinCount = Random.Range(3, 6);
            float halfSpan = coinArcSpan * 0.5f;

            for (int i = 0; i < coinCount; i++)
            {
                float t = coinCount > 1 ? (float)i / (coinCount - 1) : 0.5f;
                float z = Mathf.Lerp(centerZ - halfSpan, centerZ + halfSpan, t);
                float y = coinHeight + Mathf.Sin(t * Mathf.PI) * coinArcHeight;

                Vector3 pos = new Vector3(laneX, y, z);
                GameObject coin = Instantiate(coinPrefab, pos, Quaternion.identity, segment.transform);
                segment.RegisterCoin(coin);
            }
        }
    }
}
