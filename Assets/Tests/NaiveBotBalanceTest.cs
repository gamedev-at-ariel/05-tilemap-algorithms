using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Balance test: the naive bot (NearestScrollBot, which ignores the guards) plays many games with the guards.
 * The only random element is when the guards stop to look around, so each seed gives a slightly different game.
 * The test reports the win rate and other measures, writes all games to a CSV file,
 * and checks that the win rate is in the target range.
 */
public class NaiveBotBalanceTest : CourierTestBase {
    const int Games = 20;
    const float MaxGameSeconds = 300f;

    // The design target: a player who ignores the guards should usually lose, but not always.
    const float MinWinRate = 0.1f;
    const float MaxWinRate = 0.3f;

    protected override void Configure(GameObject player) {
        AddNearestScrollBot(player);
    }

    [Test, Timeout(30 * 60 * 1000)]
    public async Task NaiveBotWinRateIsInTargetRange() {
        var results = new List<GameResult>();
        for (int seed = 1; seed <= Games; seed++)
            results.Add(await PlayAsync(seed, MaxGameSeconds));

        int wins = results.Count(r => r.Won);
        int losses = results.Count(r => r.Lost);
        int timeouts = results.Count(r => r.TimedOut);
        float winRate = wins / (float)Games;
        string summary =
            $"Naive bot, {Games} games: win rate {winRate:P0} ({wins} won, {losses} lost, {timeouts} timed out). " +
            $"Average hits per game: {results.Average(r => r.Hits):F2}. " +
            $"Average scrolls left: {results.Average(r => r.ScrollsLeft):F2}. " +
            (wins > 0 ? $"Average time of a win: {results.Where(r => r.Won).Average(r => r.Seconds):F1} game-seconds." : "");
        TestContext.WriteLine(summary);
        string csvPath = WriteCsv(results, "naive-bot.csv");
        TestContext.WriteLine("All games: " + csvPath);

        Assert.AreEqual(0, timeouts, $"{timeouts} games did not end within {MaxGameSeconds} game-seconds. " + summary);
        Assert.That(winRate, Is.InRange(MinWinRate, MaxWinRate), summary);
    }

    static string WriteCsv(List<GameResult> results, string fileName) {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BalanceReports"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        var lines = new List<string> { "Seed,Won,Lost,Seconds,Hits,LivesLeft,ScrollsLeft" };
        lines.AddRange(results.Select(r => string.Join(",",
            r.Seed, r.Won, r.Lost, r.Seconds.ToString("F1", CultureInfo.InvariantCulture), r.Hits, r.LivesLeft, r.ScrollsLeft)));
        File.WriteAllLines(path, lines);
        return path;
    }
}
