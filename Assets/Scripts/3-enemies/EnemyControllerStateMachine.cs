using UnityEngine;

/**
 * This component patrols between given points, chases a given target object when it sees it, and rotates from time to time.
 */
[RequireComponent(typeof(Patroller))]
[RequireComponent(typeof(Chaser))]
[RequireComponent(typeof(Rotator))]
public class EnemyControllerStateMachine: StateMachine {
    [SerializeField] float radiusToWatch = 5f;
    [SerializeField] float probabilityToRotate = 0.2f;
    [SerializeField] float probabilityToStopRotating = 0.2f;

    public float RadiusToWatch { get => radiusToWatch; set => radiusToWatch = value; }

    // The two probabilities are per second: in each frame, the probability is multiplied by Time.deltaTime.
    public float ProbabilityToRotate { get => probabilityToRotate; set => probabilityToRotate = value; }
    public float ProbabilityToStopRotating { get => probabilityToStopRotating; set => probabilityToStopRotating = value; }

    // Each guard has its own random-number generator, so that its decisions do not depend on the order
    // in which Unity updates the guards (with one shared generator, the same numbers may go to different guards).
    // A test can set the seed, to replay the same game.
    private System.Random random = new();
    public int RandomSeed { set => random = new System.Random(value); }

    private Chaser chaser;
    private Patroller patroller;
    private Rotator rotator;

    private float DistanceToTarget() {
        return Vector3.Distance(transform.position, chaser.TargetObjectPosition());
    }

    private void Awake() {
        chaser = GetComponent<Chaser>();
        patroller = GetComponent<Patroller>();
        rotator = GetComponent<Rotator>();
        base
        .AddState(patroller)     // This would be the first active state.
        .AddState(chaser)
        .AddState(rotator)
        .AddTransition(patroller, () => DistanceToTarget()<=radiusToWatch,   chaser)
        .AddTransition(rotator,   () => DistanceToTarget()<=radiusToWatch,   chaser)
        .AddTransition(chaser,    () => DistanceToTarget() > radiusToWatch,  patroller)
        .AddTransition(rotator,   () => random.NextDouble() < probabilityToStopRotating * Time.deltaTime, patroller)
        .AddTransition(patroller, () => random.NextDouble() < probabilityToRotate       * Time.deltaTime, rotator)
        ;
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radiusToWatch);
    }
}


/**
 * 
 * NaiveBotAverageScrollsLeftIsInTargetRange (32.031s)
---
[Test 5s] Game 1 (seed 1): lost after 25 game-seconds, 2 scrolls left, 3 hits
[Test 9s] Game 2 (seed 2): lost after 24 game-seconds, 3 scrolls left, 3 hits
[Test 13s] Game 3 (seed 3): lost after 17 game-seconds, 3 scrolls left, 3 hits
[Test 17s] Game 4 (seed 4): lost after 28 game-seconds, 1 scrolls left, 3 hits
[Test 19s] Game 5 (seed 5): lost after 15 game-seconds, 4 scrolls left, 3 hits
[Test 23s] Game 6 (seed 6): lost after 28 game-seconds, 2 scrolls left, 3 hits
[Test 25s] Game 7 (seed 7): lost after 19 game-seconds, 2 scrolls left, 3 hits
[Test 28s] Game 8 (seed 8): lost after 23 game-seconds, 3 scrolls left, 3 hits
[Test 30s] Game 9 (seed 9): lost after 18 game-seconds, 3 scrolls left, 3 hits
[Test 32s] Game 10 (seed 10): lost after 24 game-seconds, 3 scrolls left, 3 hits
[Test 32s] Naive bot, 10 games: average scrolls left 2.60, win rate 0 % (0 won, 10 lost, 0 timed out), average hits per game 3.00.
[Test 32s] All games: C:\gamedev-code\05-tilemap-algorithms\BalanceReports\naive-bot.csv

*/