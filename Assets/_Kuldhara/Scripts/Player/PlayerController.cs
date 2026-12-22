using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private MobileJoystick movementJoystick;
    [SerializeField] private MobileButton sprintButton;
    [SerializeField] private MobileButton jumpButton;
    [SerializeField] private MobileButton crouchButton;
    [SerializeField] private RectTransform[] lookBlockers;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.6f;
    [SerializeField] private float sprintSpeed = 4.8f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float deceleration = 16f;
    [SerializeField] private float airControl = 0.45f;
    [SerializeField] private float jumpHeight = 1.0f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedStickForce = -3f;
    [SerializeField] private float terminalFallSpeed = -50f;

    [Header("Look")]
    [SerializeField] private float touchSensitivity = 0.12f;
    [SerializeField] private float mouseSensitivity = 0.08f;
    [SerializeField] private float lookSmoothing = 30f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    [Header("First Person")]
    [SerializeField] private float eyeHeight = 1.6f;
    [SerializeField] private float bobAmount = 0.02f;
    [SerializeField] private float stepLength = 1.1f;

    [Header("Crouch / crawl")]
    [SerializeField] private float crouchHeight = 0.9f;    // crawl tunnels must be taller than this
    [SerializeField] private float crouchEyeHeight = 0.7f;
    [SerializeField] private float crouchSpeed = 1.3f;
    [SerializeField] private float crouchTransition = 6f; // height units per second

    [Header("Editor Testing")]
    [SerializeField] private bool keyboardAndMouse = true;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 5f;     // seconds of sprint
    [SerializeField] private float staminaRegen = 0.8f; // per second while not sprinting

    public float Stamina01 => stamina / maxStamina;
    public float LookSensitivityScale { get; set; } = 1f;
    public bool IsGrounded { get; private set; }
    public float Speed01 => Mathf.InverseLerp(walkSpeed, sprintSpeed, planarVelocity.magnitude);
    public bool IsMoving => bobWeight > 0.5f;
    public int FootPlants => Mathf.FloorToInt(bobPhase / Mathf.PI - 0.75f); // ticks when the bob reaches its lowest point
    public Vector2 MoveInput { get; private set; }
    public bool IsHidden { get; set; } // set by HidingSpot
    public bool IsCrouched { get; private set; }

    private CharacterController controller;
    private Vector3 planarVelocity;
    private float verticalVelocity;
    private float stamina = float.MaxValue;
    private bool exhausted;
    private float yaw;
    private float pitch;
    private Vector2 targetLookDelta;
    private Vector2 smoothLookDelta;
    private int activeLookTouchId = -1;
    private bool mouseLookStartedAwayFromUi;
    private float bobPhase;
    private float bobWeight;
    private float standHeight, standCenterY, currentEye;

    private void Reset()
    {
        cameraRoot = Camera.main != null ? Camera.main.transform : null;
        playerCamera = Camera.main;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        standHeight = controller.height;
        standCenterY = controller.center.y;
        currentEye = eyeHeight;

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (cameraRoot == null && playerCamera != null)
        {
            cameraRoot = playerCamera.transform;
        }

        yaw = transform.eulerAngles.y;
        pitch = cameraRoot != null ? NormalizeAngle(cameraRoot.localEulerAngles.x) : 0f;
    }

    private void Update()
    {
        ReadMoveInput();
        MovePlayer();
    }

    private void LateUpdate()
    {
        ReadLookInput();
        RotateView();
        UpdateHeadBob();
    }

    public void SetMoveInput(Vector2 input)
    {
        MoveInput = Vector2.ClampMagnitude(input, 1f);
    }

    public void SetSprintInput(bool isSprinting)
    {
        if (sprintButton != null)
        {
            sprintButton.SetPressed(isSprinting);
        }
    }

    public void Jump()
    {
        if (IsGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    private void ReadMoveInput()
    {
        Vector2 input = movementJoystick != null ? movementJoystick.Value : Vector2.zero;

        if (keyboardAndMouse)
        {
            input += ReadKeyboardMove();
        }

        MoveInput = Vector2.ClampMagnitude(input, 1f);
    }

    private void MovePlayer()
    {
        UpdateCrouch();
        bool wantsSprint = IsSprintHeld() && !exhausted && !IsCrouched;
        float moveAmount = Mathf.Clamp01(MoveInput.magnitude);
        bool draining = wantsSprint && moveAmount > 0.1f;
        stamina = Mathf.Clamp(stamina + (draining ? -1f : staminaRegen) * Time.deltaTime, 0f, maxStamina);
        if (stamina <= 0f) exhausted = true;
        else if (stamina >= maxStamina * 0.3f) exhausted = false;
        float targetSpeed = (IsCrouched ? crouchSpeed : wantsSprint ? sprintSpeed : walkSpeed) * moveAmount;

        Vector3 inputDirection = transform.right * MoveInput.x + transform.forward * MoveInput.y;
        if (inputDirection.sqrMagnitude > 1f)
        {
            inputDirection.Normalize();
        }

        Vector3 targetVelocity = inputDirection * targetSpeed;
        float response = IsGrounded
            ? (targetVelocity.sqrMagnitude > planarVelocity.sqrMagnitude ? acceleration : deceleration)
            : acceleration * airControl;

        planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, response * Time.deltaTime);

        if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = groundedStickForce;
        }

        if (IsJumpPressed())
        {
            Jump();
        }

        verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, terminalFallSpeed);

        Vector3 motion = planarVelocity;
        motion.y = verticalVelocity;
        controller.Move(motion * Time.deltaTime);
        IsGrounded = controller.isGrounded;

        // Walls eat speed immediately, so the player never keeps pushing or lurches when clearing a corner.
        Vector3 actual = controller.velocity;
        actual.y = 0f;
        planarVelocity = Vector3.ClampMagnitude(actual, planarVelocity.magnitude);
    }

    // Toggle (C / mobile button). Shrinks the capsule from the feet up; standing waits for headroom so a tunnel can't push you through its roof.
    private void UpdateCrouch()
    {
        bool pressed = crouchButton != null && crouchButton.ConsumePressedThisFrame();
#if ENABLE_INPUT_SYSTEM
        pressed |= keyboardAndMouse && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#endif
        if (pressed) IsCrouched = !IsCrouched;

        float target = IsCrouched ? crouchHeight : standHeight;
        if (!IsCrouched && controller.height < standHeight - 0.01f && !HasHeadroom()) target = controller.height;
        controller.height = Mathf.MoveTowards(controller.height, target, crouchTransition * Time.deltaTime);
        controller.center = new Vector3(controller.center.x, standCenterY - (standHeight - controller.height) * 0.5f, controller.center.z);
        currentEye = Mathf.Lerp(crouchEyeHeight, eyeHeight, Mathf.InverseLerp(crouchHeight, standHeight, controller.height));
    }

    private bool HasHeadroom()
    {
        float r = controller.radius * 0.9f;
        Vector3 start = transform.position + Vector3.up * (controller.height - r);
        return !Physics.SphereCast(start, r, Vector3.up, out _, standHeight - controller.height + 0.05f, ~0, QueryTriggerInteraction.Ignore);
    }

    // Phase follows distance walked, so step rhythm matches speed at any frame rate.
    private void UpdateHeadBob()
    {
        if (cameraRoot == null)
        {
            return;
        }

        float speed = planarVelocity.magnitude;
        bobWeight = Mathf.MoveTowards(bobWeight, IsGrounded && speed > 0.2f ? 1f : 0f, 5f * Time.deltaTime);
        bobPhase += speed / (stepLength * (1f + 0.45f * Speed01)) * Mathf.PI * Time.deltaTime; // sprinting lengthens the stride
        float lift = Mathf.Sin(bobPhase * 2f) * bobAmount * bobWeight;
        float sway = Mathf.Cos(bobPhase) * bobAmount * 0.5f * bobWeight;
        cameraRoot.localPosition = new Vector3(sway, currentEye + lift, 0f);
    }

    private bool IsSprintHeld()
    {
        bool held = sprintButton != null && sprintButton.IsPressed;

#if ENABLE_INPUT_SYSTEM
        if (keyboardAndMouse && Keyboard.current != null)
        {
            held |= Keyboard.current.leftShiftKey.isPressed;
        }
#endif

        return held;
    }

    private bool IsJumpPressed()
    {
        bool pressed = jumpButton != null && jumpButton.ConsumePressedThisFrame();

#if ENABLE_INPUT_SYSTEM
        if (keyboardAndMouse && Keyboard.current != null)
        {
            pressed |= Keyboard.current.spaceKey.wasPressedThisFrame;
        }
#endif

        return pressed;
    }

    private Vector2 ReadKeyboardMove()
    {
        Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null)
        {
            return input;
        }

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            input.x -= 1f;
        }

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            input.x += 1f;
        }

        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
        {
            input.y -= 1f;
        }

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
        {
            input.y += 1f;
        }
