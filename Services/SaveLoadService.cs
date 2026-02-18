using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;
using CastleBuilder.World;

namespace CastleBuilder.Services;

public class SaveLoadService
{
    private readonly string _savePath;

    public SaveLoadService(string savePath = "save.json")
    {
        _savePath = savePath;
    }

    public void Save(
        MapService map,
        BuildingManager buildingManager,
        EconomyService economy,
        PlayerService player,
        InventoryService inventory,
        QuestService quests,
        NpcService npcs,
        CastlePlotRegion plot,
        ReputationService reputation,
        CharacterService character,
        WorldMapService worldMap,
        List<CitySaveData>? cityMaps = null,
        int gameMode = 0,
        float overworldPlayerX = 0f,
        float overworldPlayerY = 0f)
    {
        var data = new SaveData
        {
            MapWidth = map.Width,
            MapHeight = map.Height,
            GroundTiles = map.SaveTiles(),
            Buildings = buildingManager.Buildings.Select(b => new PlacedBuilding
            {
                DefinitionId = b.DefinitionId,
                TileX = b.TileX,
                TileY = b.TileY
            }).ToList(),
            CityMaps = cityMaps ?? new List<CitySaveData>(),
            Resources = new ResourcesSave
            {
                Wood = economy.Resources.Wood,
                Stone = economy.Resources.Stone,
                Food = economy.Resources.Food,
                Gold = economy.Resources.Gold
            },
            Player = new PlayerSave
            {
                TileX = player.Player.TilePosition.X,
                TileY = player.Player.TilePosition.Y,
                Money = inventory.Money,
                Inventory = inventory.Inventory.ToSave()
            },
            Quests = quests.ToSave(),
            World = new WorldSave
            {
                PlotGranted = plot.IsGranted,
                PlotExcavated = plot.IsExcavated,
                BuildModeUnlocked = plot.BuildModeUnlocked,
                CurrentCityId = worldMap.CurrentCityId,
                GameMode = gameMode,
                OverworldPlayerX = overworldPlayerX,
                OverworldPlayerY = overworldPlayerY
            },
            Npcs = npcs.ToSave(),
            Reputation = reputation.ToSave(),
            Character = character.ToSave()
        };

        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        string? dir = Path.GetDirectoryName(Path.GetFullPath(_savePath));
        if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        string tempPath = _savePath + ".tmp";
        string backupPath = _savePath + ".bak";
        File.WriteAllText(tempPath, json);

        if (File.Exists(_savePath))
        {
            File.Copy(_savePath, backupPath, true);
            File.Delete(_savePath);
        }
        File.Move(tempPath, _savePath);
    }

    public SaveData? Load()
    {
        if (!File.Exists(_savePath))
            return null;

        try
        {
            string json = File.ReadAllText(_savePath);
            return JsonSerializer.Deserialize<SaveData>(json);
        }
        catch (Exception)
        {
            string backupPath = _savePath + ".bak";
            if (!File.Exists(backupPath)) return null;
            try
            {
                string backupJson = File.ReadAllText(backupPath);
                return JsonSerializer.Deserialize<SaveData>(backupJson);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    public bool SaveExists() => File.Exists(_savePath);
}
