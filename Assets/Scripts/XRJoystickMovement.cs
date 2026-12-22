using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves an XR Origin with the left stick and turns with the right stick.
/// VR: left stick moves, right stick turns/looks, and either stick click jumps.
/// Editor fallback: WASD move, jumpKey jump,
/// hold right mouse button to look around.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class XRJoystickMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField, Min(0f)] private float jumpHeight = 0.5f;
    [SerializeField, Min(0f)] private float turnSpeed = 120f;
    [SerializeField, Min(0f)] private float lookSpeed = 80f;
    [SerializeField] private Transform head;
    [SerializeField] private bool editorKeyboardFallback = true;
    [SerializeField] private Key jumpKey = Key.LeftShift;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.15f;

    private CharacterController characterController;
    private float verticalSpeed;
    private bool jumpButtonWasDown;
    private float pitch;
    private Vector2 rightStick;
    private InputAction leftMoveAction;
    private InputAction rightLookAction;
    private InputAction leftStickClickAction;
    private InputAction rightStickClickAction;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (head == null)
            head = GetComponentInChildren<Camera>()?.transform;

        leftMoveAction = CreateAction("XR Left Stick Move", "<XRController>{LeftHand}/{Primary2DAxis}", "Vector2");
        rightLookAction = CreateAction("XR Right Stick Look", "<XRController>{RightHand}/{Primary2DAxis}", "Vector2");
        leftStickClickAction = CreateAction("XR Left Stick Click Jump", "<XRController>{LeftHand}/{Primary2DAxisClick}", "Button");
        rightStickClickAction = CreateAction("XR Right Stick Click Jump", "<XRController>{RightHand}/{Primary2DAxisClick}", "Button");
    }

    private void OnEnable()
    {
        leftMoveAction?.Enable();
        rightLookAction?.Enable();
        leftStickClickAction?.Enable();
        rightStickClickAction?.Enable();
    }

    private void OnDisable()
    {
        leftMoveAction?.Disable();
        rightLookAction?.Disable();
        leftStickClickAction?.Disable();
        rightStickClickAction?.Disable();
    }

    private void OnDestroy()
    {
        leftMoveAction?.Dispose();
        rightLookAction?.Dispose();
        leftStickClickAction?.Dispose();
        rightStickClickAction?.Dispose();
    }

    private static InputAction CreateAction(string name, string binding, string expectedControl)
    {
        InputActionType type = expectedControl == "Button" ? InputActionType.Button : InputActionType.Value;
        var action = new InputAction(name, type, expectedControlType: expectedControl);
        action.AddBinding(binding);
        return action;
    }

    private void Update()
    {
        if (characterController == null || !characterController.enabled)
            return;

        UpdateMouseLook();

        Vector2 input = leftMoveAction != null && leftMoveAction.enabled
            ? leftMoveAction.ReadValue<Vector2>()
            : Vector2.zero;
        if (input.sqrMagnitude < 0.01f && editorKeyboardFallback && Application.isEditor)
            input = ReadKeyboardMove();

        input = Vector2.ClampMagnitude(input, 1f);
        Transform directionSource = head != null ? head : transform;
        Vector3 forward = Vector3.ProjectOnPlane(directionSource.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(directionSource.right, Vector3.up).normalized;
        Vector3 velocity = (forward * input.y + right * input.x) * moveSpeed;

        bool grounded = characterController.isGrounded;
        if (grounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        if (grounded && ConsumeJumpPress())
            verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalSpeed += gravity * Time.deltaTime;

        velocity.y = verticalSpeed;
        characterController.Move(velocity * Time.deltaTime);

        rightStick = rightLookAction != null && rightLookAction.enabled
            ? rightLookAction.ReadValue<Vector2>()
            : Vector2.zero;
        float yaw = rightStick.x * turnSpeed * Time.deltaTime;
        if (Mathf.Abs(yaw) > 0.001f)
        {
            Vector3 pivot = head != null ? head.position : transform.position;
            transform.RotateAround(pivot, Vector3.up, yaw);
        }
    }

    private void LateUpdate()
    {
        // Apply pitch after XR tracking updates the camera rotation this frame.
        if (head == null)
            return;

        if (Mathf.Abs(rightStick.y) >= 0.01f)
            pitch = Mathf.Clamp(pitch - rightStick.y * lookSpeed * Time.deltaTime, -80f, 80f);

        Quaternion trackedLocalRotation = head.localRotation;
        head.localRotation = Quaternion.AngleAxis(pitch, Vector3.right) * trackedLocalRotation;
    }

    // Editor only: hold right mouse button and move the mouse to look around.
    private void UpdateMouseLook()
    {
        if (!editorKeyboardFallback || !Application.isEditor)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.isPressed)
            return;

        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(0f, delta.x, 0f, Space.World);

        if (head != null)
        {
            pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    // True only on the frame the jump input goes down (no holding to bunny-hop).
    private bool ConsumeJumpPress()
    {
        bool down = IsJumpDown();
        bool pressed = down && !jumpButtonWasDown;
        jumpButtonWasDown = down;
        return pressed;
    }

    private bool IsJumpDown()
    {
        // Grip buttons refill the selected extinguisher; use stick clicks to jump.
        if ((rightStickClickAction != null && rightStickClickAction.enabled && rightStickClickAction.IsPressed()) ||
            (leftStickClickAction != null && leftStickClickAction.enabled && leftStickClickAction.IsPressed()))
            return true;

        Keyboard keyboard = Keyboard.current;
        return editorKeyboardFallback && Application.isEditor
            && keyboard != null && keyboard[jumpKey].isPressed;
    }

    private static Vector2 ReadKeyboardMove()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
    }

}
