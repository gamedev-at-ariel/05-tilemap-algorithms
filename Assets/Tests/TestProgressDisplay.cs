using System.Collections.Generic;
using UnityEngine;

/**
 * Shows the latest progress messages of a test at the bottom of the Game view, while the test runs.
 * Useful when tests are shown to an audience: the Console may show the messages only when the test ends.
 * The object survives scene loads (each game loads the scene again), and the test destroys it at the end.
 */
public class TestProgressDisplay : MonoBehaviour {
    const int MaxLines = 6;
    const int FontSize = 18;

    private readonly Queue<string> lines = new();
    private GUIStyle style;

    public static TestProgressDisplay Create() {
        var gameObject = new GameObject("TestProgressDisplay");
        DontDestroyOnLoad(gameObject);
        return gameObject.AddComponent<TestProgressDisplay>();
    }

    public void Add(string line) {
        lines.Enqueue(line);
        while (lines.Count > MaxLines)
            lines.Dequeue();
    }

    private void OnGUI() {
        if (style == null) {   // GUI.skin can be used only inside OnGUI
            style = new GUIStyle(GUI.skin.box) { fontSize = FontSize, alignment = TextAnchor.UpperLeft, wordWrap = true };
            style.normal.textColor = Color.white;
        }
        float height = 16 + (FontSize + 6) * MaxLines;
        GUI.Box(new Rect(10, Screen.height - height - 10, Screen.width - 20, height), string.Join("\n", lines), style);
    }
}
