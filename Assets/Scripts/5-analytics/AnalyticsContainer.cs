using UnityEngine;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine.UnityConsent;



/**
 * Unity Game Services Analytics container. 
 * Copied from Unity Tutorial: https://learn.unity.com/course/unity-analytics/tutorial/record-user-actions-with-analytics-events?version=6.3
 */
public class AnalyticsContainer : MonoBehaviour {

    async void Awake() {
        await UnityServices.InitializeAsync();
        GiveConsent(); //Get user consent according to various legislations
    }

    public void GiveConsent() {
        // This function should be called only if consent has been given by the user.
        EndUserConsent.SetConsentState(new ConsentState {
            AnalyticsIntent = ConsentStatus.Granted,
        });
        Debug.Log($"Consent has been provided. The SDK is now collecting data!");
    }

    public void SendLevelCompletedEvent(string levelName) {
        //Define Custom Parameters
        CustomEvent myEvent = new CustomEvent("levelCompleted") {
            { "levelName", levelName}
        };

        //The ‘levelCompleted’ event will get cached locally
        //and sent during the next scheduled upload, within 1 minute
        AnalyticsService.Instance.RecordEvent(myEvent);
    }
}
