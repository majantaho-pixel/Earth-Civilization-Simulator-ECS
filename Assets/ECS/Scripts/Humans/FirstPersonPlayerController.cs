using UnityEngine;
using ECS.Planet;
using ECS.CameraSystem;

namespace ECS.Humans
{
    /// <summary>Mobile-ready spherical first-person controller. Left floating joystick moves; right drag looks.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FirstPersonPlayerController : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlanetMeshGenerator planet;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private PlanetaryCameraController orbitCamera;
        [SerializeField] private HumanConversationSystem conversations;
        [SerializeField] private CharacterExplorationAccessSystem explorationAccess;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 4.2f;
        [SerializeField, Min(0.01f)] private float movementSmoothTime = 0.085f;
        [SerializeField, Min(0.1f)] private float gravity = 18f;
        [SerializeField, Min(0.1f)] private float jumpSpeed = 6f;
        [SerializeField, Min(0.2f)] private float eyeHeight = 1.65f;

        [Header("Look")]
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 2f;
        [SerializeField, Min(0.01f)] private float touchLookSensitivity = 0.12f;
        [SerializeField] private bool invertTouchY;
        [SerializeField] private bool startInFirstPerson = false;

        [Header("Mobile controls")]
        [SerializeField, Range(50f, 180f)] private float joystickRadius = 112f;
        [SerializeField, Range(12f, 70f)] private float joystickKnobRadius = 43f;
        [SerializeField, Range(0.1f, 1f)] private float joystickDeadZone = 0.08f;

        private HumanAgent playerAgent;
        private float yaw;
        private float pitch;
        private float verticalSpeed;
        private bool firstPerson;
        private Transform leftHand;
        private Transform rightHand;
        private Vector2 mobileMove;
        private Vector2 smoothedMove;
        private Vector2 moveVelocity;
        private Vector2 mobileLookDelta;
        private int moveTouchId = -1;
        private int lookTouchId = -1;
        private Vector2 moveTouchOrigin;
        private Vector2 moveTouchPosition;
        private Vector2 lookTouchOrigin;
        private Vector2 lookTouchPosition;
        private bool jumpRequested;
        private bool settingsDirty;
        private Texture2D circleTexture;
        private GUIStyle actionButtonStyle;
        private GUIStyle hintStyle;

        public bool IsFirstPerson { get { return firstPerson; } }
        public HumanAgent PlayerAgent { get { return playerAgent; } }
        public float WalkSpeed { get { return walkSpeed; } }
        public float TouchLookSensitivity { get { return touchLookSensitivity; } }

        private void Start()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (planet == null) planet = FindFirstObjectByType<PlanetMeshGenerator>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (orbitCamera == null) orbitCamera = FindFirstObjectByType<PlanetaryCameraController>();
            if (conversations == null) conversations = FindFirstObjectByType<HumanConversationSystem>();
            if (explorationAccess == null) explorationAccess = FindFirstObjectByType<CharacterExplorationAccessSystem>();
            if (playerCamera == null || planet == null || population == null)
            {
                Debug.LogError("FirstPersonPlayerController requires camera, planet and population systems.", this);
                enabled = false;
                return;
            }

            walkSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("ECS.Player.WalkSpeed", walkSpeed), 1.5f, 9f);
            touchLookSensitivity = Mathf.Clamp(
                PlayerPrefs.GetFloat("ECS.Player.TouchSensitivity", touchLookSensitivity), 0.04f, 0.3f);

            playerAgent = FindPlayerAgent();
            if (playerAgent == null)
            {
                Vector3 spawn = population.Settlement != null
                    ? population.Settlement.center : planet.GetSurfacePoint(Vector3.up, 0.5f);
                playerAgent = HumanAgent.CreateFounder("You", BiologicalSex.Male, spawn, 8675309);
                playerAgent.isPlayerControlled = true;
                playerAgent.knownFacts.Add("I am a participant in this civilization.");
                population.AddHuman(playerAgent);
            }

            playerAgent.isPlayerControlled = true;
            transform.position = playerAgent.worldPosition;
            yaw = playerCamera.transform.eulerAngles.y;
            CreateHands();
            SetFirstPerson(startInFirstPerson);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        private void Update()
        {
            if (playerAgent == null || playerCamera == null) return;
            if (Input.GetKeyDown(KeyCode.V)) SetFirstPerson(!firstPerson);
            if (!firstPerson) return;

            ReadTouchControls();
            Look();
            Move();
            if (Input.GetKeyDown(KeyCode.T)) TeleportToPointer();
            if (Input.GetKeyDown(KeyCode.E) && conversations != null) conversations.InteractWithNearest();
            if (Input.GetKeyDown(KeyCode.F) && conversations != null) conversations.JoinNearbyWork();
            playerAgent.worldPosition = transform.position;
            UpdateHands();
        }

        public void RefreshPlayerAgent()
        {
            playerAgent = FindPlayerAgent();
            if (playerAgent == null)
            {
                Vector3 spawn = population != null && population.Settlement != null
                    ? population.Settlement.center : planet.GetSurfacePoint(Vector3.up, 0.5f);
                playerAgent = HumanAgent.CreateFounder("You", BiologicalSex.Male, spawn, 8675309);
                playerAgent.isPlayerControlled = true;
                population.AddHuman(playerAgent);
            }
            playerAgent.isPlayerControlled = true;
            transform.position = playerAgent.worldPosition;
            verticalSpeed = 0f;
            smoothedMove = Vector2.zero;
            moveVelocity = Vector2.zero;
            PlaceCamera();
        }

        public void SetFirstPerson(bool enabledState)
        {
            if (enabledState && explorationAccess != null && !explorationAccess.TryBeginExploration())
            {
                firstPerson = false;
                return;
            }
            if (!enabledState && explorationAccess != null)
                explorationAccess.EndExploration();
            firstPerson = enabledState;
            if (orbitCamera != null) orbitCamera.enabled = !enabledState;
            Cursor.lockState = enabledState && Application.isEditor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabledState || !Application.isEditor;
            if (leftHand != null)
            {
                leftHand.gameObject.SetActive(enabledState);
                rightHand.gameObject.SetActive(enabledState);
            }
            if (enabledState) PlaceCamera();
        }

        public void SetControlSensitivity(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            touchLookSensitivity = Mathf.Clamp(value, 0.04f, 0.3f);
            settingsDirty = true;
        }

        public void SetWalkSpeed(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            walkSpeed = Mathf.Clamp(value, 1.5f, 9f);
            settingsDirty = true;
        }

        public bool TeleportTo(Vector3 worldPoint)
        {
            if (planet == null || playerAgent == null || worldPoint.sqrMagnitude < 0.001f) return false;
            Vector3 surface = planet.GetSurfacePoint(worldPoint.normalized, 0.5f);
            transform.position = surface;
            playerAgent.worldPosition = surface;
            verticalSpeed = 0f;
            smoothedMove = Vector2.zero;
            moveVelocity = Vector2.zero;
            PlaceCamera();
            return true;
        }

        private void ReadTouchControls()
        {
            mobileMove = Vector2.zero;
            mobileLookDelta = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;

                if (touch.phase == TouchPhase.Began)
                {
                    if (touch.position.x < Screen.width * 0.48f &&
                        touch.position.y < Screen.height * 0.78f && moveTouchId < 0)
                    {
                        moveTouchId = touch.fingerId;
                        moveTouchOrigin = touch.position;
                        moveTouchPosition = touch.position;
                    }
                    else if (touch.position.x >= Screen.width * 0.48f &&
                             touch.position.y < Screen.height * 0.78f && lookTouchId < 0)
                    {
                        lookTouchId = touch.fingerId;
                        lookTouchOrigin = touch.position;
                        lookTouchPosition = touch.position;
                    }
                }

                if (touch.fingerId == moveTouchId)
                {
                    if (ended) moveTouchId = -1;
                    else
                    {
                        moveTouchPosition = touch.position;
                        float inputRadius = joystickRadius *
                            Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f : 1f, 0.8f, 1.5f);
                        Vector2 displacement = (moveTouchPosition - moveTouchOrigin) / Mathf.Max(1f, inputRadius);
                        mobileMove = Vector2.ClampMagnitude(displacement, 1f);
                        if (mobileMove.magnitude < joystickDeadZone) mobileMove = Vector2.zero;
                        else mobileMove = mobileMove.normalized *
                            ((mobileMove.magnitude - joystickDeadZone) / (1f - joystickDeadZone));
                    }
                }

                if (touch.fingerId == lookTouchId)
                {
                    if (ended) lookTouchId = -1;
                    else
                    {
                        mobileLookDelta += touch.deltaPosition;
                        lookTouchPosition = touch.position;
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!firstPerson) return;
            EnsureGuiResources();
            float scale = Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f : 1f, 0.8f, 1.5f);
            float radius = joystickRadius * scale;
            Vector2 anchor = moveTouchId >= 0
                ? new Vector2(moveTouchOrigin.x, Screen.height - moveTouchOrigin.y)
                : new Vector2(Screen.width * 0.17f, Screen.height * 0.78f);
            Vector2 knob = moveTouchId >= 0
                ? new Vector2(moveTouchPosition.x, Screen.height - moveTouchPosition.y) : anchor;
            knob = Vector2.ClampMagnitude(knob - anchor, radius) + anchor;

            DrawCircle(anchor, radius, new Color(0.04f, 0.06f, 0.08f, 0.30f));
            DrawCircle(anchor, radius * 0.72f, new Color(0.75f, 0.82f, 0.9f, 0.10f));
            DrawCircle(knob, joystickKnobRadius * scale, new Color(0.88f, 0.93f, 1f, 0.55f));

            if (lookTouchId >= 0)
            {
                Vector2 lookAnchor = new Vector2(lookTouchOrigin.x, Screen.height - lookTouchOrigin.y);
                Vector2 lookKnob = new Vector2(lookTouchPosition.x, Screen.height - lookTouchPosition.y);
                DrawCircle(lookAnchor, radius * 0.62f, new Color(0.08f, 0.1f, 0.14f, 0.18f));
                DrawCircle(lookKnob, joystickKnobRadius * scale * 0.72f, new Color(0.75f, 0.88f, 1f, 0.28f));
            }

            float buttonWidth = 92f * scale;
            float buttonHeight = 42f * scale;
            float right = Screen.width - 18f * scale - buttonWidth;
            float bottom = Screen.height - 18f * scale;
            if (GUI.Button(new Rect(right, 12f * scale, buttonWidth, buttonHeight), "OBSERVE", actionButtonStyle))
                SetFirstPerson(false);
            if (GUI.Button(new Rect(right, bottom - buttonHeight, buttonWidth, buttonHeight), "JUMP", actionButtonStyle))
                jumpRequested = true;
            if (GUI.Button(new Rect(right, bottom - (buttonHeight + 8f * scale) * 2f, buttonWidth, buttonHeight), "TALK", actionButtonStyle)
                && conversations != null) conversations.InteractWithNearest();
            if (GUI.Button(new Rect(right, bottom - (buttonHeight + 8f * scale) * 3f, buttonWidth, buttonHeight), "WORK", actionButtonStyle)
                && conversations != null) conversations.JoinNearbyWork();
            if (GUI.Button(new Rect(right, bottom - (buttonHeight + 8f * scale) * 4f, buttonWidth, buttonHeight), "TELEPORT", actionButtonStyle))
                TeleportToPointer();

            GUI.Label(new Rect(14f, 12f, 210f, 24f), "LEFT: MOVE     RIGHT: LOOK", hintStyle);
            GUI.Label(new Rect(14f, 38f, 112f, 20f), "Look sensitivity", hintStyle);
            float nextSensitivity = GUI.HorizontalSlider(
                new Rect(132f, 43f, 130f, 18f), touchLookSensitivity, 0.04f, 0.3f);
            GUI.Label(new Rect(14f, 62f, 112f, 20f), "Move speed", hintStyle);
            float nextSpeed = GUI.HorizontalSlider(
                new Rect(132f, 67f, 130f, 18f), walkSpeed, 1.5f, 9f);
            if (Mathf.Abs(nextSensitivity - touchLookSensitivity) > 0.001f)
                SetControlSensitivity(nextSensitivity);
            if (Mathf.Abs(nextSpeed - walkSpeed) > 0.01f)
                SetWalkSpeed(nextSpeed);
        }

        private void EnsureGuiResources()
        {
            if (circleTexture == null)
            {
                const int textureSize = 64;
                circleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
                circleTexture.wrapMode = TextureWrapMode.Clamp;
                circleTexture.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < textureSize; y++)
                for (int x = 0; x < textureSize; x++)
                {
                    float dx = (x + 0.5f) / textureSize * 2f - 1f;
                    float dy = (y + 0.5f) / textureSize * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1f - distance) * textureSize * 0.5f);
                    circleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                circleTexture.Apply();
            }
            if (actionButtonStyle == null)
            {
                actionButtonStyle = new GUIStyle(GUI.skin.button);
                actionButtonStyle.fontSize = Mathf.Clamp(Screen.width / 48, 12, 20);
                actionButtonStyle.fontStyle = FontStyle.Bold;
                actionButtonStyle.normal.textColor = Color.white;
            }
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label);
                hintStyle.fontSize = Mathf.Clamp(Screen.width / 65, 10, 16);
                hintStyle.normal.textColor = Color.white;
            }
        }

        private void DrawCircle(Vector2 center, float radius, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), circleTexture);
            GUI.color = previous;
        }

        private void Look()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
            float dpiScale = Mathf.Clamp(Screen.dpi > 0f ? Screen.dpi / 160f : 1f, 0.75f, 2f);
            yaw += mouseX + mobileLookDelta.x * touchLookSensitivity / dpiScale;
            float touchY = mobileLookDelta.y * touchLookSensitivity / dpiScale;
            pitch = Mathf.Clamp(pitch - mouseY - (invertTouchY ? -touchY : touchY), -82f, 82f);
            mobileLookDelta = Vector2.zero;
        }

        private void Move()
        {
            Vector3 radialUp = transform.position.normalized;
            Quaternion viewRotation = Quaternion.AngleAxis(yaw, radialUp);
            Vector3 forward = Vector3.ProjectOnPlane(viewRotation * Vector3.forward, radialUp).normalized;
            Vector3 right = Vector3.Cross(radialUp, forward).normalized;
            Vector2 keyboard = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 targetInput = Vector2.ClampMagnitude(keyboard + mobileMove, 1f);
            smoothedMove = Vector2.SmoothDamp(smoothedMove, targetInput, ref moveVelocity,
                movementSmoothTime, Mathf.Infinity, Time.deltaTime);
            Vector3 input = Vector3.ClampMagnitude(right * smoothedMove.x + forward * smoothedMove.y, 1f);

            Vector3 next = transform.position + input * walkSpeed * Time.deltaTime;
            Vector3 direction = next.normalized;
            Vector3 surface = planet.GetSurfacePoint(direction, 0.5f);
            float currentHeight = Mathf.Max(0f, Vector3.Dot(
                transform.position - planet.GetSurfacePoint(transform.position.normalized, 0.5f), radialUp));
            bool grounded = currentHeight <= 0.08f;
            if (grounded && verticalSpeed < 0f) verticalSpeed = 0f;
            if (grounded && (Input.GetKeyDown(KeyCode.Space) || jumpRequested)) verticalSpeed = jumpSpeed;
            jumpRequested = false;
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
            Quaternion yawRotation = Quaternion.AngleAxis(yaw, up);
            Vector3 forward = Vector3.ProjectOnPlane(yawRotation * Vector3.forward, up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.Cross(up, Vector3.right).normalized;
            Quaternion surfaceRotation = Quaternion.LookRotation(forward, up);
            playerCamera.transform.SetPositionAndRotation(
                transform.position + up * eyeHeight, surfaceRotation * Quaternion.Euler(pitch, 0f, 0f));
        }

        private void TeleportToPointer()
        {
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f));
            if (Physics.Raycast(ray, out RaycastHit hit, planet.PlanetRadius * 4f)) TeleportTo(hit.point);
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
            float swing = Mathf.Sin(Time.time * 9f) * 0.025f * smoothedMove.magnitude;
            leftHand.localPosition = new Vector3(-0.28f, -0.28f + swing, 0.48f);
            rightHand.localPosition = new Vector3(0.28f, -0.28f - swing, 0.48f);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PersistSettings();
        }

        private void OnApplicationQuit()
        {
            PersistSettings();
        }

        private void PersistSettings()
        {
            if (!settingsDirty) return;
            PlayerPrefs.SetFloat("ECS.Player.TouchSensitivity", touchLookSensitivity);
            PlayerPrefs.SetFloat("ECS.Player.WalkSpeed", walkSpeed);
            PlayerPrefs.Save();
            settingsDirty = false;
        }

        private void OnDestroy()
        {
            PersistSettings();
            if (circleTexture != null) Destroy(circleTexture);
        }
    }
}