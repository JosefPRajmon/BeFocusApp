using FocusApp.Models;

namespace FocusApp.Tests.Models;

public class RuleTests
{
    [Fact]
    public void NewRules_GetUniqueIds()
    {
        Assert.NotEqual(new Rule().Id, new Rule().Id);
        Assert.NotEqual(Guid.Empty, new Rule().Id);
    }

    [Fact]
    public void ShortText_ShowsThresholdAndReward()
    {
        var rule = new Rule { TriggerMinutes = 15, RewardMinutes = 45 };

        Assert.Equal("≥ 15 min  →  +45 min", rule.ShortText);
    }

    [Fact]
    public void RuleGroup_KeepsNamePackageAndRules()
    {
        var r1 = new Rule { TriggerMinutes = 15 };
        var r2 = new Rule { TriggerMinutes = 60 };

        var group = new RuleGroup("Duo", "com.duo", new[] { r1, r2 });

        Assert.Equal("Duo", group.Name);
        Assert.Equal("com.duo", group.Package);
        Assert.Equal(new[] { r1, r2 }, group);
    }
}
