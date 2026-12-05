using FocusApp.Models;
using FocusApp.Services;
using FocusApp.Tests.TestSupport;
using static FocusApp.Tests.TestSupport.RuleBuilder;

namespace FocusApp.Tests.Services;

public class RuleStoreTests : StorageTestBase
{
    static List<string> GroupOrder() => RuleStore.LoadGrouped().Select(g => g.Key).ToList();

    // ----- Base budget -----

    [Fact]
    public void BaseMinutes_DefaultsTo30()
    {
        Assert.Equal(30, RuleStore.BaseMinutes);
    }

    [Fact]
    public void BaseMinutes_IsPersisted()
    {
        RuleStore.BaseMinutes = 45;

        Assert.Equal(45, RuleStore.BaseMinutes);
        Assert.Equal(45, Prefs.Get("base_minutes", 0));
    }

    // ----- Load / Save -----

    [Fact]
    public void Load_IsEmpty_Initially()
    {
        Assert.Empty(RuleStore.Load());
    }

    [Fact]
    public void Save_ThenLoad_RoundTripsAllFields()
    {
        var rule = Rule("com.duo", 15, 45, "Duo");

        Store(rule);

        var loaded = Assert.Single(RuleStore.Load());
        Assert.Equal(rule.Id, loaded.Id);
        Assert.Equal("com.duo", loaded.TriggerPackage);
        Assert.Equal("Duo", loaded.TriggerName);
        Assert.Equal(15, loaded.TriggerMinutes);
        Assert.Equal(45, loaded.RewardMinutes);
    }

    [Fact]
    public void Save_DoesNotPersistComputedText()
    {
        Store(Rule("com.duo", 15, 45));

        Assert.DoesNotContain(nameof(global::FocusApp.Models.Rule.ShortText), Raw("rules_json"));
    }

    [Fact]
    public void Load_IsEmpty_WhenStoredDataIsCorrupt()
    {
        Prefs.Set("rules_json", "[{");

        Assert.Empty(RuleStore.Load());
    }

    // ----- Training apps -----

    [Fact]
    public void TriggerPackages_ContainsEachTrainingAppOnce()
    {
        Store(Rule("com.duo", 15, 45), Rule("com.duo", 60, 20), Rule("com.run", 30, 30));

        Assert.Equal(new HashSet<string> { "com.duo", "com.run" }, RuleStore.TriggerPackages());
    }

    [Fact]
    public void TriggerPackages_IsEmpty_WithoutRules()
    {
        Assert.Empty(RuleStore.TriggerPackages());
    }

    // ----- Grouping and order -----

    [Fact]
    public void LoadGrouped_GroupsByApp_AndSortsRulesByThreshold()
    {
        Store(Rule("com.duo", 60, 20), Rule("com.run", 30, 30), Rule("com.duo", 15, 45));

        var duo = RuleStore.LoadGrouped().Single(g => g.Key == "com.duo");

        Assert.Equal(new[] { 15, 60 }, duo.Select(r => r.TriggerMinutes));
    }

    [Fact]
    public void LoadGrouped_WithoutSavedOrder_KeepsOrderOfFirstAppearance()
    {
        Store(Rule("com.b", 10, 10), Rule("com.a", 10, 10), Rule("com.b", 20, 10), Rule("com.c", 10, 10));

        Assert.Equal(new[] { "com.b", "com.a", "com.c" }, GroupOrder());
    }

    [Fact]
    public void LoadGrouped_IsEmpty_WithoutRules()
    {
        Assert.Empty(RuleStore.LoadGrouped());
    }

    [Fact]
    public void Move_Down_SwapsWithNextApp()
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10), Rule("com.c", 10, 10));

        RuleStore.Move("com.a", +1);

        Assert.Equal(new[] { "com.b", "com.a", "com.c" }, GroupOrder());
    }

    [Fact]
    public void Move_Up_SwapsWithPreviousApp()
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10), Rule("com.c", 10, 10));

        RuleStore.Move("com.c", -1);

        Assert.Equal(new[] { "com.a", "com.c", "com.b" }, GroupOrder());
    }

    [Theory]
    [InlineData("com.a", -1)]   // first cannot go up
    [InlineData("com.c", +1)]   // last cannot go down
    [InlineData("com.x", +1)]   // unknown app
    public void Move_OutOfRange_DoesNothing(string pkg, int delta)
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10), Rule("com.c", 10, 10));

        RuleStore.Move(pkg, delta);

        Assert.Equal(new[] { "com.a", "com.b", "com.c" }, GroupOrder());
    }

    [Fact]
    public void Order_PutsNewTrainingAppsLast()
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10));
        RuleStore.Move("com.b", -1);                         // order: b, a

        var rules = RuleStore.Load();
        rules.Insert(0, Rule("com.new", 10, 10));            // first in storage, but not ordered yet
        RuleStore.Save(rules);

        Assert.Equal(new[] { "com.b", "com.a", "com.new" }, GroupOrder());
    }

    [Fact]
    public void Order_IgnoresAppsWhoseRulesWereDeleted()
    {
        Store(Rule("com.a", 10, 10), Rule("com.b", 10, 10), Rule("com.c", 10, 10));
        RuleStore.Move("com.c", -1);                         // order: a, c, b

        RuleStore.Save(RuleStore.Load().Where(r => r.TriggerPackage != "com.a").ToList());

        Assert.Equal(new[] { "com.c", "com.b" }, GroupOrder());
        RuleStore.Move("com.b", -1);                         // still works after the removal
        Assert.Equal(new[] { "com.b", "com.c" }, GroupOrder());
    }
}
