using UnityEngine;
using UnityEngine.Events;

/**
 * This component collects every Collectible that its object touches,
 * and reports how many Collectibles are left in the scene.
 * The object needs a Collider2D and a Rigidbody2D.
 */
public class Collector : MonoBehaviour {
    [Tooltip("Invoked with the number of Collectibles that are still not collected")]
    public UnityEvent<int> onRemainingChanged = new();

    [Tooltip("Invoked for each Collectible that is collected, with its object")]
    public UnityEvent<GameObject> onCollected = new();

    [Tooltip("Invoked once, when the last Collectible is collected")]
    public UnityEvent onAllCollected = new();

    private int remaining;
    public int Remaining => remaining;

    private void Start() {
        remaining = FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length;
        onRemainingChanged.Invoke(remaining);
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (!other.TryGetComponent(out Collectible collectible))  // collided with a non-collectible item.
            return;
        if (collectible.IsCollected)  // collided with a collectible item that was already collected but not destroyed yet.
            return; 
        collectible.Collect();
        remaining--;
        onCollected.Invoke(collectible.gameObject);
        onRemainingChanged.Invoke(remaining);
        if (remaining == 0)
            onAllCollected.Invoke();
    }
}
