using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
 * During each test, the progress messages (see Log) are shown at the bottom of the Game view,
 * and the Console shows only these messages, errors and exceptions.
 * After each test, the class restores the global settings that a test may change.
 */
public abstract class CourierTestBase {
    protected const string SceneName = "israel-courier";

    // Each frame advances exactly this number of game-seconds. Larger frames make the tests faster,
    // but a frame must not be longer than the shortest step of a mover (the player: 1/4 second),
    // since a TargetMover makes at most one step per frame. 1/16 also divides 1/4 and 1/2 exactly.
    // 1/16 is also an integer power of 2, so can be stored exactly, so there are no floating-point rounding errors.
    protected const float FrameSeconds = 1f / 16;

    const string LogPrefix = "[Test ";
    private ILogHandler originalLogHandler;
    private float testStartTime;
    private int gamesPlayed;
    private TestProgressDisplay display;
    private float originalFixedDeltaTime;

    [SetUp]
    public void FilterLogs() {
        // The movers log every path they compute: these logs slow the tests and bury the progress messages.
        originalLogHandler = Debug.unityLogger.logHandler;
        Debug.unityLogger.logHandler = new OnlyTestMessages(originalLogHandler);
        testStartTime = Time.realtimeSinceStartup;
        gamesPlayed = 0;
        display = TestProgressDisplay.Create();
        originalFixedDeltaTime = Time.fixedDeltaTime;
    }

    [TearDown]
    public void RestoreGlobals() {
        if (originalLogHandler != null)
            Debug.unityLogger.logHandler = originalLogHandler;
        if (display != null)
            Object.Destroy(display.gameObject);
        Time.captureDeltaTime = 0;   // Back to the normal clock
        Time.fixedDeltaTime = originalFixedDeltaTime;
        Time.timeScale = 1;          // EndScreen sets it to 0 when the game ends
    }

    /**
     * A progress message, with the real time since the test started:
     * shown at the bottom of the Game view while the test runs, in the Console, and in the test output in the Test Runner.
     */
    protected void Log(string message) {
        string line = $"{LogPrefix}{Time.realtimeSinceStartup - testStartTime:F0}s] {message}";
        if (display != null)
            display.Add(line);
        Debug.Log(line);
    }

    // Passes on only the test's own messages, warnings that are not from the game, errors and exceptions.
    private class OnlyTestMessages : ILogHandler {
        private readonly ILogHandler inner;
        public OnlyTestMessages(ILogHandler inner) { this.inner = inner; }

        public void LogFormat(LogType logType, Object context, string format, params object[] args) {
            bool isTestMessage = args.Length > 0 && args[0] is string text && text.StartsWith(LogPrefix);
            if (isTestMessage || logType == LogType.Error || logType == LogType.Exception || logType == LogType.Assert)
                inner.LogFormat(logType, context, format, args);
        }

        public void LogException(System.Exception exception, Object context) {
            inner.LogException(exception, context);
        }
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
        Time.captureDeltaTime = FrameSeconds;   // Each frame advances exactly FrameSeconds game-seconds
        // Exactly one physics step per frame. Otherwise the physics steps (0.02 seconds) fall in different places
        // relative to the frames, depending on the time at which the game started, so collisions are checked at different times.
        Time.fixedDeltaTime = FrameSeconds;
        Time.timeScale = 1;
        await SceneManager.LoadSceneAsync(SceneName);
        // The seed is set only after the scene is loaded: loading takes a number of frames that depends on real time,
        // and in these frames the guards of the previous game keep drawing random numbers.
        Random.InitState(seed);
        // Each guard gets its own seed, in a fixed order (by name), so the same seed always gives the same guards.
        foreach (var guard in Object.FindObjectsByType<EnemyControllerStateMachine>(FindObjectsSortMode.None).OrderBy(g => g.name))
            guard.RandomSeed = Random.Range(int.MinValue, int.MaxValue);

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

        gamesPlayed++;
        string outcome = result.Won ? "won" : result.Lost ? "lost" : "timed out";
        Log($"Game {gamesPlayed} (seed {seed}): {outcome} after {result.Seconds:F0} game-seconds, " +
            $"{result.ScrollsLeft} scrolls left, {result.Hits} hits");
        return result;
    }

    // Building blocks for Configure and adjust:

    protected static void AddNearestScrollBot(GameObject player) {
        player.AddComponent<NearestScrollBot>();
    }

    protected static void AddCarefulScrollBot(GameObject player) {
        player.AddComponent<CarefulScrollBot>();
    }

    protected static void DisableMouse(GameObject player) {
        player.GetComponent<ClickMover>().enabled = false;   // The player's TargetMover: disabling it also stops automatic walking
    }
    protected static void DestroyGuards() {
        foreach (var guard in Object.FindObjectsByType<Damager>(FindObjectsSortMode.None))
            Object.Destroy(guard.gameObject);   // Destroy also stops the guard's TargetMover loops
    }




    // Measures of a list of games:

    protected static float WinRate(List<GameResult> results) => results.Count(r => r.Won) / (float)results.Count;
    protected static float AverageScrollsLeft(List<GameResult> results) => (float)results.Average(r => r.ScrollsLeft);

    protected static string Summarize(string title, List<GameResult> results) {
        var wins = results.Where(r => r.Won).ToList();
        return $"{title}, {results.Count} games: " +
            $"average scrolls left {AverageScrollsLeft(results):F2}, " +
            $"win rate {WinRate(results):P0} ({wins.Count} won, {results.Count(r => r.Lost)} lost, {results.Count(r => r.TimedOut)} timed out), " +
            $"average hits per game {results.Average(r => r.Hits):F2}" +
            (wins.Count > 0 ? $", average time of a win {wins.Average(r => r.Seconds):F1} game-seconds." : ".");
    }

    protected static string WriteGamesCsv(string fileName, List<GameResult> results) {
        return WriteCsv(fileName, "Seed,Won,Lost,Seconds,Hits,LivesLeft,ScrollsLeft",
            results.Select(r => string.Join(",",
                r.Seed, r.Won, r.Lost, r.Seconds.ToString("F1", CultureInfo.InvariantCulture), r.Hits, r.LivesLeft, r.ScrollsLeft)));
    }


    /**
     * Writes a CSV file to the folder BalanceReports in the project root (outside Assets, so Unity does not import it).
     * Returns the full path of the file.
     */
    protected static string WriteCsv(string fileName, string header, IEnumerable<string> rows) {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BalanceReports"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        var lines = new List<string> { header };
        lines.AddRange(rows);
        File.WriteAllLines(path, lines);
        return path;
    }
}
