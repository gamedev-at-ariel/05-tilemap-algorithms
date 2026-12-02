using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

/**
 * A careful bot for tests: walks to the nearest scroll along a path that keeps at least avoidDistance
 * from every guard. The path is recomputed whenever the player or a guard moves.
 * If there is no such path right now (e.g. a guard is near the scroll), the bot steps away from the guards
 * if they are close, and otherwise waits for the guards to move.
 *
 * The bot computes the path itself, and gives the player's TargetMover one cell at a time:
 * the TargetMover's own BFS has an iteration limit (maxIterations), so it may fail to find long paths.
 */
[RequireComponent(typeof(TargetMover))]
public class CarefulScrollBot : MonoBehaviour {
    [Tooltip("The path keeps at least this distance (in cells) from every guard")]
    [SerializeField] float avoidDistance = 2f;

    [Tooltip("The search for a safe path gives up after this number of cells")]
    [SerializeField] int maxSearchedCells = 20000;

    private TargetMover mover;
    private Tilemap tilemap;
    private AllowedTiles allowedTiles;
    private readonly Dictionary<Vector3Int, bool> walkable = new();

    // The last decision, and what it was based on: it is recomputed only when something changed.
    private Vector3Int lastHere;
    private List<Vector3Int> lastGuards = new();
    private int lastScrollCount = -1;
    private Vector3Int next;

    static readonly Vector3Int[] directions = { Vector3Int.left, Vector3Int.right, Vector3Int.down, Vector3Int.up };

    private void Awake() {
        mover = GetComponent<TargetMover>();   // On the player, this is the ClickMover
    }

    private void Start() {
        tilemap = FindFirstObjectByType<Tilemap>();
        allowedTiles = FindFirstObjectByType<AllowedTiles>();
    }

    private void Update() {
        Vector3Int here = tilemap.WorldToCell(transform.position);
        var guards = FindObjectsByType<EnemyControllerStateMachine>(FindObjectsSortMode.None)
            .Select(guard => tilemap.WorldToCell(guard.transform.position)).ToList();
        var scrolls = new HashSet<Vector3Int>(FindObjectsByType<Collectible>(FindObjectsSortMode.None)
            .Where(collectible => !collectible.IsCollected)
            .Select(collectible => tilemap.WorldToCell(collectible.transform.position)));
        if (scrolls.Count == 0)
            return;

        if (here != lastHere || scrolls.Count != lastScrollCount || !guards.SequenceEqual(lastGuards)) {
            lastHere = here; lastScrollCount = scrolls.Count; lastGuards = guards;
            Vector3Int? step = FirstStepOfSafePath(here, scrolls, guards);
            if (step.HasValue)
                next = step.Value;
            else if (DistanceToNearestGuard(here, guards) < avoidDistance + 1)
                next = StepAway(here, guards);
            else
                next = here;   // Wait
        }
        mover.SetTarget(tilemap.GetCellCenterWorld(next));   // Every frame: also resumes walking after a respawn
    }

    /**
     * Breadth-first search from start to the nearest goal, only through cells that are at least avoidDistance from every guard.
     * Returns the first step of the path, or null if there is no such path.
     */
    private Vector3Int? FirstStepOfSafePath(Vector3Int start, HashSet<Vector3Int> goals, List<Vector3Int> guards) {
        var previous = new Dictionary<Vector3Int, Vector3Int> { [start] = start };
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(start);
        while (queue.Count > 0 && previous.Count < maxSearchedCells) {
            Vector3Int cell = queue.Dequeue();
            foreach (var direction in directions) {
                Vector3Int neighbor = cell + direction;
                if (previous.ContainsKey(neighbor) || !IsWalkable(neighbor) || DistanceToNearestGuard(neighbor, guards) < avoidDistance)
                    continue;
                previous[neighbor] = cell;
                if (goals.Contains(neighbor)) {
                    Vector3Int step = neighbor;   // Walk back to the cell right after start
                    while (previous[step] != start)
                        step = previous[step];
                    return step;
                }
                queue.Enqueue(neighbor);
            }
        }
        return null;
    }

    // The neighboring cell (or the current cell) that is farthest from the nearest guard.
    private Vector3Int StepAway(Vector3Int here, List<Vector3Int> guards) {
        Vector3Int best = here;
        float bestDistance = DistanceToNearestGuard(here, guards);
        foreach (var direction in directions) {
            Vector3Int neighbor = here + direction;
            if (!IsWalkable(neighbor))
                continue;
            float distance = DistanceToNearestGuard(neighbor, guards);
            if (distance > bestDistance) {
                bestDistance = distance;
                best = neighbor;
            }
        }
        return best;
    }

    private static float DistanceToNearestGuard(Vector3Int cell, List<Vector3Int> guards) {
        float nearest = float.PositiveInfinity;
        foreach (var guard in guards)
            nearest = Mathf.Min(nearest, Vector3Int.Distance(cell, guard));
        return nearest;
    }

    private bool IsWalkable(Vector3Int cell) {
        if (!walkable.TryGetValue(cell, out bool result)) {
            result = allowedTiles.Contains(tilemap.GetTile(cell));
            walkable[cell] = result;
        }
        return result;
    }
}
