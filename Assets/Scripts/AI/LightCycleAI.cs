using UnityEngine;

namespace GridLegacy
{
    public enum AIDifficulty
    {
        Recruit,
        Sentry,
        CluElite
    }

    /// <summary>
    /// Analog-steering AI for Light Cycles using multi-ray whisker avoidance
    /// against Light Ribbons and Arena walls, plus tactical boost & pursuit.
    /// </summary>
    [RequireComponent(typeof(LightCycleController))]
    public class LightCycleAI : MonoBehaviour
    {
        [SerializeField] private AIDifficulty difficulty = AIDifficulty.Sentry;
        [SerializeField] private float lookaheadDistance = 32f;
        [SerializeField] private float sideWhiskerAngle = 42f;
        [SerializeField] private float wallAvoidMargin = 22f;

        private LightCycleController _cycle;
        private float _wanderSeed;

        private void Awake()
        {
            _cycle = GetComponent<LightCycleController>();
            _wanderSeed = Random.Range(0f, 100f);
        }

        private void FixedUpdate()
        {
            if (_cycle == null || !_cycle.IsAlive || _cycle.IsPlayer) return;

            float steer = 0f;
            bool boost = false;
            bool brake = false;

            Vector3 pos = transform.position;
            Vector3 fwd = transform.forward;
            Vector3 leftDir = Quaternion.Euler(0f, -sideWhiskerAngle, 0f) * fwd;
            Vector3 rightDir = Quaternion.Euler(0f, sideWhiskerAngle, 0f) * fwd;

            float forwardClear = ProbeClearance(pos, fwd, lookaheadDistance);
            float leftClear = ProbeClearance(pos, leftDir, lookaheadDistance * 0.85f);
            float rightClear = ProbeClearance(pos, rightDir, lookaheadDistance * 0.85f);

            // Urgency based on forward clearance
            float forwardRatio = forwardClear / lookaheadDistance;
            if (forwardRatio < 0.75f)
            {
                // Steer toward whichever side has more open space
                float diff = rightClear - leftClear;
                if (Mathf.Abs(diff) < 1.5f)
                {
                    diff = (Mathf.PerlinNoise(Time.time * 0.5f, _wanderSeed) > 0.5f) ? 1f : -1f;
                }
                steer = Mathf.Sign(diff) * Mathf.Lerp(1f, 0.35f, forwardRatio);

                if (forwardRatio < 0.32f && difficulty != AIDifficulty.Recruit)
                {
                    brake = true;
                }
            }
            else
            {
                // Gentle organic weaving + boost on open straightaways
                float noise = (Mathf.PerlinNoise(Time.time * 0.65f, _wanderSeed) - 0.5f) * 0.7f;
                steer = noise;

                if (difficulty == AIDifficulty.CluElite && _cycle.BoostEnergy > 45f && forwardRatio > 0.9f)
                {
                    boost = true;
                }
                else if (difficulty == AIDifficulty.Sentry && _cycle.BoostEnergy > 70f && forwardRatio > 0.95f)
                {
                    boost = true;
                }
            }

            _cycle.SetAIInputs(steer, boost, brake);
        }

        private float ProbeClearance(Vector3 origin, Vector3 dir, float maxDist)
        {
            float clearance = maxDist;

            // Check arena containment walls
            if (GameManager.Instance != null)
            {
                float limit = GameManager.Instance.ArenaHalfSize - wallAvoidMargin * 0.25f;
                for (float d = 4f; d <= maxDist; d += 4f)
                {
                    Vector3 sample = origin + dir * d;
                    if (Mathf.Abs(sample.x) >= limit || Mathf.Abs(sample.z) >= limit)
                    {
                        clearance = Mathf.Min(clearance, d);
                        break;
                    }
                }
            }

            // Check ribbon segments
            if (RibbonCollisionManager.Instance != null)
            {
                if (RibbonCollisionManager.Instance.RaycastRibbons(origin, dir, clearance, _cycle.CycleId, out float hitDist))
                {
                    clearance = Mathf.Min(clearance, hitDist);
                }
            }

            return clearance;
        }
    }
}
