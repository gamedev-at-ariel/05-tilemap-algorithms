using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

/**
 * Determinism test: the same seed must give the same game.
 * Plays the same seed twice in a row, records the state of the game in every frame (GameTracer),
 * and reports the first frame in which the two games differ.
 */
public class DeterminismTest : CourierTestBase {
    const int Seed = 1;
    const float MaxGameSeconds = 60f;

    protected override void Configure(GameObject player) {
        AddNearestScrollBot(player);
    }

    async Task<List<string>> TraceAsync() {
        GameTracer tracer = null;
        await PlayAsync(Seed, MaxGameSeconds, adjust: player => tracer = player.AddComponent<GameTracer>());
        tracer.enabled = false;   // Stops recording: the next scene takes a different number of frames to load
        return tracer.Lines;
    }

    [Test]
    public async Task SameSeedGivesSameGame() {
        var first = await TraceAsync();
        var second = await TraceAsync();

        int frames = Mathf.Min(first.Count, second.Count);
        for (int frame = 0; frame < frames; frame++) {
            if (first[frame] != second[frame]) {
                for (int before = Mathf.Max(0, frame - 2); before < frame; before++)
                    Log("Same in both: " + first[before]);
                Log("First game:   " + first[frame]);
                Log("Second game:  " + second[frame]);
                Assert.Fail($"The two games with seed {Seed} differ from frame {frame} (see the output)");
            }
        }
        Assert.AreEqual(first.Count, second.Count, "The two games have the same frames, but one of them is longer");
        Log($"The two games with seed {Seed} are identical in all {frames} frames");
    }
}
