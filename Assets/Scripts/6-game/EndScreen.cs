using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/**
 * This component shows an end-of-game message, freezes the game, and restarts the scene when R is pressed.
 */
public class EndScreen : MonoBehaviour {
    [SerializeField] GameObject panel = null;
    [SerializeField] TMP_Text message = null;

    public bool IsShown => panel.activeSelf;

    private void Awake() {
        panel.SetActive(false);
    }

    public void Show(string text) {
        if (IsShown) return;  // The first end of the game wins
        message.text = text;
        panel.SetActive(true);
        Time.timeScale = 0;
    }

    private void Update() {
        if (IsShown && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
