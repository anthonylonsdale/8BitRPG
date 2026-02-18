using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class NpcDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("dialogueId")]
    public string DialogueId { get; set; } = "";

    [JsonPropertyName("role")]
    public string Role { get; set; } = "";

    [JsonPropertyName("tileX")]
    public float TileX { get; set; }

    [JsonPropertyName("tileY")]
    public float TileY { get; set; }

    [JsonPropertyName("canShop")]
    public bool CanShop { get; set; }

    [JsonPropertyName("cityId")]
    public string CityId { get; set; } = "";
}
