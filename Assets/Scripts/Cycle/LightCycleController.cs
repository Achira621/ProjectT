using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GridLegacy
{
    /// <summary>
    /// Controls Light Cycle movement with free-angle analog steering, speed/boost/brake,
    /// dynamic chassis banking, and collision/derez handling.
    /// </summary>
    [RequireComponent(typeof(LightRibbonGenerator))]
    public class LightCycleController : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private int teamId = 0;
        [SerializeField] private bool isPlayer = true;
        [SerializeField] private Color neonColor = new Color(0f, 0.94f, 1f);

        [Header("Speed & Boost")]
        [SerializeField] private float baseSpeed = 48f;
        [SerializeField] private float boostSpeed = 72f;
        [SerializeField] private float brakeSpeed = 30f;
        [SerializeField] private float accelerationLerp = 8f;
        [SerializeField] private float maxBoostEnergy = 100f;
        [SerializeField] private float boostDrainPerSec = 32f;
        [SerializeField] private float boostRegenPerSec = 10f;
        [SerializeField] private float grazeRegenPerSec = 45f;

        [Header("Free-Angle Analog Steering")]
        [Tooltip("Base turn rate in degrees/sec at baseSpeed.")]
        [SerializeField] private float baseTurnRateDeg = 135f;
        [Tooltip("Extra turn rate multiplier when braking/power-sliding.")]
        [SerializeField] private float brakeTurnMultiplier = 1.35f;
        [Tooltip("Turn rate multiplier when boosting (wider high-speed arcs).")]
        [SerializeField] private float boostTurnMultiplier = 0.72f;
        [SerializeField] private float inputSmoothing = 12f;

        [Header("Visual Banking")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float maxLeanAngle = 42f;
        [SerializeField] private float leanSmoothing = 10f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.85f;
        [SerializeField] private float grazeRadius = 2.0f;

        [Header("Verticality & Ramps")]
        [SerializeField] private float gravity = 28f;
        [SerializeField] private float groundSnapDistance = 1.6f;

        [Header("References")]
        [SerializeField] private DerezVFXController derezVfx;
        [SerializeField] private LightCycleVisuals cycleVisuals;

        public int CycleId { get; private set; }
        public int TeamId => teamId;
        public bool IsPlayer => isPlayer;
        public Color NeonColor => neonColor;
        public float CurrentSpeed { get; private set; }
        public float BoostEnergy { get; private set; }
        public float MaxBoostEnergy => maxBoostEnergy;
        public bool IsBoosting { get; private set; }
        public bool IsGrazing { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public float NormalizedSteer => _smoothedSteer;

        public event Action<LightCycleController> OnDerezzed;

        private LightRibbonGenerator _ribbonGenerator;
        private LightCycleAI _aiController;
        private float _steerInput;
        private float _smoothedSteer;
        private bool _boostInput;
        private bool _brakeInput;
        private float _currentLean;
        private float _verticalVelocity;
        private bool _isGrounded = true;

        private static int _nextCycleId = 1;

        private void Awake()
        {
            CycleId = _nextCycleId++;
            _ribbonGenerator = GetComponent<LightRibbonGenerator>();
            _aiController = GetComponent<LightCycleAI>();
            if (cycleVisuals == null) cycleVisuals = GetComponent<LightCycleVisuals>();
            if (derezVfx == null) derezVfx = GetComponent<DerezVFXController>();
            BoostEnergy = maxBoostEnergy;
            CurrentSpeed = baseSpeed;
        }

        public void Initialize(int assignedTeamId, bool playerControlled, Color color)
        {
            teamId = assignedTeamId;
            isPlayer = playerControlled;
            neonColor = color;
            IsAlive = true;
            BoostEnergy = maxBoostEnergy;
            CurrentSpeed = baseSpeed;
            _verticalVelocity = 0f;
            _isGrounded = true;

            if (cycleVisuals != null)
            {
                cycleVisuals.BuildOrApplyColor(neonColor);
                if (visualRoot == null) visualRoot = cycleVisuals.VisualRoot;
            }

            if (_aiController != null)
            {
                _aiController.enabled = !isPlayer;
            }

            if (_ribbonGenerator != null)
            {
                _ribbonGenerator.Initialize(this, neonColor);
            }
        }

        private void Update()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (isPlayer)
            {
                ReadPlayerInput();
            }
        }

        private void FixedUpdate()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            float dt = Time.fixedDeltaTime;

            // 1. Smooth analog steering
            _smoothedSteer = Mathf.Lerp(_smoothedSteer, _steerInput, 1f - Mathf.Exp(-inputSmoothing * dt));

            // 2. Speed & Boost energy
            bool canBoost = _boostInput && BoostEnergy > 1f;
            IsBoosting = canBoost;

            float targetSpeed = baseSpeed;
            if (canBoost)
            {
                targetSpeed = boostSpeed;
                BoostEnergy = Mathf.Max(0f, BoostEnergy - boostDrainPerSec * dt);
            }
            else if (_brakeInput)
            {
                targetSpeed = brakeSpeed;
                BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + boostRegenPerSec * dt);
            }
            else
            {
                BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + boostRegenPerSec * dt);
            }

            CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetSpeed, 1f - Mathf.Exp(-accelerationLerp * dt));

            // 3. Free-angle rotation
            float turnMultiplier = 1f;
            if (canBoost) turnMultiplier = boostTurnMultiplier;
            else if (_brakeInput) turnMultiplier = brakeTurnMultiplier;

            float yawDelta = _smoothedSteer * baseTurnRateDeg * turnMultiplier * dt;
            transform.Rotate(0f, yawDelta, 0f, Space.World);

            // 4. Forward movement + Verticality (Ramps & Gap Jumps)
            Vector3 horizontalForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 nextPos = transform.position + horizontalForward * (CurrentSpeed * dt);

            if (Physics.Raycast(nextPos + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 2.5f + groundSnapDistance))
            {
                if (_verticalVelocity <= 0f && nextPos.y - hit.point.y <= groundSnapDistance)
                {
                    nextPos.y = hit.point.y;
                    _verticalVelocity = 0f;
                    _isGrounded = true;

                    // Align pitch smoothly to ramp slope
                    Vector3 slopeForward = Vector3.ProjectOnPlane(horizontalForward, hit.normal).normalized;
                    if (slopeForward.sqrMagnitude > 0.01f)
                    {
                        Quaternion slopeRot = Quaternion.LookRotation(slopeForward, hit.normal);
                        transform.rotation = Quaternion.Slerp(transform.rotation, slopeRot, 1f - Mathf.Exp(-14f * dt));
                    }
                }
                else
                {
                    _isGrounded = false;
                }
            }
            else
            {
                _isGrounded = false;
            }

            if (!_isGrounded)
            {
                _verticalVelocity -= gravity * dt;
                nextPos.y += _verticalVelocity * dt;
                if (nextPos.y <= 0f)
                {
                    nextPos.y = 0f;
                    _verticalVelocity = 0f;
                    _isGrounded = true;
                }
            }

            transform.position = nextPos;

            // 5. Visual chassis lean
            if (visualRoot != null)
            {
                float targetLean = -_smoothedSteer * maxLeanAngle;
                _currentLean = Mathf.Lerp(_currentLean, targetLean, 1f - Mathf.Exp(-leanSmoothing * dt));
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentLean);
            }

            // 6. Ribbon extrusion & collision checks
            if (_ribbonGenerator != null)
            {
                _ribbonGenerator.TickRibbon(transform.position);
            }

            CheckCollisions(dt);
        }

        public void SetAIInputs(float steer, bool boost, bool brake)
        {
            _steerInput = Mathf.Clamp(steer, -1f, 1f);
            _boostInput = boost;
            _brakeInput = brake;
        }

        private void ReadPlayerInput()
        {
            float steer = 0f;
            bool boost = false;
            bool brake = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) steer -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) steer += 1f;
                boost = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.spaceKey.isPressed;
                brake = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
            }
            if (Gamepad.current != null)
            {
                float stickX = Gamepad.current.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.08f) steer = stickX;
                boost |= Gamepad.current.rightTrigger.ReadValue() > 0.25f || Gamepad.current.buttonSouth.isPressed;
                brake |= Gamepad.current.leftTrigger.ReadValue() > 0.25f;
            }
