using FocusApp.Services;
using FocusApp.Tests.TestSupport;
using static FocusApp.Tests.TestSupport.RuleBuilder;

namespace FocusApp.Tests.Services;

public class RuleEngineTests : StorageTestBase
{
    static readonly Func<string, bool> AllLimited = _ => true;

    public RuleEngineTests() => RuleStore.BaseMinutes = 30;

    // ----- EarnedMinutes -----

    [Fact]
    public void EarnedMinutes_IsBase_WithoutRules()
    {
        Assert.Equal(30, RuleEngine.EarnedMinutes(Minutes(("com.duo", 100))));
    }

    [Fact]
    public void EarnedMinutes_AddsReward_WhenThresholdIsReachedExactly()
    {
        Store(Rule("com.duo", 15, 45));

        Assert.Equal(75, RuleEngine.EarnedMinutes(Minutes(("com.duo", 15))));
    }

    [Fact]
    public void EarnedMinutes_NoReward_OneMillisecondBeforeThreshold()
    {
        Store(Rule("com.duo", 15, 45));
        var usage = new Dictionary<string, long> { ["com.duo"] = 15 * 60_000 - 1 };

        Assert.Equal(30, RuleEngine.EarnedMinutes(usage));
    }

    [Fact]
    public void EarnedMinutes_NoReward_WhenTrainingAppWasNotUsed()
    {
        Store(Rule("com.duo", 15, 45));

        Assert.Equal(30, RuleEngine.EarnedMinutes(Minutes(("com.game", 120))));
    }

    [Fact]
    public void EarnedMinutes_SumsAllFulfilledTiersAndApps()
    {
        Store(Rule("com.duo", 15, 45), Rule("com.duo", 60, 20), Rule("com.duo", 90, 100), Rule("com.run", 30, 10));

        var earned = RuleEngine.EarnedMinutes(Minutes(("com.duo", 61), ("com.run", 30)));

        Assert.Equal(30 + 45 + 20 + 10, earned);
    }

    [Fact]
    public void EarnedMinutes_UsesCurrentBaseBudget()
    {
        RuleStore.BaseMinutes = 0;

        Assert.Equal(0, RuleEngine.EarnedMinutes(Minutes()));
    }

    // ----- Remaining -----

    [Fact]
    public void Remaining_IsBase_WithoutUsage()
    {
        Assert.Equal(TimeSpan.FromMinutes(30), RuleEngine.Remaining(Minutes(), AllLimited));
    }

    [Fact]
    public void Remaining_SubtractsTimeInLimitedApps()
    {
        var remaining = RuleEngine.Remaining(Minutes(("com.game", 10), ("com.social", 5.5)), AllLimited);

        Assert.Equal(TimeSpan.FromMinutes(14.5), remaining);
    }

    [Fact]
    public void Remaining_IgnoresAppsThatAreNotLimited()
    {
        var remaining = RuleEngine.Remaining(
            Minutes(("com.game", 10), ("com.maps", 200)),
            pkg => pkg == "com.game");

        Assert.Equal(TimeSpan.FromMinutes(20), remaining);
    }

    [Fact]
    public void Remaining_NeverCountsTrainingApps_EvenIfLimited()
    {
        Store(Rule("com.duo", 15, 45));

        var remaining = RuleEngine.Remaining(Minutes(("com.duo", 20)), AllLimited);

        Assert.Equal(TimeSpan.FromMinutes(30 + 45), remaining);
    }

    [Fact]
    public void Remaining_IsNegative_WhenOverspent()
    {
        var remaining = RuleEngine.Remaining(Minutes(("com.game", 42)), AllLimited);

        Assert.Equal(TimeSpan.FromMinutes(-12), remaining);
    }

    [Fact]
    public void Remaining_IsZero_WhenBudgetIsExactlyUsed()
    {
        Assert.Equal(TimeSpan.Zero, RuleEngine.Remaining(Minutes(("com.game", 30)), AllLimited));
    }

    [Fact]
    public void Remaining_IncludesEarnedRewards()
    {
        Store(Rule("com.duo", 15, 45));

        var remaining = RuleEngine.Remaining(Minutes(("com.duo", 15), ("com.game", 50)), AllLimited);

        Assert.Equal(TimeSpan.FromMinutes(25), remaining);
    }

    [Fact]
    public void Remaining_AsksPlatformOnlyAboutNonTrainingApps()
    {
        Store(Rule("com.duo", 15, 45));
        var asked = new List<string>();

        RuleEngine.Remaining(Minutes(("com.duo", 1), ("com.game", 1)), pkg => { asked.Add(pkg); return true; });

        Assert.Equal(new[] { "com.game" }, asked);
    }

    // ----- Progress -----

    [Fact]
    public void Progress_IsEmpty_WithoutRules()
    {
        Assert.Empty(RuleEngine.Progress(Minutes(("com.duo", 10))));
    }

    [Fact]
    public void Progress_ReportsNearestUnmetRule()
    {
        Store(Rule("com.duo", 60, 20, "Duo"), Rule("com.duo", 15, 45, "Duo"));

        var p = Assert.Single(RuleEngine.Progress(Minutes(("com.duo", 20))));

        Assert.Equal("com.duo", p.Package);
        Assert.Equal("Duo", p.Name);
        Assert.Equal(20, p.UsedMinutes);
        Assert.NotNull(p.Next);
        Assert.Equal(60, p.Next.TriggerMinutes);
    }

    [Fact]
    public void Progress_NextIsLowestRule_WhenAppWasNotUsed()
    {
        Store(Rule("com.duo", 60, 20), Rule("com.duo", 15, 45));

        var p = Assert.Single(RuleEngine.Progress(Minutes()));

        Assert.Equal(0, p.UsedMinutes);
        Assert.Equal(15, p.Next?.TriggerMinutes);
    }

    [Fact]
    public void Progress_NextIsNull_WhenAllRulesAreMet()
    {
        Store(Rule("com.duo", 15, 45), Rule("com.duo", 60, 20));

        var p = Assert.Single(RuleEngine.Progress(Minutes(("com.duo", 60))));

        Assert.Null(p.Next);
    }

    [Fact]
    public void Progress_RoundsUsedMinutesDown()
    {
        Store(Rule("com.duo", 15, 45));

        var p = Assert.Single(RuleEngine.Progress(Minutes(("com.duo", 14.99))));

        Assert.Equal(14, p.UsedMinutes);
        Assert.Equal(15, p.Next?.TriggerMinutes);
    }

    [Fact]
    public void Progress_FollowsUserOrderOfTrainingApps()
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10));
        RuleStore.Move("com.b", -1);

        Assert.Equal(new[] { "com.b", "com.a" }, RuleEngine.Progress(Minutes()).Select(p => p.Package));
    }
}
