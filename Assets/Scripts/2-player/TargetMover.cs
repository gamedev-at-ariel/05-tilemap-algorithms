using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/**
 * This component moves its object towards a given target position.
 */
[RequireComponent(typeof(SnapToGrid))]
public class TargetMover: MonoBehaviour {
    [SerializeField] Tilemap tilemap = null;
    [SerializeField] AllowedTiles allowedTiles = null;

    [Tooltip("The speed by which the object moves towards the target, in meters (=grid units) per second")]
    [SerializeField] float speed = 2f;

    public float Speed {
        get => speed;
        set {
            if (value <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(value), "Speed must be positive");
            speed = value;
            timeBetweenSteps = 1 / speed;   // Takes effect from the next step, also if Start has already run
        }
    }

    [Tooltip("Maximum number of iterations before BFS algorithm gives up on finding a path")]
    [SerializeField] int maxIterations = 1000;

    [Tooltip("The target position in world coordinates")]
    [SerializeField] Vector3 targetInWorld;

    [Tooltip("The target position in grid coordinates")]
    [SerializeField] Vector3Int targetInGrid;

    // The current shortest path to the target, in grid coordinates.
    private List<Vector3Int> currentPathInGrid = null;

    protected bool atTarget = true;  // This property is set to "true" whenever the object has already found the target.


    SnapToGrid snapToGrid;
    private void Awake() {
        snapToGrid = GetComponent<SnapToGrid>();
    }

    public void SetTarget(Vector3 newTargetInWorld) {
        // A target is accepted if it is new, or if the mover is not moving now
        // (e.g. after SetNoTarget, setting the same target again resumes the movement).
        if (targetInWorld != newTargetInWorld || atTarget) {
            targetInWorld = newTargetInWorld;
            targetInGrid = tilemap.WorldToCell(targetInWorld);
            atTarget = false;
            currentPathInGrid = null;
        }
    }

    // Stop going towards target until a new target is set.
    public void SetNoTarget() {
        atTarget = true;
    }

    public Vector3 GetTarget() {
        return targetInWorld;
    }

    private TilemapGraph tilemapGraph = null;
    private float timeBetweenSteps;

    protected virtual void Start() {
        tilemapGraph = new TilemapGraph(tilemap, allowedTiles.Get());
        timeBetweenSteps = 1 / speed;
        MoveTowardsTheTarget();
    }

    async void MoveTowardsTheTarget() {
        for(;;) {
            // await Awaitable.WaitForSecondsAsync(timeBetweenSteps);
            // Wait by adding up the time of the frames, rather than with WaitForSecondsAsync, which compares with the clock:
            // the clock loses precision as it grows, so the same wait could end in different frames in different games.
            for (float waited = 0; waited < timeBetweenSteps; waited += Time.deltaTime)
                await Awaitable.NextFrameAsync();

            // The loop is tied to this object's lifetime: Unity's == returns true for a destroyed object.
            // Without this check, the loop would keep running after a scene reload, and access a destroyed object.
            // (This simple check is used instead of a cancellation token, so that the loop does not
            // depend on how Unity cancels Awaitable objects, which are pooled and reused.)
            if (this == null)
                return;
            if (enabled && !atTarget)
                MakeOneStepTowardsTheTarget();
        }
    }

    private void MakeOneStepTowardsTheTarget()
    {
        Vector3Int startNode = tilemap.WorldToCell(transform.position);
        if (currentPathInGrid == null || currentPathInGrid.Count==0 || currentPathInGrid[0] != startNode)
        {  // calculate new shortest path
            Vector3Int endNode = targetInGrid;
            currentPathInGrid = BFS.GetPath(tilemapGraph, startNode, endNode, maxIterations);
            //Debug.Log("new shortestPath = " + string.Join(" , ", currentPathInGrid));
            if (currentPathInGrid.Count == 0) {
                Debug.LogWarning($"No path found between {startNode} and {endNode}");
            }
        }
        if (currentPathInGrid.Count == 1) {
            //Debug.Log($"Found target");
            atTarget = true;
        } else if (currentPathInGrid.Count >= 2) { // currentPathInGrid contains both source and target.
            currentPathInGrid.RemoveAt(0);  // this was the current node
            Vector3Int nextNode = currentPathInGrid[0];  // this is the new node
            //transform.position = tilemap.GetCellCenterWorld(nextNode);
            snapToGrid.LogicalPosition = tilemap.GetCellCenterWorld(nextNode);
        }
    }
}
