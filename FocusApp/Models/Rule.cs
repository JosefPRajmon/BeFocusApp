using System.Text.Json.Serialization;

namespace FocusApp.Models;

/// <summary>
/// A reward rule: "If <see cref="TriggerPackage"/> was used for at least <see cref="TriggerMinutes"/> today,
/// add <see cref="RewardMinutes"/> to the budget."
/// </summary>
public class Rule
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Package of the training app (e.g. a language-learning app).</summary>
    public string TriggerPackage { get; set; } = "";

    /// <summary>Display name of the training app, stored so it can be shown without querying Android.</summary>
    public string TriggerName { get; set; } = "";

    /// <summary>Minutes in the training app needed to fulfil the rule.</summary>
    public int TriggerMinutes { get; set; }

    /// <summary>Minutes added to today's budget once the rule is fulfilled.</summary>
    public int RewardMinutes { get; set; }

    /// <summary>Rule text without the app name, used under the app header on the rules page.</summary>
    [JsonIgnore]
    public string ShortText => $"≥ {TriggerMinutes} min  →  +{RewardMinutes} min";
}

/// <summary>Rules of a single training app (a header in the rules list).</summary>
public class RuleGroup : List<Rule>
{
    public string Name { get; }
    public string Package { get; }

    public RuleGroup(string name, string package, IEnumerable<Rule> items) : base(items)
    {
        Name = name;
        Package = package;
    }
}
