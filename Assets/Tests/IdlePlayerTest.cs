using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

/**
 * Idle player test: a player that does nothing must not be caught.
 * Catches level-design bugs such as a start point that is too close to a guard's patrol route.
 * Also serves as a first test, to check the testing framework itself.
 */
public class IdlePlayerTest {
    const string SceneName = "israel-courier";
    const float GameSeconds = 60f;
    const float FrameSeconds = 1f / 30;

    [SetUp]
    public void SetClock() {
        Time.captureDeltaTime = FrameSeconds;
        Random.InitState(1);
    }

    [TearDown]
    public void RestoreClock() {
        Time.captureDeltaTime = 0;
        Time.timeScale = 1;   // EndScreen sets it to 0 when the game ends
    }

    [Test]
    public async Task IdlePlayerIsNotCaught() {
        await SceneManager.LoadSceneAsync(SceneName);

        var lives = Object.FindFirstObjectByType<Lives>();
        Assert.IsNotNull(lives, "There is no Lives component in the scene");
        var player = lives.gameObject;
        player.GetComponent<KeyboardMover>().enabled = false;
        player.GetComponent<ClickMover>().enabled = false;

        int livesAtStart = lives.Current;
        int hits = 0;
        lives.onHit.AddListener(() => hits++);
        lives.onDeath.AddListener(() => hits++);

        int frames = Mathf.CeilToInt(GameSeconds / FrameSeconds);
        for (int frame = 0; frame < frames; frame++)
            await Awaitable.NextFrameAsync();

        Assert.AreEqual(0, hits, $"The idle player was hit {hits} times in {GameSeconds} game-seconds");
        Assert.AreEqual(livesAtStart, lives.Current);
    }
}