#else
            steer = Input.GetAxis("Horizontal");
            boost = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.Space);
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
#endif

            _steerInput = Mathf.Clamp(steer, -1f, 1f);
            _boostInput = boost;
            _brakeInput = brake;
        }

        private void CheckCollisions(float dt)
        {
            // Arena wall check
            if (GameManager.Instance != null)
            {
                float limit = GameManager.Instance.ArenaHalfSize - collisionRadius;
                Vector3 pos = transform.position;
                if (Mathf.Abs(pos.x) >= limit || Mathf.Abs(pos.z) >= limit)
                {
                    Derez();
                    return;
                }
            }

            // Spatial-hash ribbon collision & graze check
            if (RibbonCollisionManager.Instance != null)
            {
                bool hit = RibbonCollisionManager.Instance.CheckCollision(
                    transform.position,
                    CycleId,
                    collisionRadius,
                    grazeRadius,
                    out bool isGrazing
                );

                IsGrazing = isGrazing;

                if (hit)
                {
                    Derez();
                    return;
                }

                if (isGrazing)
                {
                    BoostEnergy = Mathf.Min(maxBoostEnergy, BoostEnergy + grazeRegenPerSec * dt);
                }
            }
        }

        public void Derez()
        {
            if (!IsAlive) return;
            IsAlive = false;

            if (_ribbonGenerator != null)
            {
                _ribbonGenerator.DissolveAndDestroy();
            }

            if (derezVfx != null)
            {
                derezVfx.TriggerDerez(transform.position, transform.forward * CurrentSpeed, neonColor);
            }

            OnDerezzed?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
