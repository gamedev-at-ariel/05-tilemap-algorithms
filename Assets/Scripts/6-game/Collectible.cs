using UnityEngine;

/**
 * This component marks its object as something that a Collector can collect.
 * The object needs a trigger Collider2D.
 */
public class Collectible : MonoBehaviour {
    public bool IsCollected { get; private set; } = false;

    public void Collect() {
        IsCollected = true;   // Destroy takes effect only at the end of the frame, so we mark it first.
        Destroy(gameObject);
    }
}
