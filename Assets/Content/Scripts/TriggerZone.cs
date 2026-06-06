using UnityEngine;

public class TriggerZone : MonoBehaviour
{
    // Ссылка на CollectionBox заполняется автоматически через родителя
    private CollectionBox collectionBox;

    void Awake()
    {
        collectionBox = GetComponentInParent<CollectionBox>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (collectionBox == null) return;
        collectionBox.OnObjectEntered(other);
    }
}