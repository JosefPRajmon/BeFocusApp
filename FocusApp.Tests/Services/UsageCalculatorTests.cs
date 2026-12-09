using FocusApp.Services;

namespace FocusApp.Tests.Services;

public class UsageCalculatorTests
{
    static UsageEvent Resume(string pkg, long t) => new(pkg, true, t);
    static UsageEvent Pause(string pkg, long t) => new(pkg, false, t);

    static long Time(Dictionary<string, long> totals, string pkg) => totals.GetValueOrDefault(pkg);

    // ----- Single app -----

    [Fact]
    public void NoEvents_GiveNoUsageAndNoForeground()
    {
        var (totals, foreground) = UsageCalculator.Compute([], now: 1000);

        Assert.Empty(totals);
        Assert.Null(foreground);
    }

    [Fact]
    public void ClosedSession_IsCountedFromResumeToPause()
    {
        var (totals, foreground) = UsageCalculator.Compute([Resume("a", 100), Pause("a", 400)], now: 1000);

        Assert.Equal(300, totals["a"]);
        Assert.Null(foreground);
    }

    [Fact]
    public void SessionsOfTheSameApp_AreSummed()
    {
        var (totals, _) = UsageCalculator.Compute(
            [Resume("a", 0), Pause("a", 100), Resume("a", 500), Pause("a", 550)], now: 1000);

        Assert.Equal(150, totals["a"]);
    }

    [Fact]
    public void OpenSession_IsCountedUntilNow_AndIsForeground()
    {
        var (totals, foreground) = UsageCalculator.Compute([Resume("a", 700)], now: 1000);

        Assert.Equal(300, totals["a"]);
        Assert.Equal("a", foreground);
    }

    [Fact]
    public void ClosedAndOpenSessions_OfTheSameApp_AreSummed()
    {
        var (totals, foreground) = UsageCalculator.Compute([Resume("a", 0), Pause("a", 100), Resume("a", 900)], now: 1000);

        Assert.Equal(200, totals["a"]);
        Assert.Equal("a", foreground);
    }

    [Fact]
    public void PauseWithoutResume_IsIgnored()
    {
        // The app was opened before the queried range (e.g. before midnight)
        var (totals, _) = UsageCalculator.Compute([Pause("a", 100), Resume("b", 200), Pause("b", 300)], now: 1000);

        Assert.False(totals.ContainsKey("a"));
        Assert.Equal(100, totals["b"]);
    }

    [Fact]
    public void RepeatedResume_DoesNotLoseOrDoubleTime()
    {
        var (totals, _) = UsageCalculator.Compute([Resume("a", 100), Resume("a", 300), Pause("a", 400)], now: 1000);

        Assert.Equal(300, totals["a"]);
    }

    // ----- Several apps resumed at once (split screen, pop-up / minimized windows) -----

    [Fact]
    public void Foreground_IsTheMostRecentlyResumedOpenApp()
    {
        var (_, foreground) = UsageCalculator.Compute(
            [Resume("a", 100), Resume("b", 200), Resume("c", 300), Pause("c", 400)], now: 1000);

        Assert.Equal("b", foreground);
    }

    [Fact]
    public void AppLeftResumedInSmallWindow_StopsAccruingWhenAnotherAppOpens()
    {
        // Training app minimized to a floating window is never paused; the user switches to a game
        var (totals, foreground) = UsageCalculator.Compute([Resume("training", 0), Resume("game", 100)], now: 1000);

        Assert.Equal(100, Time(totals, "training"));
        Assert.Equal(900, Time(totals, "game"));
        Assert.Equal("game", foreground);
    }

    [Fact]
    public void LimitedAppInSmallWindow_IsNotChargedWhileUsingAnotherApp()
    {
        // Game minimized to a floating window stays resumed while the user goes home (launcher)
        var (totals, _) = UsageCalculator.Compute([Resume("game", 0), Resume("launcher", 200)], now: 1000);

        Assert.Equal(200, Time(totals, "game"));
        Assert.Equal(800, Time(totals, "launcher"));
    }

    [Fact]
    public void ClosingTheTopWindow_GivesTimeBackToTheAppBelow()
    {
        // A pop-up window over a full-screen app is opened and closed again
        var (totals, foreground) = UsageCalculator.Compute(
            [Resume("full", 0), Resume("popup", 100), Pause("popup", 300)], now: 1000);

        Assert.Equal(100 + 700, Time(totals, "full"));
        Assert.Equal(200, Time(totals, "popup"));
        Assert.Equal("full", foreground);
    }

    [Fact]
    public void PausingTheAppBelow_DoesNotChangeWhoIsInUse()
    {
        var (totals, foreground) = UsageCalculator.Compute(
            [Resume("a", 0), Resume("b", 100), Pause("a", 300), Pause("b", 600)], now: 1000);

        Assert.Equal(100, Time(totals, "a"));
        Assert.Equal(500, Time(totals, "b"));
        Assert.Null(foreground);
    }

