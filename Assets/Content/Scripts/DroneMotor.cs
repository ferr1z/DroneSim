using UnityEngine;

public class DroneMotor : MonoBehaviour
{
    [Tooltip("Дочерний объект пропеллер (Cylinder)")]
    public Transform propeller;

    [Tooltip("Направление вращения: 1 = по часовой, -1 = против")]
    public float rotationDirection = 1f;

    [Tooltip("Максимальная скорость вращения (градусов/сек)")]
    public float maxRotationSpeed = 3600f;

    [Tooltip("Ось вращения пропеллера в локальном пространстве объекта")]
    public Vector3 rotationAxis = Vector3.up;

    private float currentThrust = 0f;

    void Update()
    {
        if (propeller == null) return;

        float speed = currentThrust * maxRotationSpeed * rotationDirection;
        propeller.Rotate(rotationAxis.normalized, speed * Time.deltaTime, Space.Self);
    }

    public void SetThrust(float normalizedThrust)
    {
        currentThrust = Mathf.Clamp01(normalizedThrust);
    }
}