#endif

        return Vector2.ClampMagnitude(input, 1f);
    }

    private void ReadLookInput()
    {
        targetLookDelta = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        ReadTouchLook();
        ReadMouseLook();
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private void ReadTouchLook()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null)
        {
            activeLookTouchId = -1;
            return;
        }

        bool activeTouchFound = false;

        foreach (TouchControl touch in touchscreen.touches)
        {
            UnityEngine.InputSystem.TouchPhase phase = touch.phase.ReadValue();
            if (phase == UnityEngine.InputSystem.TouchPhase.None)
            {
                continue;
            }

            int touchId = touch.touchId.ReadValue();
            Vector2 position = touch.position.ReadValue();

            if (activeLookTouchId == -1 && phase == UnityEngine.InputSystem.TouchPhase.Began && !IsScreenPointBlocked(position))
            {
                activeLookTouchId = touchId;
            }

            if (touchId != activeLookTouchId)
            {
                continue;
            }

            activeTouchFound = true;

            if (phase == UnityEngine.InputSystem.TouchPhase.Moved || phase == UnityEngine.InputSystem.TouchPhase.Stationary)
            {
                targetLookDelta += touch.delta.ReadValue() * touchSensitivity * LookSensitivityScale;
            }

            if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                activeLookTouchId = -1;
            }
        }

        if (!activeTouchFound)
        {
            activeLookTouchId = -1;
        }
    }

    private void ReadMouseLook()
    {
        if (!keyboardAndMouse || Mouse.current == null)
        {
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            mouseLookStartedAwayFromUi = !IsScreenPointBlocked(Mouse.current.position.ReadValue());
        }

        if (Mouse.current.leftButton.isPressed && mouseLookStartedAwayFromUi)
        {
            targetLookDelta += Mouse.current.delta.ReadValue() * mouseSensitivity * LookSensitivityScale;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            mouseLookStartedAwayFromUi = false;
        }
    }