    [Fact]
    public void ResumingAgain_BringsAnAppBackToUse()
    {
        // In split screen the user goes back to the first app, which reports a new resume
        var (totals, foreground) = UsageCalculator.Compute(
            [Resume("a", 0), Resume("b", 100), Resume("a", 400)], now: 1000);

        Assert.Equal(100 + 600, Time(totals, "a"));
        Assert.Equal(300, Time(totals, "b"));
        Assert.Equal("a", foreground);
    }

    [Fact]
    public void TotalTime_NeverExceedsElapsedTime()
    {
        var (totals, _) = UsageCalculator.Compute(
            [Resume("a", 0), Resume("b", 10), Resume("c", 20), Pause("b", 30), Resume("d", 40), Pause("a", 50)],
            now: 1000);

        Assert.Equal(1000, totals.Values.Sum());
    }

    [Fact]
    public void NoTime_IsCountedWhileNoAppIsResumed()
    {
        var (totals, _) = UsageCalculator.Compute(
            [Resume("a", 0), Pause("a", 100), Resume("b", 600), Pause("b", 700)], now: 1000);

        Assert.Equal(200, totals.Values.Sum());
    }

    // ----- A limited app and a training app open at the same time -----

    static UsageState WithRoles(UsageEvent[] events, long now = 1000) =>
        UsageCalculator.Compute(events, now, isLimited: p => p is "game" or "browser", isTraining: p => p == "training");

    [Fact]
    public void TrainingOverLimitedApp_EarnsNothing_AndStartsConflict()
    {
        // Browser open, training app opened in a floating window over it
        var state = WithRoles([Resume("browser", 0), Resume("training", 100)]);

        Assert.Equal(100, Time(state.Totals, "browser"));
        Assert.Equal(0, Time(state.Totals, "training"));
        Assert.Equal("training", state.Foreground);
        Assert.Equal(100, state.ConflictSince);
    }

    [Fact]
    public void LimitedAppOverTraining_IsCharged_AndStartsConflict()
    {
        var state = WithRoles([Resume("training", 0), Resume("game", 100)]);

        Assert.Equal(100, Time(state.Totals, "training"));
        Assert.Equal(900, Time(state.Totals, "game"));
        Assert.Equal("game", state.Foreground);
        Assert.Equal(100, state.ConflictSince);
    }

    [Fact]
    public void ClosingTheLimitedApp_EndsConflict_AndTrainingCountsAgain()
    {
        var state = WithRoles([Resume("browser", 0), Resume("training", 100), Pause("browser", 400)]);

        Assert.Equal(100, Time(state.Totals, "browser"));
        Assert.Equal(600, Time(state.Totals, "training"));
        Assert.Null(state.ConflictSince);
    }

    [Fact]
    public void NewConflict_StartsItsOwnTimer()
    {
        var state = WithRoles(
            [Resume("browser", 0), Resume("training", 100), Pause("browser", 200), Resume("game", 600)]);

        Assert.Equal(600, state.ConflictSince);
    }

    [Fact]
    public void ConflictKeepsItsStart_WhenAppsSwitchOnTop()
    {
        // Tapping between the two halves of a split screen does not reset the conflict
        var state = WithRoles([Resume("browser", 0), Resume("training", 100), Resume("browser", 300)]);

        Assert.Equal(100, state.ConflictSince);
        Assert.Equal(100 + 700, Time(state.Totals, "browser"));
        Assert.Equal(0, Time(state.Totals, "training"));
    }

    [Fact]
    public void TrainingNextToANeutralApp_IsNoConflict()
    {
        var state = WithRoles([Resume("maps", 0), Resume("training", 100)]);

        Assert.Null(state.ConflictSince);
        Assert.Equal(900, Time(state.Totals, "training"));
    }

    [Fact]
    public void TrainingAppMarkedLimited_IsTreatedAsTraining()
    {
        // The user switched the training app to "limited"; on its own it must not conflict with itself
        var state = UsageCalculator.Compute(
            [Resume("training", 0)], now: 1000, isLimited: _ => true, isTraining: p => p == "training");

        Assert.Null(state.ConflictSince);
        Assert.Equal(1000, Time(state.Totals, "training"));
    }

    [Fact]
    public void WithoutRoles_ThereIsNeverAConflict()
    {
        var state = UsageCalculator.Compute([Resume("browser", 0), Resume("training", 100)], now: 1000);

        Assert.Null(state.ConflictSince);
        Assert.Equal(900, Time(state.Totals, "training"));
    }

    [Fact]
    public void Roles_AreAskedOncePerPackage()
    {
        var asked = new List<string>();
        UsageCalculator.Compute(
            [Resume("a", 0), Pause("a", 10), Resume("a", 20), Resume("b", 30), Pause("b", 40)],
            now: 100,
            isLimited: p => { asked.Add("L:" + p); return false; },
            isTraining: p => { asked.Add("T:" + p); return false; });

        Assert.Equal(asked.Distinct().Count(), asked.Count);
    }
}
