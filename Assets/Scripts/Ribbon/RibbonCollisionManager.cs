using System.Collections.Generic;
using UnityEngine;

namespace GridLegacy
{
    public struct RibbonSegment
    {
        public int OwnerCycleId;
        public int SegmentIndex;
        public Vector2 StartXZ;
        public Vector2 EndXZ;
        public int Tier;
    }

    /// <summary>
    /// 2D Spatial-Hash Grid per vertical tier for O(1) ribbon collision & graze queries
    /// with curved free-angle Light Ribbons.
    /// </summary>
    public class RibbonCollisionManager : MonoBehaviour
    {
        public static RibbonCollisionManager Instance { get; private set; }

        [SerializeField] private float cellSize = 8f;
        [SerializeField] private float tierHeight = 6f;
        [Tooltip("Number of most-recent segments ignored for self-collision so tight turns don't self-clip.")]
        [SerializeField] private int selfGraceSegments = 5;

        private readonly Dictionary<long, List<RibbonSegment>> _spatialGrid = new Dictionary<long, List<RibbonSegment>>();
        private readonly Dictionary<int, int> _latestSegmentByCycle = new Dictionary<int, int>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public int GetTier(float yPos) => Mathf.RoundToInt(yPos / tierHeight);

        public void RegisterSegment(int cycleId, int segmentIndex, Vector3 start, Vector3 end)
        {
            int tier = GetTier((start.y + end.y) * 0.5f);
            Vector2 p0 = new Vector2(start.x, start.z);
            Vector2 p1 = new Vector2(end.x, end.z);

            var seg = new RibbonSegment
            {
                OwnerCycleId = cycleId,
                SegmentIndex = segmentIndex,
                StartXZ = p0,
                EndXZ = p1,
                Tier = tier
            };

            _latestSegmentByCycle[cycleId] = segmentIndex;

            int minX = Mathf.FloorToInt(Mathf.Min(p0.x, p1.x) / cellSize);
            int maxX = Mathf.FloorToInt(Mathf.Max(p0.x, p1.x) / cellSize);
            int minZ = Mathf.FloorToInt(Mathf.Min(p0.y, p1.y) / cellSize);
            int maxZ = Mathf.FloorToInt(Mathf.Max(p0.y, p1.y) / cellSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    long key = PackKey(x, z, tier);
                    if (!_spatialGrid.TryGetValue(key, out var list))
                    {
                        list = new List<RibbonSegment>(8);
                        _spatialGrid[key] = list;
                    }
                    list.Add(seg);
                }
            }
        }

        public void RemoveCycleSegments(int cycleId)
        {
            _latestSegmentByCycle.Remove(cycleId);
            foreach (var kvp in _spatialGrid)
            {
                kvp.Value.RemoveAll(s => s.OwnerCycleId == cycleId);
            }
        }

        public bool CheckCollision(Vector3 position, int queryingCycleId, float hitRadius, float grazeRadius, out bool isGrazing)
        {
            isGrazing = false;
            int tier = GetTier(position.y);
            Vector2 p = new Vector2(position.x, position.z);
            int cx = Mathf.FloorToInt(p.x / cellSize);
            int cz = Mathf.FloorToInt(p.y / cellSize);

            float hitSq = hitRadius * hitRadius;
            float grazeSq = grazeRadius * grazeRadius;
            int latestSelf = _latestSegmentByCycle.TryGetValue(queryingCycleId, out int idx) ? idx : -1;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    long key = PackKey(cx + dx, cz + dz, tier);
                    if (!_spatialGrid.TryGetValue(key, out var list)) continue;

                    for (int i = 0; i < list.Count; i++)
                    {
                        RibbonSegment seg = list[i];

                        // Ignore the cycle's own most-recent tail segments
                        if (seg.OwnerCycleId == queryingCycleId && (latestSelf - seg.SegmentIndex) <= selfGraceSegments)
                        {
                            continue;
                        }

                        float distSq = DistancePointToSegmentSq(p, seg.StartXZ, seg.EndXZ);
                        if (distSq <= hitSq)
                        {
                            return true;
                        }

                        if (seg.OwnerCycleId != queryingCycleId && distSq <= grazeSq)
                        {
                            isGrazing = true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Fast raycast probe against spatial-hash ribbon segments for AI steering avoidance.
        /// </summary>
        public bool RaycastRibbons(Vector3 origin, Vector3 direction, float maxDistance, int queryingCycleId, out float hitDistance)
        {
            hitDistance = maxDistance;
            int steps = Mathf.CeilToInt(maxDistance / (cellSize * 0.5f));
            float stepLen = maxDistance / steps;

            for (int s = 1; s <= steps; s++)
            {
                Vector3 sample = origin + direction * (s * stepLen);
                if (CheckCollision(sample, queryingCycleId, 1.1f, 0f, out _))
                {
                    hitDistance = s * stepLen;
                    return true;
                }
            }

            return false;
        }

        private static float DistancePointToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return (p - a).sqrMagnitude;

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + t * ab;
            return (p - proj).sqrMagnitude;
        }

        private static long PackKey(int x, int z, int tier)
        {
            unchecked
            {
                long lx = (x + 32768) & 0xFFFF;
                long lz = (z + 32768) & 0xFFFF;
                long lt = (tier + 128) & 0xFF;
                return (lt << 32) | (lx << 16) | lz;
            }
        }
    }
}
