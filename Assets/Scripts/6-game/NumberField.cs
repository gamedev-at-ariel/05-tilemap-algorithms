using TMPro;
using UnityEngine;

/**
 * This component shows a number in a text field, using a format string such as "Lives: {0}".
 */
[RequireComponent(typeof(TMP_Text))]
public class NumberField : MonoBehaviour {
    [SerializeField] string format = "{0}";

    private TMP_Text text;

    private void Awake() {
        text = GetComponent<TMP_Text>();
    }

    public void SetNumber(int number) {
        text.text = string.Format(format, number);
    }
}
