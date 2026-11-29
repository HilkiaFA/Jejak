using UnityEngine;
using UnityEngine.InputSystem;
using Jejak.Environment;
using Jejak.Core;

namespace Jejak.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5.0f;
        [SerializeField] private float sprintSpeed = 8.0f;
        [SerializeField] private float rotationSpeed = 10.0f;
        [SerializeField] private float jumpPower = 1.2f;
        [SerializeField] private float gravity = -20.0f;
        [SerializeField] private float fallMultiplier = 1.3f;

        [Header("Swimming Settings")]
        [SerializeField] private float swimSpeed = 3.5f;
        [SerializeField] private float swimSprintSpeed = 5.2f;
        [SerializeField] private float swimVerticalSpeed = 3.2f;
        [SerializeField] private float waterDrag = 4.0f;
        [SerializeField] private float waterBuoyancy = -0.6f;

        [Header("Control Mode")]
        [SerializeField] private bool isFirstPerson = false;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float lookXLimit = 80.0f;

        private CharacterController characterController;
        private Vector3 velocity;
        private Vector3 currentMoveVelocity;
        private Camera mainCamera;
        private Vector3 spawnPosition;
        private float rotationX = 0f;
        private AudioSource sprintAudioSource;
        private bool wasAirborne = false;

        private bool isInWater = false;
        private float currentWaterSurfaceY = 4.1f;
        private WaterZone currentWaterZone;

        public bool IsInWater => isInWater;

        public static PlayerController Instance { get; private set; }
        private bool isInDialogue = false;
        public bool IsInDialogue => isInDialogue;

        private bool isPlantingAction = false;
        private float cameraPlantingOffsetY = 0f;
        private float cameraPlantingPitchOffset = 0f;
        private float cameraPlantingShakeX = 0f;
        private float cameraPlantingShakeY = 0f;

        public bool IsPlantingAction => isPlantingAction;

        public void SetDialogueMode(bool active)
        {
            isInDialogue = active;
            if (active)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                velocity.x = 0f;
                velocity.z = 0f;
                currentMoveVelocity = Vector3.zero;
                UpdateSprintAudio(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            characterController = GetComponent<CharacterController>();
            mainCamera = Camera.main;
            spawnPosition = transform.position;

            if (jumpPower >= 3.0f)
            {
                jumpPower = 1.2f;
            }

            if (gravity > -12.0f)
            {
                gravity = -20.0f;
            }

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                Destroy(rb);
            }

            CapsuleCollider cap = GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                cap.enabled = false;
                Destroy(cap);
            }

            if (characterController != null)
            {
                characterController.center = new Vector3(0, 1.0f, 0);
                characterController.height = 2.0f;
                characterController.radius = 0.5f;
                characterController.stepOffset = 0.3f;
                characterController.slopeLimit = 45f;
            }

            if (!isFirstPerson && GetComponentInChildren<Camera>() != null)
            {
                isFirstPerson = true;
            }

            if (isFirstPerson && cameraTransform == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraTransform = childCam.transform;
                }
                else if (mainCamera != null)
                {
                    cameraTransform = mainCamera.transform;
                }
            }

            sprintAudioSource = gameObject.AddComponent<AudioSource>();
            sprintAudioSource.playOnAwake = false;
            sprintAudioSource.loop = true;
            sprintAudioSource.spatialBlend = 0f;
            sprintAudioSource.volume = 0.8f;
            if (AudioManager.GetOrCreate() != null)
            {
                sprintAudioSource.clip = AudioManager.Instance.sprintClip;
            }
        }

        private void Start()
        {
            if (isFirstPerson)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            FindAndSetupWater();
        }

        private void FindAndSetupWater()
        {
            WaterZone wz = Object.FindFirstObjectByType<WaterZone>();
            if (wz == null)
            {
                GameObject sungai = GameObject.Find("Sungai");
                if (sungai != null)
                {
                    wz = sungai.GetComponent<WaterZone>() ?? sungai.AddComponent<WaterZone>();
                    wz.ConfigureWaterTrigger();
                }
            }

            if (wz != null)
            {
                currentWaterZone = wz;
                currentWaterSurfaceY = wz.GetSurfaceY();
            }
        }

        private void OnEnable()
        {
            ResetVelocity();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetVelocity()
        {
            velocity = Vector3.zero;
            currentMoveVelocity = Vector3.zero;
            UpdateSprintAudio(false);
        }

        private void OnDisable()
        {
            UpdateSprintAudio(false);
        }

        private void UpdateSprintAudio(bool isSprintingNow)
        {
            if (sprintAudioSource == null) return;
            if (sprintAudioSource.clip == null && AudioManager.GetOrCreate() != null)
            {
                sprintAudioSource.clip = AudioManager.Instance.sprintClip;
            }

            if (isSprintingNow && sprintAudioSource.clip != null)
            {
                if (!sprintAudioSource.isPlaying)
                {
                    sprintAudioSource.Play();
                }
            }
            else
            {
                if (sprintAudioSource.isPlaying)
                {
                    sprintAudioSource.Stop();
                }
            }
        }

        private void Update()
        {
            CheckWaterProximity();

            if (isFirstPerson)
            {
                UpdateCameraHeight();
                HandleMouseLook();
                HandleCursorToggle();

                if (isInWater)
                {
                    HandleSwimmingMovement();
                }
                else
                {
                    HandleFirstPersonMovement();
                }
            }
            else
            {
                HandleThirdPersonMovement();
            }

            CheckVoidFall();
        }

        private void CheckWaterProximity()
        {
            if (currentWaterZone == null)
            {
                FindAndSetupWater();
            }

            if (currentWaterZone != null)
            {
                bool inside = currentWaterZone.IsPositionInWater(transform.position);
                if (inside)
                {
                    isInWater = true;
                    currentWaterSurfaceY = currentWaterZone.GetSurfaceY();
                }
                else if (transform.position.y > currentWaterSurfaceY + 0.6f)
                {
                    isInWater = false;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckTriggerWater(other);
        }

        private void OnTriggerStay(Collider other)
        {
            CheckTriggerWater(other);
        }

        private bool IsWaterCollider(Collider other)
        {
            if (other == null) return false;
            if (other.GetComponent<WaterZone>() != null) return true;
            string n = other.name.ToLower();
            if (n.Contains("sungai") || n.Contains("water") || n.Contains("curug")) return true;
            return false;
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsWaterCollider(other))
            {
                if (transform.position.y > currentWaterSurfaceY - 0.2f)
                {
                    isInWater = false;
                }
            }
        }

        private void CheckTriggerWater(Collider other)
        {
            if (IsWaterCollider(other))
            {
                isInWater = true;
                var wz = other.GetComponent<WaterZone>();
                if (wz != null)
                {
                    currentWaterZone = wz;
                    currentWaterSurfaceY = wz.GetSurfaceY();
                }
            }
        }

        private void UpdateCameraHeight()
        {
            if (cameraTransform != null)
            {
                float parentOffsetY = (cameraTransform.parent != null && cameraTransform.parent != transform) ? cameraTransform.parent.localPosition.y : 0f;
                float targetY = eyeHeight - parentOffsetY + cameraPlantingOffsetY + cameraPlantingShakeY;
                float targetX = cameraPlantingShakeX;
                cameraTransform.localPosition = new Vector3(targetX, targetY, cameraTransform.localPosition.z);
            }
        }

        private void CheckVoidFall()
        {
            float voidLimit = isFirstPerson ? -20f : -4f;
            if (transform.position.y < voidLimit)
            {
                characterController.enabled = false;
                GameObject cp = GameObject.Find("Checkpoint");
                if (cp != null)
                {
                    transform.position = cp.transform.position + Vector3.up * 1.5f;
                }
                else
                {
                    transform.position = spawnPosition + Vector3.up * 1.5f;
                }
                ResetVelocity();
                characterController.enabled = true;
                Debug.LogWarning("[PlayerController] Karakter jatuh ke void! Otomatis dikembalikan ke atas lantai.");
            }
        }

        private void HandleMouseLook()
        {
            if (isInDialogue) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            float mouseX = 0f;
            float mouseY = 0f;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * 0.1f);
                mouseX = delta.x;
                mouseY = delta.y;
            }
            else
            {
                mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
                mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
            }

            if (isPlantingAction)
            {
                mouseX *= 0.1f;
                mouseY *= 0.1f;
            }

            rotationX -= mouseY;
            rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);

            if (cameraTransform != null)
            {
                cameraTransform.localRotation = Quaternion.Euler(rotationX + cameraPlantingPitchOffset, 0f, 0f);
            }

            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleFirstPersonMovement()
        {
            if (isInDialogue || isPlantingAction)
            {
                UpdateSprintAudio(false);
                if (characterController.isGrounded && velocity.y < 0)
                {
                    velocity.y = -2.0f;
                }
                else if (!characterController.isGrounded)
                {
                    velocity.y += gravity * Time.deltaTime;
                }
                characterController.Move(new Vector3(0, velocity.y, 0) * Time.deltaTime);
                return;
            }

            float moveX = 0f;
            float moveZ = 0f;
            bool isSprinting = false;
            bool jumpPressed = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;

                if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) isSprinting = true;
                if (keyboard.spaceKey.wasPressedThisFrame) jumpPressed = true;
            }
            else
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;

                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) isSprinting = true;
                if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
            }

            bool hasMovementInput = (Mathf.Abs(moveX) > 0.05f || Mathf.Abs(moveZ) > 0.05f);

            bool isActuallySprinting = isSprinting && hasMovementInput && characterController.isGrounded && !isInWater && !isInDialogue && !isPlantingAction;
            UpdateSprintAudio(isActuallySprinting);

            Vector3 targetMove = Vector3.zero;
            if (hasMovementInput)
            {
                Vector3 moveDirection = (transform.forward * moveZ + transform.right * moveX).normalized;
                float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;
                targetMove = moveDirection * currentSpeed;
            }

            float accel = characterController.isGrounded ? 14.0f : 4.5f;
            currentMoveVelocity = Vector3.Lerp(currentMoveVelocity, targetMove, accel * Time.deltaTime);

            if (characterController.isGrounded)
            {
                if (wasAirborne && velocity.y < -1.0f)
                {
                    AudioManager.GetOrCreate().PlayJumpLand(transform.position);
                    wasAirborne = false;
                }

                if (velocity.y < 0)
                {
                    velocity.y = -2.0f;
                }

                if (jumpPressed)
                {
                    velocity.y = Mathf.Sqrt(jumpPower * -2f * gravity);
                    wasAirborne = true;
                }
            }
            else
            {
                wasAirborne = true;
                if (velocity.y < 0)
                {
                    velocity.y += gravity * fallMultiplier * Time.deltaTime;
                }
                else
                {
                    velocity.y += gravity * Time.deltaTime;
                }
            }

            Vector3 finalMove = currentMoveVelocity;
            finalMove.y = velocity.y;
            characterController.Move(finalMove * Time.deltaTime);
        }

        private void HandleSwimmingMovement()
        {
            UpdateSprintAudio(false);
            if (isInDialogue) return;

            float moveX = 0f;
            float moveZ = 0f;
            bool isSprinting = false;
            bool swimUp = false;
            bool swimDown = false;
            bool spacePressed = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;

                if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) isSprinting = true;
                if (keyboard.spaceKey.isPressed) swimUp = true;
                if (keyboard.spaceKey.wasPressedThisFrame) spacePressed = true;
                if (keyboard.cKey.isPressed || keyboard.leftCtrlKey.isPressed) swimDown = true;
            }
            else
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;

                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) isSprinting = true;
                if (Input.GetKey(KeyCode.Space)) swimUp = true;
                if (Input.GetKeyDown(KeyCode.Space)) spacePressed = true;
                if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)) swimDown = true;
            }

            float currentSpeed = isSprinting ? swimSprintSpeed : swimSpeed;

            Vector3 swimForward = (cameraTransform != null) ? cameraTransform.forward : transform.forward;
            Vector3 swimRight = (cameraTransform != null) ? cameraTransform.right : transform.right;

            Vector3 swimDir = (swimForward * moveZ + swimRight * moveX).normalized;
            Vector3 targetMove = swimDir * currentSpeed;

            currentMoveVelocity = Vector3.Lerp(currentMoveVelocity, targetMove, waterDrag * Time.deltaTime);

            float targetVertical = waterBuoyancy;

            if (swimUp)
            {
                targetVertical = swimVerticalSpeed;
            }
            else if (swimDown)
            {
                targetVertical = -swimVerticalSpeed;
            }

            velocity.y = Mathf.Lerp(velocity.y, targetVertical, waterDrag * Time.deltaTime);

            bool isAtSurface = (transform.position.y >= currentWaterSurfaceY - 0.4f);

            if (isAtSurface && spacePressed && (Mathf.Abs(moveX) > 0.1f || Mathf.Abs(moveZ) > 0.1f))
            {
                velocity.y = 5.2f;
                isInWater = false;
            }
            else if (isAtSurface && velocity.y > 0.2f && !swimDown)
            {
                velocity.y = 0.2f;
            }

            Vector3 finalMove = currentMoveVelocity;
            finalMove.y += velocity.y;
            characterController.Move(finalMove * Time.deltaTime);
        }

        private void HandleThirdPersonMovement()
        {
            if (isInDialogue)
            {
                if (characterController.isGrounded && velocity.y < 0)
                {
                    velocity.y = -2.0f;
                }
                else if (!characterController.isGrounded)
                {
                    velocity.y += gravity * Time.deltaTime;
                }
                characterController.Move(new Vector3(0, velocity.y, 0) * Time.deltaTime);
                return;
            }

            float moveX = 0f;
            float moveZ = 0f;
            bool jumpPressed = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;
                if (keyboard.spaceKey.wasPressedThisFrame) jumpPressed = true;
            }
            else
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
                if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
            }

            Vector3 inputDirection = new Vector3(moveX, 0f, moveZ).normalized;

            if (inputDirection.magnitude >= 0.1f)
            {
                Vector3 moveDir = inputDirection;
                if (mainCamera != null)
                {
                    Vector3 camForward = mainCamera.transform.forward;
                    Vector3 camRight = mainCamera.transform.right;
                    camForward.y = 0f;
                    camRight.y = 0f;
                    camForward.Normalize();
                    camRight.Normalize();

                    moveDir = (camForward * inputDirection.z + camRight * inputDirection.x).normalized;
                }

                Quaternion targetRotation = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

                characterController.Move(moveDir * (moveSpeed * Time.deltaTime));
            }

            if (characterController.isGrounded)
            {
                if (wasAirborne && velocity.y < -1.0f)
                {
                    AudioManager.GetOrCreate().PlayJumpLand(transform.position);
                    wasAirborne = false;
                }

                if (velocity.y < 0)
                {
                    velocity.y = -2.0f;
                }

                if (jumpPressed)
                {
                    velocity.y = Mathf.Sqrt(jumpPower * -2f * gravity);
                    wasAirborne = true;
                }
            }
            else
            {
                wasAirborne = true;
                if (velocity.y < 0)
                {
                    velocity.y += gravity * fallMultiplier * Time.deltaTime;
                }
                else
                {
                    velocity.y += gravity * Time.deltaTime;
                }
            }

            characterController.Move(new Vector3(0, velocity.y, 0) * Time.deltaTime);
        }

        private void HandleCursorToggle()
        {
            if (isInDialogue) return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            bool anyClick = (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);

            if (anyClick && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void PlayPlantingAnimation(System.Action onSprout = null, System.Action onComplete = null)
        {
            StartCoroutine(PlantingAnimationRoutine(onSprout, onComplete));
        }

        private System.Collections.IEnumerator PlantingAnimationRoutine(System.Action onSprout, System.Action onComplete)
        {
            isPlantingAction = true;
            velocity = Vector3.zero;
            currentMoveVelocity = Vector3.zero;

            float bendDuration = 0.35f;
            float elapsed = 0f;

            while (elapsed < bendDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / bendDuration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                cameraPlantingOffsetY = Mathf.Lerp(0f, -0.85f, ease);
                cameraPlantingPitchOffset = Mathf.Lerp(0f, 32f, ease);
                yield return null;
            }

            float patDuration = 0.45f;
            float patElapsed = 0f;
            while (patElapsed < patDuration)
            {
                patElapsed += Time.deltaTime;
                float shakeIntensity = 0.035f * (1f - (patElapsed / patDuration));
                cameraPlantingShakeX = Mathf.Sin(patElapsed * 35f) * shakeIntensity;
                cameraPlantingShakeY = Mathf.Cos(patElapsed * 40f) * shakeIntensity * 0.7f;
                cameraPlantingPitchOffset = 32f + Mathf.Sin(patElapsed * 30f) * 2.5f;
                yield return null;
            }

            cameraPlantingShakeX = 0f;
            cameraPlantingShakeY = 0f;

            if (onSprout != null)
            {
                onSprout.Invoke();
            }

            float riseDuration = 0.35f;
            float riseElapsed = 0f;
            while (riseElapsed < riseDuration)
            {
                riseElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(riseElapsed / riseDuration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                cameraPlantingOffsetY = Mathf.Lerp(-0.85f, 0f, ease);
                cameraPlantingPitchOffset = Mathf.Lerp(32f, 0f, ease);
                yield return null;
            }

            cameraPlantingOffsetY = 0f;
            cameraPlantingPitchOffset = 0f;
            isPlantingAction = false;

            if (onComplete != null)
            {
                onComplete.Invoke();
            }
        }

        private void OnGUI()
        {
            if (isInWater)
            {
                bool isUnderwater = (cameraTransform != null && cameraTransform.position.y < currentWaterSurfaceY);

                if (isUnderwater)
                {
                    Color oldC = GUI.color;
                    GUI.color = new Color(0.1f, 0.45f, 0.75f, 0.32f);
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                    GUI.color = oldC;
                }
            }
        }
    }
}
