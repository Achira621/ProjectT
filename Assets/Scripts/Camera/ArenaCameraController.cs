using UnityEngine;

namespace GridLegacy
{
    /// <summary>
    /// Dynamic 3rd-person chase camera with turn banking, Boost FOV surge,
    /// and slow-motion orbit on Derez.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ArenaCameraController : MonoBehaviour
    {
        [Header("Follow Offset")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 4.2f, -10.5f);
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.4f, 6f);
        [SerializeField] private float positionDamping = 10f;
        [SerializeField] private float rotationDamping = 12f;

        [Header("Dynamic Feel")]
        [SerializeField] private float baseFov = 68f;
        [SerializeField] private float boostFov = 86f;
        [SerializeField] private float fovLerpSpeed = 6f;
        [SerializeField] private float cameraRollAngle = 8f;

        [Header("Derez Orbit")]
        [SerializeField] private float derezOrbitSpeed = 28f;

        private Camera _cam;
        private LightCycleController _target;
        private Vector3 _lastTargetPos;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void SetTarget(LightCycleController target)
        {
            _target = target;
            if (_target != null)
            {
                _lastTargetPos = _target.transform.position;
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            float dt = Time.deltaTime;

            if (!_target.IsAlive)
            {
                // Orbit around the Derez explosion site
                transform.RotateAround(_lastTargetPos, Vector3.up, derezOrbitSpeed * dt);
                transform.LookAt(_lastTargetPos + Vector3.up * 1.2f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, baseFov, fovLerpSpeed * dt);
                return;
            }

            _lastTargetPos = _target.transform.position;

            Vector3 desiredPos = _target.transform.TransformPoint(followOffset);
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-positionDamping * dt));

            Vector3 lookTarget = _target.transform.TransformPoint(lookAtOffset);
            Quaternion targetRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            Quaternion rollRot = Quaternion.Euler(0f, 0f, -_target.NormalizedSteer * cameraRollAngle);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot * rollRot, 1f - Mathf.Exp(-rotationDamping * dt));

            float targetFov = _target.IsBoosting ? boostFov : baseFov;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovLerpSpeed * dt);
        }
    }
}
