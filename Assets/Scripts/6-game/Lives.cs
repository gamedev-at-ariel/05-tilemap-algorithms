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

    [Tooltip("Invoked after every hit, with the object that hit. Invoked before onHit and onDeath, so this object is still where it was hit")]
    public UnityEvent<GameObject> onCaught = new();

    [Tooltip("Invoked after a hit, if there are lives left")]
    public UnityEvent onHit = new();

    [Tooltip("Invoked after a hit, if there are no lives left")]
    public UnityEvent onDeath = new();

    // Counts down rather than comparing with the clock: the clock loses precision as it grows,
    // so the same invulnerable time could end in different frames in different games.
    private float invulnerableLeft = 0;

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

    private void Update() {
        if (invulnerableLeft > 0)
            invulnerableLeft -= Time.deltaTime;
    }

    public void TakeHit(GameObject hitter) {
        if (lives <= 0 || invulnerableLeft > 0)
            return;
        lives--;
        invulnerableLeft = invulnerableSeconds;
        onCaught.Invoke(hitter);   // Before onHit, which returns the player to the start
        onLivesChanged.Invoke(lives);
        if (lives > 0)
            onHit.Invoke();
        else
            onDeath.Invoke();
    }
}
