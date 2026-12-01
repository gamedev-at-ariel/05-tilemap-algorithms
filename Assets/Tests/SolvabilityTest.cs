using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Solvability test: test that the NearestScrollBot can solve the game when there are no guards.
 */
public class SolvabilityTest : CourierTestBase {
    const float MaxGameSeconds = 180f;

    protected override void Configure(GameObject player) {
        DestroyGuards();
        AddNearestScrollBot(player);
    }

    [Test]
    public async Task BotCollectsAllScrollsWhenThereAreNoGuards() {
        var result = await PlayAsync(seed: 1, MaxGameSeconds);

        Assert.IsTrue(result.Won, $"After {result.Seconds:F0} game-seconds, {result.ScrollsLeft} scrolls are still not collected");
        TestContext.WriteLine($"All scrolls collected in {result.Seconds:F1} game-seconds");
    }
}
