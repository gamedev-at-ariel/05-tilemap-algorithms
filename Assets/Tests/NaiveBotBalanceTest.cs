using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Balance test: the naive bot (NearestScrollBot, which ignores the guards) plays many games with the guards.
 * The only random element is when the guards stop to look around, so each seed gives a slightly different game.
 * The test reports the win rate and other measures, writes all games to a CSV file,
 * and checks that the average number of scrolls left at the end of a game is in the target range.
 * (The number of scrolls left is more informative than winning or losing: it shows how far the bot got.)
 */
public class NaiveBotBalanceTest : CourierTestBase {
    const int Games = 10;                // About 30 seconds in the editor
    const float MaxGameSeconds = 300f;

    // The design target: a player who ignores the guards should get far, but usually not collect all 5 scrolls.
    const float MinAverageScrollsLeft = 2f;
    const float MaxAverageScrollsLeft = 3f;

    protected override void Configure(GameObject player) {
        AddNearestScrollBot(player);
    }

    [Test, Timeout(30 * 60 * 1000)]
    public async Task NaiveBotAverageScrollsLeftIsInTargetRange() {
        var results = new List<GameResult>();
        for (int seed = 1; seed <= Games; seed++)
            results.Add(await PlayAsync(seed, MaxGameSeconds));

        string summary = Summarize("Naive bot", results);
        Log(summary);
        Log("All games: " + WriteGamesCsv("naive-bot.csv", results));

        int timeouts = results.Count(r => r.TimedOut);
        Assert.AreEqual(0, timeouts, $"{timeouts} games did not end within {MaxGameSeconds} game-seconds. " + summary);
        Assert.That(AverageScrollsLeft(results), Is.InRange(MinAverageScrollsLeft, MaxAverageScrollsLeft), summary);
    }
}