#endif

    // Scripted glance for story beats: the view eases onto a point, holds, then the player has it back.
    private Vector3 focusPoint;
    private float focusUntil;

    public void SetYaw(float degrees)
    {
        yaw = degrees;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    public void FocusOn(Vector3 point, float seconds)
    {
        focusPoint = point;
        focusUntil = Time.time + seconds;
    }

    private void RotateView()
    {
        if (Time.time < focusUntil && cameraRoot != null)
        {
            Vector3 d = focusPoint - cameraRoot.position;
            float ease = 1f - Mathf.Exp(-4f * Time.deltaTime);
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ease);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, minPitch, maxPitch), ease);
            smoothLookDelta = targetLookDelta = Vector2.zero;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            return;
        }

        float smoothing = 1f - Mathf.Exp(-lookSmoothing * Time.deltaTime);
        smoothLookDelta = Vector2.Lerp(smoothLookDelta, targetLookDelta, smoothing);

        yaw += smoothLookDelta.x;
        pitch = Mathf.Clamp(pitch - smoothLookDelta.y, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (cameraRoot != null)
        {
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    private bool IsScreenPointBlocked(Vector2 screenPoint)
    {
        if (lookBlockers != null)
        {
            for (int i = 0; i < lookBlockers.Length; i++)
            {
                if (RectContainsScreenPoint(lookBlockers[i], screenPoint))
                {
                    return true;
                }
            }
        }

        if (movementJoystick != null && RectContainsScreenPoint(movementJoystick.RectTransform, screenPoint))
        {
            return true;
        }

        if (sprintButton != null && RectContainsScreenPoint(sprintButton.RectTransform, screenPoint))
        {
            return true;
        }

        return jumpButton != null && RectContainsScreenPoint(jumpButton.RectTransform, screenPoint);
    }

    private static bool RectContainsScreenPoint(RectTransform rectTransform, Vector2 screenPoint)
    {
        if (rectTransform == null || !rectTransform.gameObject.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = rectTransform.GetComponentInParent<Canvas>();
        Camera eventCamera = null;

        if (canvas != null)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                eventCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            else if (canvas.renderMode == RenderMode.WorldSpace)
            {
                eventCamera = Camera.main;
            }
        }

        return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPoint, eventCamera);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return angle > 180f ? angle - 360f : angle;
    }
}
