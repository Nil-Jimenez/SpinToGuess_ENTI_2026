using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Windows;

public class CameraMovement : MonoBehaviour
{
    public bool firstPersonMode = false;

    [Header("Wheel Cam")]
    [SerializeField] private float maxYaw = 8f;
    [SerializeField] private float maxPitch = 5f;

    [SerializeField] private float smoothSpeed = 6f;
    [Range(0f, 0.5f)]
    [SerializeField] private float deadZone = 0.05f;

    [SerializeField] private CursorLockMode cursorMode = CursorLockMode.Confined;
    [SerializeField] private GameObject panel;

    [Header("First person")]
    [SerializeField] private Transform playerBody;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float maxLookAngle = 80f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private bool restoreFixedPoseOnExit = true;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private float jumpForce = 8f;


    private CursorLockMode previousLockState;
    private bool previousCursorVisible;

    public bool canMove;
    public Vector3 LookDirection;

    private Quaternion baseRotation;
    private Vector2 currentOffset;

    // first person
    private bool isFirstPerson;
    private CharacterController characterController;
    private float pitch;
    private float verticalVelocity;
    private Vector3 savedBodyPosition;
    private Quaternion savedBodyRotation;

    private InputSystem_Actions inputActions;
    private bool jumpRequested;

    private void Awake()
    {
        inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        inputActions.Player.Look.Enable();
        inputActions.Player.Move.Enable();
        inputActions.Player.Jump.Enable();
        inputActions.Player.Jump.performed += OnJumpPerformed;
    }

    private void OnDisable()
    {
        inputActions.Player.Look.Disable();
        inputActions.Player.Move.Disable();
        inputActions.Player.Jump.Disable();
        inputActions.Player.Jump.performed -= OnJumpPerformed;
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (isFirstPerson && canMove && Time.timeScale > 0f)
            jumpRequested = true;
    }

    void Start()
    {
        mouseSensitivity = PlayerPrefs.GetFloat(
            "MouseSensitivity",
            mouseSensitivity);

        canMove = true;
        baseRotation = transform.localRotation;

        Cursor.visible = true;
        Cursor.lockState = cursorMode;

    }

    void Update()
    {
        if (firstPersonMode != isFirstPerson)
        {
            if (firstPersonMode) EnterFirstPerson();
            else ExitFirstPerson();
        }

        if (!canMove || Time.timeScale <= 0) return;
        if (Mouse.current == null) return;

        if (isFirstPerson) UpdateFirstPerson();
        else UpdateFixedCamera();
    }


    private void UpdateFixedCamera()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 normalized = new Vector2(
            mousePos.x / Screen.width,
            mousePos.y / Screen.height) * 2f - Vector2.one;
        normalized = Vector2.ClampMagnitude(normalized, 1f);

        normalized.x = ApplyDeadZone(normalized.x);
        normalized.y = ApplyDeadZone(normalized.y);

        Vector2 target = new Vector2(normalized.x * maxYaw, normalized.y * maxPitch);

        float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
        currentOffset = Vector2.Lerp(currentOffset, target, t);

