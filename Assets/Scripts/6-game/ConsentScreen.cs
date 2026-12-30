using System;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UnityConsent;

/**
 * This component handles the two buttons of the consent scene, which is shown before the game.
 * Analytics starts only if the player agrees. In both cases, the same game is loaded.
 */
public class ConsentScreen : MonoBehaviour {
    [Tooltip("The scene to load after the player chooses")]
    [SerializeField] string gameScene = "israel-courier";

    [Tooltip("The object that contains the two buttons. It is hidden after the first click")]
    [SerializeField] GameObject buttons = null;

    public async void OnAgree() {
        buttons.SetActive(false);   // Starting the services takes time: do not let the player click again
        try {
            // Games in the editor are sent to a separate environment, so they do not mix with games of real players.
            // Both environments should exist in the Unity Dashboard.
            var options = new InitializationOptions();
            if (Application.isEditor) { // editor game
                options.SetEnvironmentName("development");
                UnityServices.ExternalUserId = "test-" + Guid.NewGuid();  // simulate different players
            } else {  // real game
                options.SetEnvironmentName("production");
            }
            await UnityServices.InitializeAsync(options);
            EndUserConsent.SetConsentState(new ConsentState {
                AnalyticsIntent = ConsentStatus.Granted
            });
        } catch (Exception e) {
            Debug.LogException(e);   // For example, there is no network: play without analytics
        }
        SceneManager.LoadScene(gameScene);
    }

    public void OnDecline() {
        buttons.SetActive(false);
        // The services are not started, so nothing is recorded. The refusal is also stated explicitly.
        EndUserConsent.SetConsentState(new ConsentState {
            AnalyticsIntent = ConsentStatus.Denied
        });
        SceneManager.LoadScene(gameScene);
    }
}
