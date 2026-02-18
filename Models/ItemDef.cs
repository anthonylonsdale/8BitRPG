using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class ItemDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("stackSize")]
    public int StackSize { get; set; } = 99;

    [JsonPropertyName("baseValue")]
    public int BaseValue { get; set; } = 1;

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
}
