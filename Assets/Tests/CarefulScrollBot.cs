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
 * The path is found by the project's generic BFS, on a graph without the cells near the guards (SafeGraph).
 * The bot gives the player's TargetMover one cell at a time: the TargetMover's own path ignores the guards.
 */
[RequireComponent(typeof(TargetMover))]
public class CarefulScrollBot : MonoBehaviour {
    [Tooltip("The path keeps at least this distance (in cells) from every guard")]
    [SerializeField] float avoidDistance = 2f;

    [Tooltip("The search for a safe path gives up after this number of cells")]
    [SerializeField] int maxSearchedCells = 20000;

    private TargetMover mover;
    private Tilemap tilemap;
    private TilemapGraph map;

    // The last decision, and what it was based on: it is recomputed only when something changed.
    private Vector3Int lastHere;
    private List<Vector3Int> lastGuards = new();
    private int lastScrollCount = -1;
    private Vector3Int next;

    private void Awake() {
        mover = GetComponent<TargetMover>();   // On the player, this is the ClickMover
    }

    private void Start() {
        tilemap = FindFirstObjectByType<Tilemap>();
        map = new TilemapGraph(tilemap, FindFirstObjectByType<AllowedTiles>().Get());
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
            var path = BFS.GetPath(new SafeGraph(map, guards, avoidDistance, scrolls), here, SafeGraph.Goal, maxSearchedCells);
            if (path.Count >= 3)    // here, the next cell, ..., a scroll, Goal
                next = path[1];
            else if (DistanceToNearestGuard(here, guards) < avoidDistance + 1)
                next = StepAway(here, guards);
            else
                next = here;   // Wait
        }
        mover.SetTarget(tilemap.GetCellCenterWorld(next));   // Every frame: also resumes walking after a respawn
    }

    /**
     * The map as a graph (TilemapGraph), with two changes:
     * the cells near a guard are removed, and every scroll is connected to one extra node, Goal.
     * So a single BFS from the player to Goal finds the shortest safe path to the nearest scroll.
     */
    private class SafeGraph : IGraph<Vector3Int> {
        public static readonly Vector3Int Goal = new(int.MinValue, int.MinValue, 0);   // Not a cell of the map

        private readonly IGraph<Vector3Int> map;
        private readonly List<Vector3Int> guards;
        private readonly float avoidDistance;
        private readonly HashSet<Vector3Int> scrolls;

        public SafeGraph(IGraph<Vector3Int> map, List<Vector3Int> guards, float avoidDistance, HashSet<Vector3Int> scrolls) {
            this.map = map; this.guards = guards; this.avoidDistance = avoidDistance; this.scrolls = scrolls;
        }

        public IEnumerable<Vector3Int> Neighbors(Vector3Int cell) {
            if (scrolls.Contains(cell))
                yield return Goal;
            foreach (var neighbor in map.Neighbors(cell))
                if (DistanceToNearestGuard(neighbor, guards) >= avoidDistance)
                    yield return neighbor;
        }
    } // End of private class SafeGraph

    // The neighboring cell (or the current cell) that is farthest from the nearest guard.
    private Vector3Int StepAway(Vector3Int here, List<Vector3Int> guards) {
        Vector3Int best = here;
        float bestDistance = DistanceToNearestGuard(here, guards);
        foreach (var neighbor in map.Neighbors(here)) {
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
}
