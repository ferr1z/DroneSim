using UnityEngine;
using UnityEngine.InputSystem;

public class DroneCamera : MonoBehaviour
{
    [Header("Цель")]
    public Transform drone;

    [Header("Камера от третьего лица")]
    public Vector3 thirdPersonOffset = new Vector3(0f, 2f, -4f);
    public float thirdPersonPositionSmoothing = 8f;
    public float thirdPersonRotationSmoothing = 5f;

    [Header("Камера от первого лица")]
    public Vector3 firstPersonOffset = new Vector3(0f, 0.05f, 0.3f);
    [Range(0f, 1f)]
    public float firstPersonStabilization = 0.15f;
    public float firstPersonRotationSmoothing = 10f;

    [Header("Наклон камеры (только FPV)")]
    public float cameraTiltSpeed = 60f;
    public float cameraTiltMaxUp = 30f;
    public float cameraTiltMaxDown = 60f;
    public float cameraTiltResetSpeed = 90f;

    [Header("Переключение")]
    public bool isFirstPerson = false;

    [Header("Настройки")]
    public DroneSettings settings;

    public float CameraTiltAngle => currentTiltAngle;

    private float tpCurrentYaw = 0f;
    private Quaternion fpCurrentRotation;
    private float currentTiltAngle = 0f;
    private bool isResettingTilt = false;
    private bool rtWasPressed = false;
    private bool rbWasPressed = false;

    void Awake()
    {
        if (drone != null)
        {
            tpCurrentYaw = drone.eulerAngles.y;
            fpCurrentRotation = drone.rotation;
        }
    }

    void LateUpdate()
    {
        if (drone == null) return;

        HandleInput();

        if (isFirstPerson)
            UpdateFirstPersonCamera();
        else
            UpdateThirdPersonCamera();
    }

    void HandleInput()
    {
        bool useKb = settings == null || settings.inputMode == InputMode.Keyboard;
        bool useGp = settings == null || settings.inputMode == InputMode.Gamepad;

        var kb = useKb ? Keyboard.current : null;
        var gamepad = useGp ? Gamepad.current : null;

        // ── Переключение режима камеры ─────────────────────────────
        bool switchCamera = false;

        if (kb != null && kb.vKey.wasPressedThisFrame)
            switchCamera = true;

        if (gamepad != null)
        {
            bool rtPressed = gamepad.rightTrigger.ReadValue() > 0.5f;
            if (rtPressed && !rtWasPressed) switchCamera = true;
            rtWasPressed = rtPressed;
        }
        else
        {
            rtWasPressed = false;
        }

        if (switchCamera)
        {
            isFirstPerson = !isFirstPerson;
            if (isFirstPerson)
                fpCurrentRotation = drone.rotation;
        }

        // ── Наклон камеры — только в FPV ──────────────────────────
        if (isFirstPerson)
        {
            bool resetTilt = false;

            if (kb != null && kb.mKey.wasPressedThisFrame)
                resetTilt = true;

            if (gamepad != null)
            {
                bool rbPressed = gamepad.rightShoulder.isPressed;
                if (rbPressed && !rbWasPressed) resetTilt = true;
                rbWasPressed = rbPressed;
            }
            else
            {
                rbWasPressed = false;
            }

            if (resetTilt) isResettingTilt = true;

            if (isResettingTilt)
            {
                currentTiltAngle = Mathf.MoveTowards(
                    currentTiltAngle, 0f, cameraTiltResetSpeed * Time.deltaTime);

                if (Mathf.Approximately(currentTiltAngle, 0f))
                {
                    currentTiltAngle = 0f;
                    isResettingTilt = false;
                }
            }
            else
            {
                float tiltInput = 0f;

                if (kb != null)
                {
                    if (kb.upArrowKey.isPressed) tiltInput = -1f;
                    if (kb.downArrowKey.isPressed) tiltInput = 1f;
                }

                if (gamepad != null)
                {
                    if (gamepad.dpad.up.isPressed) tiltInput = -1f;
                    if (gamepad.dpad.down.isPressed) tiltInput = 1f;
                }

                if (Mathf.Abs(tiltInput) > 0f)
                    isResettingTilt = false;

                currentTiltAngle += tiltInput * cameraTiltSpeed * Time.deltaTime;
                currentTiltAngle = Mathf.Clamp(currentTiltAngle,
                                                 -cameraTiltMaxUp, cameraTiltMaxDown);
            }
        }
        else
        {
            if (gamepad != null)
                rbWasPressed = gamepad.rightShoulder.isPressed;
        }
    }

    void UpdateThirdPersonCamera()
    {
        float targetYaw = drone.eulerAngles.y;
        tpCurrentYaw = Mathf.LerpAngle(tpCurrentYaw, targetYaw,
                                          thirdPersonRotationSmoothing * Time.deltaTime);

        Quaternion yawRotation = Quaternion.Euler(0f, tpCurrentYaw, 0f);
        Vector3 targetPos = drone.position + yawRotation * thirdPersonOffset;

        transform.position = Vector3.Lerp(transform.position, targetPos,
                                          thirdPersonPositionSmoothing * Time.deltaTime);
        transform.LookAt(drone.position + Vector3.up * 0.5f);
    }

    void UpdateFirstPersonCamera()
    {
        Quaternion targetRotation = drone.rotation;

        if (firstPersonStabilization > 0f)
        {
            Quaternion levelRotation = Quaternion.Euler(0f, drone.eulerAngles.y, 0f);
            targetRotation = Quaternion.Slerp(targetRotation, levelRotation,
                                              firstPersonStabilization);
        }

        fpCurrentRotation = Quaternion.Slerp(fpCurrentRotation, targetRotation,
                                             firstPersonRotationSmoothing * Time.deltaTime);

        Quaternion tiltRotation = Quaternion.AngleAxis(currentTiltAngle, Vector3.right);

        transform.position = drone.TransformPoint(firstPersonOffset);
        transform.rotation = fpCurrentRotation * tiltRotation;
    }
}