using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class SaveData
{
    [JsonPropertyName("mapWidth")]
    public int MapWidth { get; set; }

    [JsonPropertyName("mapHeight")]
    public int MapHeight { get; set; }

    [JsonPropertyName("groundTiles")]
    public int[][]? GroundTiles { get; set; }

    [JsonPropertyName("buildings")]
    public List<PlacedBuilding> Buildings { get; set; } = new();

    [JsonPropertyName("resources")]
    public ResourcesSave Resources { get; set; } = new();

    [JsonPropertyName("player")]
    public PlayerSave Player { get; set; } = new();

    [JsonPropertyName("quests")]
    public QuestSave Quests { get; set; } = new();

    [JsonPropertyName("world")]
    public WorldSave World { get; set; } = new();

    [JsonPropertyName("npcs")]
    public List<NpcSave> Npcs { get; set; } = new();

    [JsonPropertyName("reputation")]
    public List<ReputationSave> Reputation { get; set; } = new();

    [JsonPropertyName("character")]
    public CharacterSave Character { get; set; } = new();

    [JsonPropertyName("cityMaps")]
    public List<CitySaveData> CityMaps { get; set; } = new();
}

public class ResourcesSave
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

public class PlayerSave
{
    [JsonPropertyName("tileX")]
    public float TileX { get; set; }

    [JsonPropertyName("tileY")]
    public float TileY { get; set; }

    [JsonPropertyName("money")]
    public int Money { get; set; }

    [JsonPropertyName("inventory")]
    public List<InventoryStackSave> Inventory { get; set; } = new();
}

public class InventoryStackSave
{
    [JsonPropertyName("itemId")]
    public string ItemId { get; set; } = "";

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }
}

public class QuestSave
{
    [JsonPropertyName("activeQuests")]
    public List<QuestRuntimeState> ActiveQuests { get; set; } = new();

    [JsonPropertyName("completedQuestIds")]
    public List<string> CompletedQuestIds { get; set; } = new();

    [JsonPropertyName("flags")]
    public List<string> Flags { get; set; } = new();
}

public class WorldSave
{
    [JsonPropertyName("plotGranted")]
    public bool PlotGranted { get; set; }

    [JsonPropertyName("plotExcavated")]
    public bool PlotExcavated { get; set; }

    [JsonPropertyName("buildModeUnlocked")]
    public bool BuildModeUnlocked { get; set; }

    [JsonPropertyName("currentCityId")]
    public string CurrentCityId { get; set; } = "";

    [JsonPropertyName("gameMode")]
    public int GameMode { get; set; }

    [JsonPropertyName("overworldPlayerX")]
    public float OverworldPlayerX { get; set; }

    [JsonPropertyName("overworldPlayerY")]
    public float OverworldPlayerY { get; set; }
}

public class NpcSave
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tileX")]
    public float TileX { get; set; }

    [JsonPropertyName("tileY")]
    public float TileY { get; set; }
}

public class CitySaveData
{
    [JsonPropertyName("cityId")]
    public string CityId { get; set; } = "";

    [JsonPropertyName("groundTiles")]
    public int[][]? GroundTiles { get; set; }

    [JsonPropertyName("mapWidth")]
    public int MapWidth { get; set; }

    [JsonPropertyName("mapHeight")]
    public int MapHeight { get; set; }

    [JsonPropertyName("buildings")]
    public List<PlacedBuilding> Buildings { get; set; } = new();
}

public class ReputationSave
{
    [JsonPropertyName("npcId")]
    public string NpcId { get; set; } = "";

    [JsonPropertyName("value")]
    public int Value { get; set; }
}
