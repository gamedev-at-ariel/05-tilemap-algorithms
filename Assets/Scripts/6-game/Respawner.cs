using UnityEngine;

/**
 * This component returns its object to the position where it started.
 */
[RequireComponent(typeof(SnapToGrid))]
public class Respawner : MonoBehaviour {
    private Vector3 spawnPoint;
    private SnapToGrid snapToGrid;

    private void Awake() {
        snapToGrid = GetComponent<SnapToGrid>();
    }

    private void Start() {
        spawnPoint = transform.position;
    }

    public void Respawn() {
        snapToGrid.LogicalPosition = spawnPoint;
        if (TryGetComponent(out TargetMover targetMover)) {
            targetMover.SetNoTarget();  // Do not keep walking towards the target that was set before the respawn
        }
    }
}
