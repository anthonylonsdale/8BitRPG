using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class CityDef
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("travelCost")]
    public int TravelCost { get; set; } = 0;

    [JsonPropertyName("buyMultiplier")]
    public float BuyMultiplier { get; set; } = 1f;

    [JsonPropertyName("sellMultiplier")]
    public float SellMultiplier { get; set; } = 1f;

    [JsonPropertyName("spawnTileX")]
    public int SpawnTileX { get; set; }

    [JsonPropertyName("spawnTileY")]
    public int SpawnTileY { get; set; }

    [JsonPropertyName("worldX")]
    public int WorldX { get; set; }

    [JsonPropertyName("worldY")]
    public int WorldY { get; set; }

    [JsonPropertyName("itemPriceModifiers")]
    public Dictionary<string, float> ItemPriceModifiers { get; set; } = new();

    [JsonPropertyName("barterOffers")]
    public List<BarterOfferDef> BarterOffers { get; set; } = new();
}

public class BarterOfferDef
{
    [JsonPropertyName("giveItemId")]
    public string GiveItemId { get; set; } = "";

    [JsonPropertyName("giveQuantity")]
    public int GiveQuantity { get; set; } = 1;

    [JsonPropertyName("receiveItemId")]
    public string ReceiveItemId { get; set; } = "";

    [JsonPropertyName("receiveQuantity")]
    public int ReceiveQuantity { get; set; } = 1;
}
