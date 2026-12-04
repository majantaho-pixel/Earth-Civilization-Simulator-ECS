using UnityEngine;

namespace ECS.CameraSystem
{
    /// <summary>
    /// Orbit, pan and cursor-directed zoom for a spherical world.
    /// Mouse: left drag orbit, right/middle drag pan, wheel zoom.
    /// Touch: one-finger orbit, two-finger pinch zoom and centroid pan.
    /// Double-click/tap on a collider to focus it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlanetaryCameraController : MonoBehaviour
    {
        [SerializeField] private Camera controlledCamera;
        [SerializeField] private Transform orbitTarget;
        [SerializeField, Min(0.1f)] private float orbitSensitivity = 0.22f;
        [SerializeField, Min(0.1f)] private float panSensitivity = 0.8f;
        [SerializeField, Min(0.1f)] private float zoomSensitivity = 0.12f;
        [SerializeField, Min(0.1f)] private float minDistance = 2.5f;
        [SerializeField, Min(1f)] private float maxDistance = 6000f;
        [SerializeField, Min(0.1f)] private float smoothTime = 0.08f;
        [SerializeField] private LayerMask focusMask = ~0;

        private float yaw;
        private float pitch = 25f;
        private float distance = 300f;
        private float zoomVelocity;
        private Vector3 targetVelocity;
        private Vector3 desiredTarget;
        private float desiredDistance;
        private Vector2 lastPointer;
        private float lastTapTime = -10f;
        private Vector2 lastPinchCentroid;
        private float lastPinchDistance;

        private void Awake()
        {
            if (controlledCamera == null) controlledCamera = GetComponent<Camera>();
            if (controlledCamera == null) controlledCamera = Camera.main;
            if (controlledCamera == null)
            {
                Debug.LogError("PlanetaryCameraController requires a Camera.", this);
                enabled = false;
                return;
            }

            desiredTarget = orbitTarget != null ? orbitTarget.position : Vector3.zero;
            Vector3 offset = controlledCamera.transform.position - desiredTarget;
            distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
            desiredDistance = distance;
            if (offset.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(-offset.normalized, Vector3.up);
                Vector3 euler = look.eulerAngles;
                pitch = NormalizeAngle(euler.x);
                yaw = euler.y;
            }
        }

        private void LateUpdate()
        {
            ReadMouse();
            ReadTouch();
            ApplyCameraPose();
        }

        public void Focus(Transform target)
        {
            if (target == null) return;
            FocusPoint(target.position, Mathf.Max(minDistance * 2f, 8f));
        }

        public void FocusPoint(Vector3 point, float preferredDistance = 12f)
        {
            desiredTarget = point;
            desiredDistance = Mathf.Clamp(preferredDistance, minDistance, maxDistance);
        }

        public void SetOrbitTarget(Transform target)
        {
            orbitTarget = target;
            if (target != null) desiredTarget = target.position;
        }

        private void ReadMouse()
        {
            if (Input.touchCount > 0) return;

            if (Input.GetMouseButtonDown(0))
            {
                lastPointer = Input.mousePosition;
                DetectDoubleTap(lastPointer);
            }

            if (Input.GetMouseButton(0))
            {
                Vector2 current = Input.mousePosition;
                Vector2 delta = current - lastPointer;
                yaw += delta.x * orbitSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * orbitSensitivity, -89f, 89f);
                lastPointer = current;
            }

            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
                lastPointer = Input.mousePosition;

            if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                Vector2 current = Input.mousePosition;
                Pan(current - lastPointer);
                lastPointer = current;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
                ZoomAt(Input.mousePosition, -scroll * zoomSensitivity * Mathf.Max(1f, desiredDistance));
        }

        private void ReadTouch()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    lastPointer = touch.position;
                    DetectDoubleTap(touch.position);
                }
                else if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - lastPointer;
                    yaw += delta.x * orbitSensitivity;
                    pitch = Mathf.Clamp(pitch - delta.y * orbitSensitivity, -89f, 89f);
                    lastPointer = touch.position;
                }
            }
            else if (Input.touchCount >= 2)
            {
                Touch a = Input.GetTouch(0);
                Touch b = Input.GetTouch(1);
                Vector2 centroid = (a.position + b.position) * 0.5f;
                float pinchDistance = Vector2.Distance(a.position, b.position);

                if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began || lastPinchDistance <= 0f)
                {
                    lastPinchCentroid = centroid;
                    lastPinchDistance = pinchDistance;
                }
                else
                {
                    float pinchDelta = pinchDistance - lastPinchDistance;
                    ZoomAt(centroid, -pinchDelta * zoomSensitivity * 0.025f * Mathf.Max(1f, desiredDistance));
                    Pan(centroid - lastPinchCentroid);
                    lastPinchCentroid = centroid;
                    lastPinchDistance = pinchDistance;
                }
            }
            else
            {
                lastPinchDistance = 0f;
            }
        }

        private void DetectDoubleTap(Vector2 screenPosition)
        {
            float now = Time.unscaledTime;
            if (now - lastTapTime <= 0.32f)
            {
                Ray ray = controlledCamera.ScreenPointToRay(screenPosition);
                if (Physics.Raycast(ray, out RaycastHit hit, maxDistance * 2f, focusMask, QueryTriggerInteraction.Ignore))
                    FocusPoint(hit.point, Mathf.Max(minDistance * 2f, hit.distance * 0.22f));
            }
            lastTapTime = now;
        }

        private void ZoomAt(Vector2 screenPosition, float amount)
        {
            Ray ray = controlledCamera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance * 2f, focusMask, QueryTriggerInteraction.Ignore))
                desiredTarget = Vector3.Lerp(desiredTarget, hit.point, 0.28f);

            desiredDistance = Mathf.Clamp(desiredDistance + amount, minDistance, maxDistance);
        }

        private void Pan(Vector2 pixelDelta)
        {
            float scale = Mathf.Max(minDistance, desiredDistance) * panSensitivity / Mathf.Max(1f, controlledCamera.pixelHeight);
            Vector3 right = controlledCamera.transform.right;
            Vector3 up = controlledCamera.transform.up;
            desiredTarget -= right * pixelDelta.x * scale;
            desiredTarget -= up * pixelDelta.y * scale;
        }

        private void ApplyCameraPose()
        {
            if (orbitTarget != null && desiredTarget == Vector3.zero)
                desiredTarget = orbitTarget.position;

            Vector3 currentTarget = Vector3.SmoothDamp(
                controlledCamera.transform.position + controlledCamera.transform.forward * distance,
                desiredTarget, ref targetVelocity, smoothTime);

            distance = Mathf.SmoothDamp(distance, desiredDistance, ref zoomVelocity, smoothTime);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 position = currentTarget - rotation * Vector3.forward * distance;
            controlledCamera.transform.SetPositionAndRotation(position, rotation);
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
    }
}