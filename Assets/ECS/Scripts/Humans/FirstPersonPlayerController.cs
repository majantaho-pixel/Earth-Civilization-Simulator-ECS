using UnityEngine;
using ECS.Planet;
using ECS.CameraSystem;

namespace ECS.Humans
{
    /// <summary>
    /// First-person spherical-world controller. V toggles first person, WASD moves,
    /// mouse looks, Space jumps, T teleports to the surface under the pointer.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class FirstPersonPlayerController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlanetMeshGenerator planet;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private PlanetaryCameraController orbitCamera;
        [SerializeField] private HumanConversationSystem conversations;
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float lookSensitivity = 2f;
        [SerializeField] private float gravity = 18f;
        [SerializeField] private float jumpSpeed = 6f;
        [SerializeField] private float eyeHeight = 1.65f;
        [SerializeField] private bool startInFirstPerson;
        private HumanAgent playerAgent;
        private float yaw;
        private float pitch;
        private float verticalSpeed;
        private bool firstPerson;
        private Transform leftHand;
        private Transform rightHand;

        public bool IsFirstPerson { get { return firstPerson; } }
        public HumanAgent PlayerAgent { get { return playerAgent; } }

        private void Start()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (planet == null) planet = FindFirstObjectByType<PlanetMeshGenerator>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (orbitCamera == null) orbitCamera = FindFirstObjectByType<PlanetaryCameraController>();
            if (conversations == null) conversations = FindFirstObjectByType<HumanConversationSystem>();
            if (playerCamera == null || planet == null || population == null)
            {
                Debug.LogError("FirstPersonPlayerController requires camera, planet and population systems.", this);
                enabled = false;
                return;
            }

            playerAgent = FindPlayerAgent();
            if (playerAgent == null)
            {
                Vector3 spawn = population.Settlement != null ? population.Settlement.center : planet.GetSurfacePoint(Vector3.up, 0.5f);
                playerAgent = HumanAgent.CreateFounder("You", BiologicalSex.Male, spawn, 8675309);
                playerAgent.isPlayerControlled = true;
                playerAgent.knownFacts.Add("I am a participant in this civilization.");
                population.AddHuman(playerAgent);
            }
            playerAgent.isPlayerControlled = true;
            transform.position = playerAgent.worldPosition;
            Vector3 normal = transform.position.normalized;
            yaw = playerCamera.transform.eulerAngles.y;
            CreateHands();
            SetFirstPerson(startInFirstPerson);
        }

        private void Update()
        {
            if (playerAgent == null || playerCamera == null) return;
            if (Input.GetKeyDown(KeyCode.V)) SetFirstPerson(!firstPerson);
            if (!firstPerson) return;

            Look();
            Move();
            if (Input.GetKeyDown(KeyCode.T)) TeleportToPointer();
            if (Input.GetKeyDown(KeyCode.E) && conversations != null) conversations.InteractWithNearest();
            if (Input.GetKeyDown(KeyCode.F) && conversations != null) conversations.JoinNearbyWork();
            playerAgent.worldPosition = transform.position;
            UpdateHands();
        }

        public void SetFirstPerson(bool enabledState)
        {
            firstPerson = enabledState;
            if (orbitCamera != null) orbitCamera.enabled = !enabledState;
            if (enabledState)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (leftHand != null) { leftHand.gameObject.SetActive(enabledState); rightHand.gameObject.SetActive(enabledState); }
            if (enabledState) PlaceCamera();
        }

        public bool TeleportTo(Vector3 worldPoint)
        {
            if (planet == null || playerAgent == null || worldPoint.sqrMagnitude < 0.001f) return false;
            Vector3 surface = planet.GetSurfacePoint(worldPoint.normalized, 0.5f);
            transform.position = surface;
            playerAgent.worldPosition = surface;
            verticalSpeed = 0f;
            PlaceCamera();
            return true;
        }

        private void Look()
        {
            yaw += Input.GetAxis("Mouse X") * lookSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSensitivity, -85f, 85f);
        }

        private void Move()
        {
            Vector3 radialUp = transform.position.normalized;
            Quaternion viewRotation = Quaternion.AngleAxis(yaw, radialUp);
            Vector3 forward = Vector3.ProjectOnPlane(viewRotation * Vector3.forward, radialUp).normalized;
            Vector3 right = Vector3.Cross(radialUp, forward).normalized;
            Vector3 input = Vector3.ClampMagnitude(forward * Input.GetAxisRaw("Vertical") + right * Input.GetAxisRaw("Horizontal"), 1f);
            Vector3 next = transform.position + input * walkSpeed * Time.deltaTime;
            Vector3 direction = next.normalized;
            Vector3 surface = planet.GetSurfacePoint(direction, 0.5f);
            float currentHeight = Mathf.Max(0f, Vector3.Dot(transform.position - planet.GetSurfacePoint(transform.position.normalized, 0.5f), radialUp));
            bool grounded = currentHeight <= 0.08f;
            if (grounded && verticalSpeed < 0f) verticalSpeed = 0f;
            if (grounded && Input.GetKeyDown(KeyCode.Space)) verticalSpeed = jumpSpeed;
            verticalSpeed -= gravity * Time.deltaTime;
            float nextHeight = Mathf.Max(0f, currentHeight + verticalSpeed * Time.deltaTime);
            if (nextHeight <= 0f) verticalSpeed = 0f;
            transform.position = surface + direction * nextHeight;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            Vector3 up = transform.position.normalized;
            Quaternion rotation = Quaternion.AngleAxis(yaw, up) * Quaternion.Euler(pitch, 0f, 0f);
            playerCamera.transform.SetPositionAndRotation(transform.position + up * eyeHeight, rotation);
        }

        private void TeleportToPointer()
        {
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f));
            if (Physics.Raycast(ray, out RaycastHit hit, planet.PlanetRadius * 4f))
                TeleportTo(hit.point);
        }

        private HumanAgent FindPlayerAgent()
        {
            for (int i = 0; i < population.Humans.Count; i++)
                if (population.Humans[i] != null && population.Humans[i].isPlayerControlled)
                    return population.Humans[i];
            return null;
        }

        private void CreateHands()
        {
            leftHand = CreateHand("Player Left Hand", new Vector3(-0.28f, -0.28f, 0.48f)).transform;
            rightHand = CreateHand("Player Right Hand", new Vector3(0.28f, -0.28f, 0.48f)).transform;
        }

        private GameObject CreateHand(string objectName, Vector3 localPosition)
        {
            GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            hand.name = objectName;
            hand.transform.SetParent(playerCamera.transform, false);
            hand.transform.localPosition = localPosition;
            hand.transform.localRotation = Quaternion.Euler(25f, 0f, 12f);
            hand.transform.localScale = new Vector3(0.12f, 0.25f, 0.12f);
            Collider collider = hand.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return hand;
        }

        private void UpdateHands()
        {
            if (leftHand == null) return;
            float swing = Mathf.Sin(Time.time * 9f) * 0.025f *
                (Mathf.Abs(Input.GetAxisRaw("Horizontal")) + Mathf.Abs(Input.GetAxisRaw("Vertical")));
            leftHand.localPosition = new Vector3(-0.28f, -0.28f + swing, 0.48f);
            rightHand.localPosition = new Vector3(0.28f, -0.28f - swing, 0.48f);
        }
    }
}