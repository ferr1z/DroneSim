using UnityEngine;

public class CollectibleItem : MonoBehaviour
{
    public bool IsCollected { get; private set; } = false;

    public void Collect()
    {
        IsCollected = true;
    }
}