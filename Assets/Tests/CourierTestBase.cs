using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

/**
 * The result of one game.
 */
public struct GameResult {
    public int Seed;
    public bool Won;            // All scrolls were collected
    public bool Lost;           // No lives were left
    public bool TimedOut => !Won && !Lost;
    public float Seconds;       // Game-seconds from the start of the game until its end, or until the time limit
    public int Hits;            // How many times the player was caught
    public int LivesLeft;
    public int ScrollsLeft;
}

/**
 * Base class for the tests of the courier game.
 * PlayAsync plays one game, as fast as the CPU allows. The keyboard is turned off;
 * who controls the player (a bot, or nobody) is decided by the subclass, by overriding Configure.
 * The class also turns off Unity's logs during each test, and restores the global settings that a test may change.
 */
public abstract class CourierTestBase {
    protected const string SceneName = "israel-courier";
    protected const float FrameSeconds = 1f / 30;

    [SetUp]
    public void DisableLogs() {
        // The movers log every path they compute: with logs on, the tests are slower
        // and the logs bury the test output. TestContext.WriteLine is not affected.
        Debug.unityLogger.logEnabled = false;
    }

    [TearDown]
    public void RestoreGlobals() {
        Debug.unityLogger.logEnabled = true;
        Time.captureDeltaTime = 0;   // Back to the normal clock
        Time.timeScale = 1;          // EndScreen sets it to 0 when the game ends
    }

    /**
     * What is the same in all the games of this test class, e.g. which bot plays and whether there are guards.
     * Called with the player after the scene is loaded and before the game runs. By default, does nothing.
     */
    protected virtual void Configure(GameObject player) { }

    /**
     * Plays one game.
     * seed: the seed of UnityEngine.Random, which the guards use to decide when to stop and look around.
     * maxGameSeconds: the game is stopped after this number of game-seconds, if it did not end before.
     * adjust: optional; what changes from game to game, e.g. balance parameters. Called after Configure.
     */
    protected async Task<GameResult> PlayAsync(int seed, float maxGameSeconds, System.Action<GameObject> adjust = null) {
        Time.captureDeltaTime = FrameSeconds;   // Each frame advances exactly 1/30 game-second
        Time.timeScale = 1;
        Random.InitState(seed);
        await SceneManager.LoadSceneAsync(SceneName);

        var collector = Object.FindFirstObjectByType<Collector>();
        var player = collector.gameObject;
        var lives = player.GetComponent<Lives>();
        player.GetComponent<KeyboardMover>().enabled = false;
        Configure(player);
        adjust?.Invoke(player);

        var result = new GameResult { Seed = seed };
        collector.onAllCollected.AddListener(() => result.Won = true);
        lives.onHit.AddListener(() => result.Hits++);
        lives.onDeath.AddListener(() => { result.Hits++; result.Lost = true; });

        float startTime = Time.time;
        int maxFrames = Mathf.CeilToInt(maxGameSeconds / FrameSeconds);
        for (int frame = 0; frame < maxFrames && !result.Won && !result.Lost; frame++)
            await Awaitable.NextFrameAsync();

        result.Seconds = Time.time - startTime;   // EndScreen freezes the clock when the game ends
        result.LivesLeft = lives.Current;
        result.ScrollsLeft = collector.Remaining;
        Time.timeScale = 1;   // EndScreen sets it to 0 when the game ends
        return result;
    }

    // Building blocks for Configure and adjust:

    protected static void AddNearestScrollBot(GameObject player) {
        player.AddComponent<NearestScrollBot>();
    }

    protected static void DisableMouse(GameObject player) {
        player.GetComponent<ClickMover>().enabled = false;   // The player's TargetMover: disabling it also stops automatic walking
    }

    protected static void DestroyGuards() {
        foreach (var guard in Object.FindObjectsByType<Damager>(FindObjectsSortMode.None))
            Object.Destroy(guard.gameObject);   // Destroy also stops the guard's TargetMover loops
    }
}
