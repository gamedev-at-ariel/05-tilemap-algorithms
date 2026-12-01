using Unity.Services.Analytics;
using UnityEngine;

public class RandomLevelCompleter : MonoBehaviour
{

    private AnalyticsContainer analyticsContainer;

    void Start()  {
        analyticsContainer = FindFirstObjectByType<AnalyticsContainer>().GetComponent<AnalyticsContainer>();

        SendRandomLevelCompletedEvent();
    }

    /**
     * Sends a random "level completed" event and flushes it immediately. 
     * For testing the custom event system.
     */
    public void SendRandomLevelCompletedEvent() {
        int currentLevel = Random.Range(1, 4); //Gets a random number from 1-3
        analyticsContainer .SendLevelCompletedEvent("level" + currentLevel);
        // You can call Events.Flush() to send the event immediately
        AnalyticsService.Instance.Flush();
    }
}
