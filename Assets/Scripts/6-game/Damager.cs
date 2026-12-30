using UnityEngine;

/**
 * This component hits every object with a Lives component that touches its object.
 * The object needs a trigger Collider2D.
 */
public class Damager : MonoBehaviour {
    // "Stay" and not "Enter": if the other object is still here when its invulnerability ends, it is hit again.
    private void OnTriggerStay2D(Collider2D other) {
        if (other.TryGetComponent(out Lives lives))
            lives.TakeHit(gameObject);
    }
}
