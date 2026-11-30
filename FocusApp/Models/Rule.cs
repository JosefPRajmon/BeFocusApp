using System.Text.Json.Serialization;

namespace FocusApp.Models;

// "Pokud TriggerPackage dnes běžel alespoň TriggerMinutes, přidej RewardMinutes k limitu."
public class Rule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TriggerPackage { get; set; } = "";
    public string TriggerName { get; set; } = "";
    public int TriggerMinutes { get; set; }
    public int RewardMinutes { get; set; }

    [JsonIgnore]
    public string Text => $"{TriggerName} ≥ {TriggerMinutes} min  →  +{RewardMinutes} min";

    [JsonIgnore]
    public string ShortText => $"≥ {TriggerMinutes} min  →  +{RewardMinutes} min";
}

// Skupina pravidel pro jednu trénovací aplikaci (hlavička v seznamu)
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