        transform.localRotation = baseRotation * Quaternion.Euler(-currentOffset.y, currentOffset.x, 0f);
        LookDirection = transform.forward;
    }


    private void EnterFirstPerson()
    {
        if (playerBody == null) playerBody = transform.parent;
        if (playerBody == null)
        {
            firstPersonMode = false;
            return;
        }

        crosshair.SetActive(firstPersonMode);

        characterController = playerBody.GetComponent<CharacterController>();

        savedBodyPosition = playerBody.position;
        savedBodyRotation = playerBody.rotation;

        pitch = Mathf.DeltaAngle(0f, baseRotation.eulerAngles.x);
        currentOffset = Vector2.zero;
        verticalVelocity = 0f;

        isFirstPerson = true;
        SetCursorFree(!canMove);
    }

    private void ExitFirstPerson()
    {
        isFirstPerson = false;
        crosshair.SetActive(firstPersonMode);

        if (restoreFixedPoseOnExit && playerBody != null)
        {
            if (characterController != null) characterController.enabled = false;
            playerBody.SetPositionAndRotation(savedBodyPosition, savedBodyRotation);
            if (characterController != null) characterController.enabled = true;
        }

        ResetXrotation();
        Cursor.lockState = cursorMode;
        Cursor.visible = true;
    }

    private void UpdateFirstPerson()
    {
        float dt = Time.deltaTime;

        Vector2 look = inputActions.Player.Look.ReadValue<Vector2>() * mouseSensitivity;
        playerBody.Rotate(0f, look.x, 0f, Space.World);
        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        LookDirection = transform.forward;

        Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();

        Vector3 move = playerBody.right * input.x + playerBody.forward * input.y;
        move = Vector3.ClampMagnitude(move, 1f) * moveSpeed;

        if (characterController != null)
        {
            if (characterController.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;

                if (jumpRequested)
                {
                    verticalVelocity = jumpForce;
                    jumpRequested = false;
                }
            }
            else
            {
                jumpRequested = false;
            }

            verticalVelocity += gravity * dt;
            move.y = verticalVelocity;
            characterController.Move(move * dt);
        }
        else if (playerBody != null)
        {
            playerBody.position += move * dt;
        }
    }

    public void SetFirstPerson(bool value)
    {
        firstPersonMode = value;
    }

    // Calcula la posicoin y hacia donde mirara la camara
    public bool TryGetFirstPersonPose(Vector3 cameraLocalPosition, Vector3 target,
        float teleportDistance, out Vector3 bodyPosition, out Vector3 eye, out float yaw, out float lookPitch)
    {
        eye = bodyPosition = Vector3.zero;
        yaw = lookPitch = 0f;

        Transform body = playerBody != null ? playerBody : transform.parent;
        if (body == null || transform.parent == null) return false;

        Vector3 currentEye = transform.parent.TransformPoint(cameraLocalPosition);
        Vector3 offset = Quaternion.Inverse(body.rotation) * (currentEye - body.position);

        Vector3 direction = target - body.position;

        // Avanza en horizontal hacia el objetivo, sin llegar a pasarlo
        Vector3 flat = new Vector3(direction.x, 0f, direction.z);
        float step = Mathf.Min(teleportDistance, Mathf.Max(0f, flat.magnitude - 0.5f));
        bodyPosition = body.position + flat.normalized * step;

        direction = target - bodyPosition;
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        eye = bodyPosition + Quaternion.Euler(0f, yaw, 0f) * offset;

        direction = target - eye;
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        eye = bodyPosition + Quaternion.Euler(0f, yaw, 0f) * offset;

        direction = target - eye;
        float flatDistance = new Vector2(direction.x, direction.z).magnitude;
        lookPitch = -Mathf.Atan2(direction.y, flatDistance) * Mathf.Rad2Deg;
        lookPitch = Mathf.Clamp(lookPitch, -maxLookAngle, maxLookAngle);
        return true;
    }

    public void EnterFirstPersonLookingAt(Vector3 target, float teleportDistance = 0f)
    {
        canMove = true;
        firstPersonMode = true;

        if (!isFirstPerson) EnterFirstPerson();
        if (!isFirstPerson) return;

        if (!TryGetFirstPersonPose(transform.localPosition, target, teleportDistance,
                out Vector3 bodyPosition, out _, out float yaw, out float lookPitch))
            return;

        if (characterController != null) characterController.enabled = false;
        playerBody.SetPositionAndRotation(bodyPosition, Quaternion.Euler(0f, yaw, 0f));
        if (characterController != null) characterController.enabled = true;
        pitch = lookPitch;
        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        LookDirection = transform.forward;
        SetCursorFree(false);
    }

    private void SetCursorFree(bool free)
    {
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free;
    }


    public void onUI()
    {
        canMove = false;
        if (isFirstPerson) SetCursorFree(true);
    }

    public void onGame()
    {
        canMove = true;
        if (isFirstPerson) SetCursorFree(false);
    }

    public void onGrabWheel()
    {
        canMove = false;
        Cursor.visible = false;
    }

    public void onGrabWheelEnd()
    {
        StartCoroutine(EndSpinGrab());
    }

    private float ApplyDeadZone(float value)
    {
        if (Mathf.Abs(value) < deadZone) return 0f;
        return Mathf.Sign(value) * (Mathf.Abs(value) - deadZone) / (1f - deadZone);
    }

    public void ResetXrotation()
    {
        currentOffset = Vector2.zero;
        transform.localRotation = baseRotation;
    }

    public void SetBaseRotation(Quaternion newBase)
    {
        baseRotation = newBase;
    }


    public void OnPause()
    {
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        crosshair.SetActive(false);
    }

    public void OnResume()
    {
        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;
        crosshair.SetActive(isFirstPerson);
    }


    IEnumerator EndSpinGrab()
    {
        yield return new WaitForSeconds(0.5f);
        canMove = true;

        if (isFirstPerson)
        {
            SetCursorFree(false);
            yield break;
        }

        Cursor.visible = true;
        ResetXrotation();
        panel.SetActive(false);
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        mouseSensitivity = Mathf.Clamp(sensitivity, 0.01f, 1f);
    }
}