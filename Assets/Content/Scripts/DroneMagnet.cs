using UnityEngine;
using UnityEngine.InputSystem;

public class DroneMagnet : MonoBehaviour
{
    [Header("Точка крепления")]
    public Transform magnetPoint;

    [Header("Параметры захвата")]
    public string pickupTag = "Magnetic";
    public float searchRadius = 3f;
    public float attachDistance = 0.2f;
    public float attractSpeed = 4f;

    [Header("Настройки")]
    public DroneSettings settings;

    public bool IsMagnetOn => isMagnetOn;
    public bool HasObject => attachedObject != null;
    public float AttachedMass => attachedObject != null ? attachedObject.mass : 0f;

    private Rigidbody droneRb;
    public float baseDroneMass;

    private bool isMagnetOn = false;
    private Rigidbody attachedObject = null;
    private Rigidbody targetObject = null;

    // Коллайдеры дрона — нужны для IgnoreCollision
    private Collider[] droneColliders;
    // Коллайдеры захваченного объекта
    private Collider[] attachedColliders;

    // FixedJoint создаётся при захвате и удаляется при отпускании
    private FixedJoint attachJoint;

    private bool ltWasPressed = false;

    void Awake()
    {
        droneRb = GetComponent<Rigidbody>();
        baseDroneMass = droneRb.mass;
        droneColliders = GetComponentsInChildren<Collider>();
    }

    void Update()
    {
        HandleInput();
    }

    void FixedUpdate()
    {
        if (attachedObject != null) return;

        if (!isMagnetOn)
        {
            if (targetObject != null)
            {
                targetObject.useGravity = true;
                targetObject = null;
            }
            return;
        }

        if (targetObject != null)
            ContinueAttraction();
        else
            SearchTarget();
    }

    void HandleInput()
    {
        bool useKb = settings == null || settings.inputMode == InputMode.Keyboard;
        bool useGp = settings == null || settings.inputMode == InputMode.Gamepad;

        var kb = useKb ? Keyboard.current : null;
        var gamepad = useGp ? Gamepad.current : null;

        bool toggle = false;

        if (kb != null && kb.tKey.wasPressedThisFrame)
            toggle = true;

        if (gamepad != null)
        {
            bool ltPressed = gamepad.leftTrigger.ReadValue() > 0.5f;
            if (ltPressed && !ltWasPressed) toggle = true;
            ltWasPressed = ltPressed;
        }
        else ltWasPressed = false;

        if (toggle)
        {
            isMagnetOn = !isMagnetOn;
            if (!isMagnetOn) ReleaseObject();
        }
    }

    void SearchTarget()
    {
        Collider[] cols = Physics.OverlapSphere(magnetPoint.position, searchRadius);
        Rigidbody best = null;
        float bestDist = float.MaxValue;

        foreach (var col in cols)
        {
            if (!col.CompareTag(pickupTag)) continue;

            Rigidbody rb = col.attachedRigidbody;
            if (rb == null || rb.isKinematic) continue;

            if (rb.position.y >= magnetPoint.position.y) continue;

            float d = Vector3.Distance(magnetPoint.position, rb.position);
            if (d < bestDist) { bestDist = d; best = rb; }
        }

        if (best != null)
        {
            targetObject = best;
            targetObject.useGravity = false;
        }
    }

    void ContinueAttraction()
    {
        if (targetObject == null) return;

        float dist = Vector3.Distance(magnetPoint.position, targetObject.position);
        if (dist > searchRadius * 1.5f)
        {
            targetObject.useGravity = true;
            targetObject = null;
            return;
        }

        Vector3 direction = magnetPoint.position - targetObject.position;
        targetObject.linearVelocity = direction.normalized * attractSpeed;
        targetObject.angularVelocity = Vector3.zero;

        if (dist <= attachDistance)
            AttachObject(targetObject);
    }

    void AttachObject(Rigidbody rb)
    {
        attachedObject = rb;
        targetObject = null;

        // Сбрасываем скорость и ставим объект точно на точку магнита
        attachedObject.linearVelocity = Vector3.zero;
        attachedObject.angularVelocity = Vector3.zero;
        attachedObject.transform.position = magnetPoint.position;
        attachedObject.transform.rotation = magnetPoint.rotation;

        // Игнорируем коллизию между дроном и объектом
        attachedColliders = attachedObject.GetComponentsInChildren<Collider>();
        foreach (var dc in droneColliders)
            foreach (var ac in attachedColliders)
                Physics.IgnoreCollision(dc, ac, true);

        // FixedJoint вешается на Rigidbody ДРОНА, не на magnetPoint
        // Якорь выставляется в локальных координатах дрона
        attachJoint = droneRb.gameObject.AddComponent<FixedJoint>();
        attachJoint.anchor = droneRb.transform.InverseTransformPoint(magnetPoint.position);
        attachJoint.connectedBody = attachedObject;
        attachJoint.breakForce = Mathf.Infinity;
        attachJoint.breakTorque = Mathf.Infinity;
        attachJoint.enableCollision = false;
        attachJoint.autoConfigureConnectedAnchor = true;

        droneRb.mass = baseDroneMass + attachedObject.mass;
    }

    void ReleaseObject()
    {
        if (attachedObject == null) return;

        // Удаляем FixedJoint с объекта дрона
        if (attachJoint != null)
        {
            Destroy(attachJoint);
            attachJoint = null;
        }

        // Восстанавливаем коллизию
        if (attachedColliders != null)
        {
            foreach (var dc in droneColliders)
                foreach (var ac in attachedColliders)
                    Physics.IgnoreCollision(dc, ac, false);
            attachedColliders = null;
        }

        attachedObject.useGravity = true;
        attachedObject.isKinematic = false;

        attachedObject.linearVelocity = droneRb.linearVelocity;
        attachedObject.angularVelocity = Vector3.zero;

        droneRb.mass = baseDroneMass;
        attachedObject = null;
    }

    void OnDrawGizmosSelected()
    {
        if (magnetPoint == null) return;
        Gizmos.color = isMagnetOn ? Color.red : Color.gray;
        Gizmos.DrawWireSphere(magnetPoint.position, searchRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(magnetPoint.position, attachDistance);
    }
}