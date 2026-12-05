using FocusApp.Services;

namespace FocusApp.Tests.Services;

public class UsageCalculatorTests
{
    static UsageEvent Resume(string pkg, long t) => new(pkg, true, t);
    static UsageEvent Pause(string pkg, long t) => new(pkg, false, t);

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
    public void Foreground_IsTheMostRecentlyResumedOpenApp()
    {
        var (_, foreground) = UsageCalculator.Compute(
            [Resume("a", 100), Resume("b", 200), Resume("c", 300), Pause("c", 400)], now: 1000);

        Assert.Equal("b", foreground);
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
    public void SecondResumeWithoutPause_RestartsTheSession()
    {
        var (totals, _) = UsageCalculator.Compute([Resume("a", 100), Resume("a", 300), Pause("a", 400)], now: 1000);

        Assert.Equal(100, totals["a"]);
    }

    [Fact]
    public void InterleavedApps_AreCountedIndependently()
    {
        // Split screen / picture-in-picture: two apps resumed at the same time
        var (totals, foreground) = UsageCalculator.Compute(
            [Resume("a", 0), Resume("b", 100), Pause("a", 300), Pause("b", 600)], now: 1000);

        Assert.Equal(300, totals["a"]);
        Assert.Equal(500, totals["b"]);
        Assert.Null(foreground);
    }

    [Fact]
    public void ClosedAndOpenSessions_OfTheSameApp_AreSummed()
    {
        var (totals, foreground) = UsageCalculator.Compute([Resume("a", 0), Pause("a", 100), Resume("a", 900)], now: 1000);

        Assert.Equal(200, totals["a"]);
        Assert.Equal("a", foreground);
    }
}
