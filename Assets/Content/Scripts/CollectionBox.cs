using UnityEngine;
using TMPro;

public class CollectionBox : MonoBehaviour
{
    [Header("Счётчик")]
    public TextMeshPro counterText;
    public string pickupTag = "Magnetic";

    [Header("Поворот к дрону")]
    public Transform drone;
    public float rotationSpeed = 5f;

    private int totalCount = 0;
    private int collectedCount = 0;

    public int TotalCount => totalCount;
    public int CollectedCount => collectedCount;

    void Start()
    {
        GameObject[] allObjects = GameObject.FindGameObjectsWithTag(pickupTag);
        totalCount = allObjects.Length;
        UpdateCounter();
    }

    void Update()
    {
        RotateCounterToDrone();
    }

    void RotateCounterToDrone()
    {
        if (counterText == null || drone == null) return;

        Vector3 direction = drone.position - counterText.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return;

        // Минус direction — текст смотрит от дрона, а не на дрон
        Quaternion targetRotation = Quaternion.LookRotation(-direction);
        counterText.transform.rotation = Quaternion.Slerp(
            counterText.transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    // Вызывается из TriggerZone.cs
    public void OnObjectEntered(Collider other)
    {
        if (!other.CompareTag(pickupTag)) return;

        CollectibleItem item = other.GetComponent<CollectibleItem>();
        if (item == null)
            item = other.GetComponentInParent<CollectibleItem>();
        if (item == null || item.IsCollected) return;

        item.Collect();
        collectedCount++;
        UpdateCounter();

        Rigidbody rb = other.attachedRigidbody;
        if (rb != null) rb.isKinematic = true;
        other.gameObject.SetActive(false);
    }

    void UpdateCounter()
    {
        if (counterText == null) return;
        counterText.text = $"{collectedCount}/{totalCount}";
    }
}