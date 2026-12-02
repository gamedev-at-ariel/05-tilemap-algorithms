using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Balance search: finds the chase speed of the guards for which a player who ignores the guards (NearestScrollBot)
 * leaves about TargetScrollsLeft scrolls on average, i.e. a harder game than the current one.
 *
 * The search is a bisection: a faster chase means more scrolls left, so if fewer scrolls than the target are left,
 * the speed should be higher, and otherwise lower.
 * Every chase speed is evaluated on the same seeds, so the differences between speeds
 * come from the speed itself and not from luck.
 *
 * Faster guards make the game harder for every player, so at the speed that was found,
 * the test also checks that a careful player (CarefulScrollBot) still usually wins.
 *
 * The test runs Iterations x GamesPerEvaluation + CarefulGames games: about a minute in the editor.
 * With so few games the result is only an illustration; for a real decision, use more games and iterations.
 * It is marked Explicit: "Run All" skips it; select it in the Test Runner and click "Run Selected".
 * It writes every evaluation to BalanceReports/chase-speed-search.csv.
 */
[Explicit, Category("BalanceSearch")]
public class ChaseSpeedSearchTest : CourierTestBase {
    const int GamesPerEvaluation = 5;   // Naive games per chase speed
    const int CarefulGames = 4;         // Careful games at the chase speed that was found (each is longer)
    const float MaxGameSeconds = 300f;

    // The design target for the naive bot: about 3 of the 5 scrolls left (today it is about 2).
    const float TargetScrollsLeft = 3.5f;
    const float Tolerance = 0.25f;

    // The design target for the careful bot: it should still usually win.
    const float MinCarefulWinRate = 0.7f;

    const float MinChaseSpeed = 2f;   // In tiles per second: the current chase speed (and the patrol speed). The player's speed is 4.
    const float MaxChaseSpeed = 4f;   // The player's speed
    const int Iterations = 4;         // Each iteration halves the range: (4-2)/2^4 = 0.125 tiles per second

    // The bot changes between evaluations, so it is added in adjust and not in Configure.

    struct Evaluation {
        public string Bot;
        public float ChaseSpeed;
        public float AverageScrollsLeft;
        public float WinRate;
        public string Summary;
    }

    async Task<Evaluation> EvaluateAsync(string bot, System.Action<GameObject> addBot, float chaseSpeed, int games) {
        var results = new List<GameResult>();
        for (int seed = 1; seed <= games; seed++) {
            results.Add(await PlayAsync(seed, MaxGameSeconds, adjust: player => {
                addBot(player);
                foreach (var chaser in Object.FindObjectsByType<Chaser>(FindObjectsSortMode.None))
                    chaser.Speed = chaseSpeed;
            }));
        }
        var evaluation = new Evaluation {
            Bot = bot,
            ChaseSpeed = chaseSpeed,
            AverageScrollsLeft = AverageScrollsLeft(results),
            WinRate = WinRate(results),
            Summary = Summarize($"{bot}, chase speed {chaseSpeed:F2}", results),
        };
        Log(evaluation.Summary);
        return evaluation;
    }

    [Test, Timeout(int.MaxValue)]
    public async Task FindChaseSpeedForTargetScrollsLeft() {
        var evaluations = new List<Evaluation>();
        float low = MinChaseSpeed, high = MaxChaseSpeed;
        for (int i = 0; i < Iterations; i++) {
            float speed = (low + high) / 2;
            Log($"Bisection step {i + 1}/{Iterations}: chase speed between {low:F3} and {high:F3}; trying {speed:F3}");
            var evaluation = await EvaluateAsync("Naive bot", AddNearestScrollBot, speed, GamesPerEvaluation);
            evaluations.Add(evaluation);
            if (evaluation.AverageScrollsLeft < TargetScrollsLeft) {
                low = speed;    // Too easy: the guards should be faster
                Log($"{evaluation.AverageScrollsLeft:F2} scrolls left < {TargetScrollsLeft:F2}: too easy, faster guards are needed");
            } else {
                high = speed;   // Too hard, or exactly right
                Log($"{evaluation.AverageScrollsLeft:F2} scrolls left >= {TargetScrollsLeft:F2}: hard enough, try slower guards");
            }
        }

        var best = evaluations.OrderBy(e => Mathf.Abs(e.AverageScrollsLeft - TargetScrollsLeft)).First();
        Log($"Checking the careful bot at chase speed {best.ChaseSpeed:F3}");
        var careful = await EvaluateAsync("Careful bot", AddCarefulScrollBot, best.ChaseSpeed, CarefulGames);
        evaluations.Add(careful);

        string csvPath = WriteCsv("chase-speed-search.csv", "Bot,ChaseSpeed,AverageScrollsLeft,WinRate",
            evaluations.Select(e => string.Join(",",
                e.Bot,
                e.ChaseSpeed.ToString("F3", CultureInfo.InvariantCulture),
                e.AverageScrollsLeft.ToString("F2", CultureInfo.InvariantCulture),
                e.WinRate.ToString("F2", CultureInfo.InvariantCulture))));
        Log("All evaluations: " + csvPath);

        string verdict = $"Best chase speed: {best.ChaseSpeed:F2} tiles per second. " +
            $"Naive bot: {best.AverageScrollsLeft:F2} scrolls left on average (target {TargetScrollsLeft:F2} ± {Tolerance:F2}). " +
            $"Careful bot: win rate {careful.WinRate:P0} (target at least {MinCarefulWinRate:P0}).";
        Log(verdict);

        Assert.That(best.AverageScrollsLeft, Is.InRange(TargetScrollsLeft - Tolerance, TargetScrollsLeft + Tolerance),
            verdict + " No chase speed in the range " + MinChaseSpeed + "-" + MaxChaseSpeed +
            " reaches the target: change the range, or tune another parameter, such as the watch radius.");
        Assert.That(careful.WinRate, Is.GreaterThanOrEqualTo(MinCarefulWinRate),
            verdict + " At this chase speed, the game is too hard also for a careful player.");
    }
}
