using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Idle player test: a player that does nothing must not be caught.
 * Catches level-design bugs such as a start point that is too close to a guard's patrol route.
 * Also serves as a first test, to check the testing framework itself.
 */
public class IdlePlayerTest : CourierTestBase {
    const float GameSeconds = 60f;

    protected override void Configure(GameObject player) {
        DisableMouse(player);   // No bot and no mouse: nobody moves the player
    }

    [Test]
    public async Task IdlePlayerIsNotCaught() {
        var result = await PlayAsync(seed: 1, GameSeconds);

        Assert.AreEqual(0, result.Hits, $"The idle player was hit {result.Hits} times in {result.Seconds:F0} game-seconds");
        Assert.IsTrue(result.TimedOut, "The game should not end when the player does nothing");
    }
}
