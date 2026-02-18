using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class DialogueNodeDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("speaker")]
    public string Speaker { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("choices")]
    public List<DialogueChoiceDef> Choices { get; set; } = new();
}

public class DialogueChoiceDef
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("nextId")]
    public string? NextId { get; set; }

    [JsonPropertyName("conditions")]
    public List<RuleConditionDef> Conditions { get; set; } = new();

    [JsonPropertyName("events")]
    public List<DialogueEventDef> Events { get; set; } = new();
}

public class DialogueEventDef
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("npcId")]
    public string? NpcId { get; set; }

    [JsonPropertyName("questId")]
    public string? QuestId { get; set; }

    [JsonPropertyName("itemId")]
    public string? ItemId { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;

    [JsonPropertyName("flag")]
    public string? Flag { get; set; }

    [JsonPropertyName("money")]
    public int Money { get; set; }

    [JsonPropertyName("locationId")]
    public string? LocationId { get; set; }

    [JsonPropertyName("actionId")]
    public string? ActionId { get; set; }

    [JsonPropertyName("reputation")]
    public int Reputation { get; set; }
}

public class RuleConditionDef
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("questId")]
    public string? QuestId { get; set; }

    [JsonPropertyName("flag")]
    public string? Flag { get; set; }

    [JsonPropertyName("itemId")]
    public string? ItemId { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;

    [JsonPropertyName("money")]
    public int Money { get; set; }

    [JsonPropertyName("reputation")]
    public int Reputation { get; set; }

    [JsonPropertyName("npcId")]
    public string? NpcId { get; set; }
}

public class DialogueSession
{
    public string NpcId { get; set; } = "";
    public string CurrentNodeId { get; set; } = "";
}
