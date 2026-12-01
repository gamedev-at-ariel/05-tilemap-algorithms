using UnityEngine;
using UnityEngine.Events;

/**
 * This component counts the lives of its object.
 * After each hit, the object is invulnerable for a short time.
 */
public class Lives : MonoBehaviour {
    [SerializeField] int lives = 3;

    [Tooltip("After a hit, the object cannot be hit again for this number of seconds")]
    [SerializeField] float invulnerableSeconds = 2f;

    [Tooltip("Invoked with the current number of lives, at start and after each hit")]
    public UnityEvent<int> onLivesChanged = new();

    [Tooltip("Invoked after a hit, if there are lives left")]
    public UnityEvent onHit = new();

    [Tooltip("Invoked after a hit, if there are no lives left")]
    public UnityEvent onDeath = new();

    private float invulnerableUntil = float.NegativeInfinity;

    public int Current {
        get => lives;
        set {
            lives = value;
            onLivesChanged.Invoke(lives);   // So that the displays show the new number
        }
    }

    public float InvulnerableSeconds { get => invulnerableSeconds; set => invulnerableSeconds = value; }

    private void Start() {
        onLivesChanged.Invoke(lives);
    }

    public void TakeHit() {
        if (lives <= 0 || Time.time < invulnerableUntil)
            return;
        lives--;
        invulnerableUntil = Time.time + invulnerableSeconds;
        onLivesChanged.Invoke(lives);
        if (lives > 0)
            onHit.Invoke();
        else
            onDeath.Invoke();
    }
}
