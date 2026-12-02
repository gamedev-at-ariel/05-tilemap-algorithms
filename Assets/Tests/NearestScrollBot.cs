using UnityEngine;

/**
 * A simple bot for tests: walks to the nearest scroll that is still in the scene, ignoring the guards.
 */
[RequireComponent(typeof(TargetMover))]
public class NearestScrollBot : MonoBehaviour {
    private TargetMover mover;
    private Collectible target;

    private void Awake() {
        mover = GetComponent<TargetMover>();   // On the player, this is the ClickMover, which extendsTargetMover
    }

    private void Update() {
        if (target == null || target.IsCollected)
            target = FindNearest();
        if (target != null)
            mover.SetTarget(target.transform.position);   // Every frame: also resumes walking after a respawn, which stops the mover
    }

    private Collectible FindNearest() {
        Collectible nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (var collectible in FindObjectsByType<Collectible>(FindObjectsSortMode.None)) {
            if (collectible.IsCollected) continue;
            float distance = Vector3.Distance(transform.position, collectible.transform.position);
            if (distance < nearestDistance) {
                nearestDistance = distance;
                nearest = collectible;
            }
        }
        return nearest;
    }
}