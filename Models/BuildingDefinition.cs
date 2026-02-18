using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class BuildingDefinition
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("footprintWidth")]
    public int FootprintWidth { get; set; } = 1;

    [JsonPropertyName("footprintHeight")]
    public int FootprintHeight { get; set; } = 1;

    [JsonPropertyName("cost")]
    public ResourceCost Cost { get; set; } = new();

    [JsonPropertyName("buildTimeTicks")]
    public int BuildTimeTicks { get; set; }

    [JsonPropertyName("workersRequired")]
    public int WorkersRequired { get; set; }

    [JsonPropertyName("effects")]
    public BuildingEffects Effects { get; set; } = new();

    [JsonPropertyName("spriteColor")]
    public ColorDef SpriteColor { get; set; } = new();

    [JsonPropertyName("placementRules")]
    public PlacementRules PlacementRules { get; set; } = new();

    public Resources ToCostResources() => new(Cost.Wood, Cost.Stone, Cost.Food, Cost.Gold);
}

public class ResourceCost
{
    [JsonPropertyName("wood")]
    public int Wood { get; set; }
    [JsonPropertyName("stone")]
    public int Stone { get; set; }
    [JsonPropertyName("food")]
    public int Food { get; set; }
    [JsonPropertyName("gold")]
    public int Gold { get; set; }
}

public class BuildingEffects
{
    [JsonPropertyName("populationCapacity")]
    public int PopulationCapacity { get; set; }
    [JsonPropertyName("foodProduction")]
    public int FoodProduction { get; set; }
    [JsonPropertyName("woodProduction")]
    public int WoodProduction { get; set; }
    [JsonPropertyName("stoneProduction")]
    public int StoneProduction { get; set; }
    [JsonPropertyName("goldProduction")]
    public int GoldProduction { get; set; }
}

public class ColorDef
{
    [JsonPropertyName("r")]
    public int R { get; set; } = 200;
    [JsonPropertyName("g")]
    public int G { get; set; } = 200;
    [JsonPropertyName("b")]
    public int B { get; set; } = 200;
}

public class PlacementRules
{
    [JsonPropertyName("requiresRoad")]
    public bool RequiresRoad { get; set; }
}
