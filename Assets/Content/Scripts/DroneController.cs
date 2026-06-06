using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Моторы (порядок: FL, FR, BL, BR)")]
    public Transform motorFL;
    public Transform motorFR;
    public Transform motorBL;
    public Transform motorBR;

    [Header("Физика полёта")]
    public float maxTotalThrust = 25f;
    public float throttleSpeed = 0.8f;
    public float pitchRollTorque = 4f;
    public float yawTorque = 2f;

    [Header("Стабилизация")]
    public float stabilizationStrength = 1.5f;
    public float dampingStrength = 2.5f;
    public float maxStabilizationTorque = 3f;

    [Header("Ограничения углов")]
    public float maxTiltAngle = 30f;
    public float tiltLimitSoftZone = 10f;

    [Header("Геймпад")]
    public float gamepadDeadzone = 0.1f;

    [Header("Ссылки")]
    public DroneSettings settings;
    public DroneMagnet droneMagnet;

    [Header("Состояние (только чтение)")]
    [Range(0f, 1f)]
    public float throttle = 0f;

    private Rigidbody rb;

    private float pitchInput;
    private float rollInput;
    private float yawInput;
    private float throttleInput;

    private float thrustFL, thrustFR, thrustBL, thrustBR;
    private float kbThrottleStored = 0f;

    private DroneMotor motorScriptFL, motorScriptFR,
                       motorScriptBL, motorScriptBR;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (motorFL) motorScriptFL = motorFL.GetComponent<DroneMotor>();
        if (motorFR) motorScriptFR = motorFR.GetComponent<DroneMotor>();
        if (motorBL) motorScriptBL = motorBL.GetComponent<DroneMotor>();
        if (motorBR) motorScriptBR = motorBR.GetComponent<DroneMotor>();
    }

    void Update()
    {
        ReadInput();
        AnimatePropellers();
    }

    void FixedUpdate()
    {
        ApplyThrust();
        ApplyTorques();
        ApplyStabilization();
    }

    // Коэффициент масштабирования сил
    float MassRatio()
    {
        if (droneMagnet == null) return 1f;
        return rb.mass / droneMagnet.baseDroneMass;
    }

    void ReadInput()
    {
        bool useKb = settings == null || settings.inputMode == InputMode.Keyboard;
        bool useGp = settings == null || settings.inputMode == InputMode.Gamepad;

        var kb = useKb ? Keyboard.current : null;
        var gamepad = useGp ? Gamepad.current : null;

        // ── Газ ───────────────────────────────────────────────────
        if (kb != null)
        {
            if (kb.spaceKey.isPressed)
                kbThrottleStored = Mathf.Clamp01(kbThrottleStored + throttleSpeed * Time.deltaTime);
            if (kb.leftShiftKey.isPressed)
                kbThrottleStored = Mathf.Clamp01(kbThrottleStored - throttleSpeed * Time.deltaTime);
        }

        float gpThrottle = 0f;
        if (gamepad != null)
        {
            float stickY = gamepad.leftStick.y.ReadValue();
            gpThrottle = Mathf.InverseLerp(-1f, 1f, stickY);
        }

        throttle = gamepad != null
            ? Mathf.Max(kbThrottleStored, gpThrottle)
            : kbThrottleStored;

        // ── Тангаж ────────────────────────────────────────────────
        pitchInput = 0f;
        if (kb != null)
        {
            if (kb.wKey.isPressed) pitchInput = 1f;
            if (kb.sKey.isPressed) pitchInput = -1f;
        }
        if (gamepad != null)
        {
            float stickY = gamepad.rightStick.y.ReadValue();
            if (Mathf.Abs(stickY) > gamepadDeadzone)
                pitchInput = Mathf.Clamp(pitchInput + stickY, -1f, 1f);
        }

        // ── Крен ──────────────────────────────────────────────────
        rollInput = 0f;
        if (kb != null)
        {
            if (kb.dKey.isPressed) rollInput = 1f;
            if (kb.aKey.isPressed) rollInput = -1f;
        }
        if (gamepad != null)
        {
            float stickX = gamepad.rightStick.x.ReadValue();
            if (Mathf.Abs(stickX) > gamepadDeadzone)
                rollInput = Mathf.Clamp(rollInput + stickX, -1f, 1f);
        }

        // ── Рыскание ──────────────────────────────────────────────
        yawInput = 0f;
        if (kb != null)
        {
            if (kb.eKey.isPressed) yawInput = 1f;
            if (kb.qKey.isPressed) yawInput = -1f;
        }
        if (gamepad != null)
        {
            float stickX = gamepad.leftStick.x.ReadValue();
            if (Mathf.Abs(stickX) > gamepadDeadzone)
                yawInput = Mathf.Clamp(yawInput + stickX, -1f, 1f);
        }

        if (throttle <= 0f)
        {
            pitchInput = 0f;
            rollInput = 0f;
            yawInput = 0f;
        }
    }

    void ApplyThrust()
    {
        float b = throttle;

        thrustFL = Mathf.Clamp01(b + rollInput * 0.25f - pitchInput * 0.25f - yawInput * 0.25f);
        thrustFR = Mathf.Clamp01(b - rollInput * 0.25f - pitchInput * 0.25f + yawInput * 0.25f);
        thrustBL = Mathf.Clamp01(b + rollInput * 0.25f + pitchInput * 0.25f + yawInput * 0.25f);
        thrustBR = Mathf.Clamp01(b - rollInput * 0.25f + pitchInput * 0.25f - yawInput * 0.25f);

        Vector3 up = transform.up;
        float quarter = maxTotalThrust * 0.25f;

        if (motorFL) rb.AddForceAtPosition(up * thrustFL * quarter, motorFL.position, ForceMode.Force);
        if (motorFR) rb.AddForceAtPosition(up * thrustFR * quarter, motorFR.position, ForceMode.Force);
        if (motorBL) rb.AddForceAtPosition(up * thrustBL * quarter, motorBL.position, ForceMode.Force);
        if (motorBR) rb.AddForceAtPosition(up * thrustBR * quarter, motorBR.position, ForceMode.Force);
    }

    void ApplyTorques()
    {
        if (throttle <= 0f) return;
        // Масштабируем момент рыскания по массе
        rb.AddRelativeTorque(Vector3.up * yawInput * yawTorque * MassRatio(), ForceMode.Force);
    }

    void ApplyStabilization()
    {
        if (throttle <= 0f) return;

        float tilt = Vector3.Angle(transform.up, Vector3.up);

        bool playerPitching = Mathf.Abs(pitchInput) > 0.05f;
        bool playerRolling = Mathf.Abs(rollInput) > 0.05f;

        float softStart = maxTiltAngle - tiltLimitSoftZone;
        float limitFactor = Mathf.SmoothStep(0f, 1f,
            Mathf.Clamp01((tilt - softStart) / tiltLimitSoftZone));

        bool stabilizePitch = !playerPitching || limitFactor > 0f;
        bool stabilizeRoll = !playerRolling || limitFactor > 0f;

        if (!stabilizePitch && !stabilizeRoll) return;

        Vector3 correctionAxis = Vector3.Cross(transform.up, Vector3.up);
        if (correctionAxis.magnitude < 0.001f) return;
        correctionAxis = correctionAxis.normalized;

        if (playerPitching && limitFactor < 0.01f)
        {
            correctionAxis = Vector3.ProjectOnPlane(correctionAxis, transform.right);
            if (correctionAxis.magnitude < 0.001f) return;
            correctionAxis = correctionAxis.normalized;
        }

        if (playerRolling && limitFactor < 0.01f)
        {
            correctionAxis = Vector3.ProjectOnPlane(correctionAxis, transform.forward);
            if (correctionAxis.magnitude < 0.001f) return;
            correctionAxis = correctionAxis.normalized;
        }

        float normalizedAngle = Mathf.Clamp01(tilt / maxTiltAngle);
        float baseFactor = Mathf.SmoothStep(0f, 1f, normalizedAngle);
        float returnFactor = Mathf.Lerp(baseFactor,
                                    Mathf.Max(baseFactor, limitFactor), limitFactor);

        float massRatio = MassRatio();
        Vector3 pTorque = correctionAxis * returnFactor * stabilizationStrength * massRatio;
        Vector3 angVel = rb.angularVelocity;
        Vector3 yawAngVel = Vector3.Project(angVel, Vector3.up);
        Vector3 tiltAngVel = angVel - yawAngVel;
        Vector3 dTorque = -tiltAngVel * dampingStrength * massRatio;

        Vector3 totalTorque = pTorque + dTorque;
        float maxTorque = maxStabilizationTorque * massRatio;
        if (totalTorque.magnitude > maxTorque)
            totalTorque = totalTorque.normalized * maxTorque;

        rb.AddTorque(totalTorque, ForceMode.Force);
    }

    void AnimatePropellers()
    {
        AnimateMotor(motorScriptFL, motorFL);
        AnimateMotor(motorScriptFR, motorFR);
        AnimateMotor(motorScriptBL, motorBL);
        AnimateMotor(motorScriptBR, motorBR);
    }

    void AnimateMotor(DroneMotor script, Transform motor)
    {
        if (script == null || motor == null) return;

        if (throttle <= 0f) { script.SetThrust(0f); return; }

        Vector3 local = transform.InverseTransformPoint(motor.position);

        float pitchContrib = -Mathf.Sign(local.z) * pitchInput * 0.25f;
        float rollContrib = -Mathf.Sign(local.x) * rollInput * 0.25f;
        float yawContrib = Mathf.Sign(local.x * local.z) * yawInput * 0.25f;

        float visualThrust = Mathf.Clamp01(throttle + pitchContrib + rollContrib + yawContrib);
        script.SetThrust(visualThrust);
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }

    public float GetThrottle() => throttle;
    public float GetAltitude() => transform.position.y;
    public Vector3 GetVelocity() => rb.linearVelocity;
}