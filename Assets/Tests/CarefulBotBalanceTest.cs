using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Balance test: the careful bot (CarefulScrollBot, which plans its path around the guards) plays many games.
 * Together with NaiveBotBalanceTest, it checks that skill matters:
 * a player who ignores the guards usually loses, while a careful player usually wins.
 */
public class CarefulBotBalanceTest : CourierTestBase {
    const int Games = 10;                // A careful game is longer: about 70 game-seconds. 10 games take under a minute.
    const float MaxGameSeconds = 300f;

    // The design target: a careful player should usually win.
    const float MinWinRate = 0.7f;

    protected override void Configure(GameObject player) {
        AddCarefulScrollBot(player);
    }

    [Test, Timeout(30 * 60 * 1000)]
    public async Task CarefulBotUsuallyWins() {
        var results = new List<GameResult>();
        for (int seed = 1; seed <= Games; seed++)
            results.Add(await PlayAsync(seed, MaxGameSeconds));

        string summary = Summarize("Careful bot", results);
        Log(summary);
        Log("All games: " + WriteGamesCsv("careful-bot.csv", results));

        Assert.That(WinRate(results), Is.GreaterThanOrEqualTo(MinWinRate), summary);
    }
}
