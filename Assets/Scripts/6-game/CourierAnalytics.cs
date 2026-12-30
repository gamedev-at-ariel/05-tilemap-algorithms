using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

/**
 * This component listens to the events of the courier game, and records them in Unity Analytics.
 * It is the only component in this scene that knows about analytics.
 * If the player did not agree (see ConsentScreen), or if the scene was loaded directly, it records nothing.
 *
 * Every event and parameter should be defined in the Unity Dashboard, in the Event Manager,
 * with exactly the same name and type. Otherwise, Unity rejects the event.
 */
public class CourierAnalytics : MonoBehaviour {
    [SerializeField] Collector collector = null;
    [SerializeField] Lives lives = null;
    [SerializeField] Tilemap tilemap = null;

    [Tooltip("Sent with every event, for comparing two versions of the game")]
    [SerializeField] string gameVariant = "A";

    [Tooltip("Sent with every event, for telling humans from bots")]
    [SerializeField] string playerType = "human";

    // A "run" is one play of the game, from the loading of the scene until a win or a loss.
    private static int runNumber = 0;   // Static, so it survives the reload of the scene. Starts again when the game is reopened.
    private string runId;               // Different in every run. Connects the events of the same run.
    private float startTime;

    private void Start() {
        runId = Guid.NewGuid().ToString();
        startTime = Time.time;
        runNumber++;

        collector.onCollected.AddListener(SendScrollCollected);
        lives.onCaught.AddListener(SendPlayerCaught);
        collector.onAllCollected.AddListener(() => SendRunEnded("won"));
        lives.onDeath.AddListener(() => SendRunEnded("lost"));

        Send(new CustomEvent("runStarted") { { "runNumber", runNumber } });
    }

    private void SendScrollCollected(GameObject scroll) {
        Send(new CustomEvent("scrollCollected") {
            { "village", Village(scroll) },
            { "scrollsLeft", collector.Remaining }
        });
    }

    private void SendPlayerCaught(GameObject guard) {
        Vector3Int tile = tilemap.WorldToCell(lives.transform.position);
        Send(new CustomEvent("playerCaught") {
            { "village", Village(guard) },
            { "tileX", tile.x },
            { "tileY", tile.y },
            { "livesLeft", lives.Current },
            { "scrollsLeft", collector.Remaining }
        });
        Flush();
    }

    private void SendRunEnded(string result) {
        Send(new CustomEvent("runEnded") {
            { "result", result },
            { "livesLeft", lives.Current },
            { "scrollsLeft", collector.Remaining }
        });
        Flush();
    }

    // The number of the village, from the end of the object's name: "Guard3", "Scroll3" -> 3.
    private static int Village(GameObject o) => char.IsDigit(o.name[^1]) ? o.name[^1] - '0' : 0;

    private static bool IsActive => UnityServices.State == ServicesInitializationState.Initialized;

    private void Send(CustomEvent e) {
        if (!IsActive) return;
        e["runId"] = runId;
        e["runSeconds"] = Mathf.RoundToInt(Time.time - startTime);   // In game time: the tests run the game faster than real time
        e["playerType"] = playerType;
        e["gameVariant"] = gameVariant;
        AnalyticsService.Instance.RecordEvent(e);
    }

    // Events are uploaded once a minute. After an important event we upload immediately, in case the player closes the game.
    private static void Flush() {
        if (IsActive) AnalyticsService.Instance.Flush();
    }
}
