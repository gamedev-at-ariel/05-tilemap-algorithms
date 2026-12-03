using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/**
 * Records one line per frame describing the state of the game: time, physics time, the random state,
 * the player's position and lives, and each guard's position and state.
 * Used by DeterminismTest to find the first frame in which two games with the same seed differ.
 */
public class GameTracer : MonoBehaviour {
    public readonly List<string> Lines = new();

    private int frame = 0;
    private float startTime, startFixedTime;
    private Lives lives;

    private void Start() {
        startTime = Time.time;
        startFixedTime = Time.fixedTime;
        lives = GetComponent<Lives>();
    }

    private void LateUpdate() {
        var line = new StringBuilder();
        line.Append($"frame {frame++}: time {Time.time - startTime:F4}, fixed time {Time.fixedTime - startFixedTime:F4}, ");
        line.Append($"random {JsonUtility.ToJson(Random.state)}, ");
        line.Append($"player {Format(transform.position)} lives {lives.Current}");
        var guards = FindObjectsByType<EnemyControllerStateMachine>(FindObjectsSortMode.None).OrderBy(guard => guard.name);
        foreach (var guard in guards)
            line.Append($" | {guard.name} {Format(guard.transform.position)} {State(guard)}");
        Lines.Add(line.ToString());
    }

    private static string Format(Vector3 position) => $"({position.x:F1},{position.y:F1})";

    private static string State(EnemyControllerStateMachine guard) {
        if (guard.GetComponent<Chaser>().enabled) return "chase";
        if (guard.GetComponent<Rotator>().enabled) return "rotate";
        if (guard.GetComponent<Patroller>().enabled) return "patrol";
        return "none";
    }
}
