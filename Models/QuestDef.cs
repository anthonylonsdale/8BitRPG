using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class QuestDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("autoStart")]
    public bool AutoStart { get; set; }

    [JsonPropertyName("objectives")]
    public List<ObjectiveDef> Objectives { get; set; } = new();

    [JsonPropertyName("nextQuestIds")]
    public List<string> NextQuestIds { get; set; } = new();

    [JsonPropertyName("rewards")]
    public QuestRewardDef Rewards { get; set; } = new();
}

public class ObjectiveDef
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("npcId")]
    public string? NpcId { get; set; }

    [JsonPropertyName("itemId")]
    public string? ItemId { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;

    [JsonPropertyName("amount")]
    public int Amount { get; set; } = 1;

    [JsonPropertyName("locationId")]
    public string? LocationId { get; set; }

    [JsonPropertyName("actionId")]
    public string? ActionId { get; set; }
}

public class QuestRewardDef
{
    [JsonPropertyName("money")]
    public int Money { get; set; }

    [JsonPropertyName("items")]
    public List<ItemGrantDef> Items { get; set; } = new();

    [JsonPropertyName("flags")]
    public List<string> Flags { get; set; } = new();
}

public class ItemGrantDef
{
    [JsonPropertyName("itemId")]
    public string ItemId { get; set; } = "";

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;
}

public class QuestRuntimeState
{
    public string QuestId { get; set; } = "";
    public Dictionary<int, int> ObjectiveProgress { get; set; } = new();
    public bool Completed { get; set; }
}
