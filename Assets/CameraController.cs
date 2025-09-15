using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private Mouvement _playerBehavior;

    [Header("Orbit")]
    [SerializeField] private float sens = 200f;
    [SerializeField] private float minPitch = -25f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.3f, 0f);

    [Header("Zoom")]
    [SerializeField] private float distance = 3.5f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float maxDistance = 6f;
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private bool reverseScroll = false;

    [Header("Camera Collision")]
    [SerializeField] private LayerMask collisionMask = ~0;
    [SerializeField] private float probeRadius = 0.25f;
    [SerializeField] private float wallPadding = 0.1f;
    [SerializeField] private float collisionLerp = 12f;

    float axeX, axeY;
    float currentDistance;

    void Start()
    {
        if (_playerBehavior) axeX = _playerBehavior.transform.eulerAngles.y;

        currentDistance = Mathf.Clamp(distance, minDistance, maxDistance);

        if (_camera)
            _camera.transform.localPosition = new Vector3(0f, 0f, -currentDistance);
    }

    void LateUpdate()
    {
        if (!_camera || !_playerBehavior) return;

        transform.position = _playerBehavior.transform.position + pivotOffset;

        bool lmb = Input.GetMouseButton(0);
        bool rmb = Input.GetMouseButton(1);

        if (lmb || rmb)
        {
            axeX += Input.GetAxis("Mouse X") * sens * Time.unscaledDeltaTime;
            axeY -= Input.GetAxis("Mouse Y") * sens * Time.unscaledDeltaTime;
            axeY = Mathf.Clamp(axeY, minPitch, maxPitch);

            var hp = _playerBehavior.GetComponentInParent<Health>();
            bool playerAlive = (hp == null) || (hp.CurrentHP > 0);

            if (rmb && playerAlive)
            {
                var e = _playerBehavior.transform.eulerAngles;
                e.y = axeX;
                _playerBehavior.transform.eulerAngles = e;
            }
        }

        transform.rotation = Quaternion.Euler(axeY, axeX, 0f);

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            float dir = reverseScroll ? -1f : 1f;
            distance -= scroll * zoomSpeed * dir;
        }
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        float desired = distance;
        Vector3 origin = transform.position;
        Vector3 toCam = -transform.forward;
        float maxCheck = desired;

        if (Physics.SphereCast(origin, probeRadius, toCam, out RaycastHit hit, maxCheck, collisionMask, QueryTriggerInteraction.Ignore))
        {
            if (!_playerBehavior.transform.IsChildOf(hit.transform))
            {
                desired = Mathf.Max(minDistance, hit.distance - wallPadding);
            }
        }

        float t = 1f - Mathf.Exp(-collisionLerp * Time.unscaledDeltaTime);
        currentDistance = Mathf.Lerp(currentDistance, desired, t);

        _camera.transform.localPosition = new Vector3(0f, 0f, -currentDistance);
    }
}
