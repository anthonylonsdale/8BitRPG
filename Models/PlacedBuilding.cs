using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Models;

public class PlacedBuilding
{
    [JsonPropertyName("definitionId")]
    public string DefinitionId { get; set; } = "";

    [JsonPropertyName("tileX")]
    public int TileX { get; set; }

    [JsonPropertyName("tileY")]
    public int TileY { get; set; }

    [JsonIgnore]
    public Point TilePosition => new(TileX, TileY);

    [JsonIgnore]
    public BuildingDefinition? Definition { get; set; }
}
