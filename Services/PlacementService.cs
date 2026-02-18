using System;
using CastleBuilder.Models;
using CastleBuilder.World;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class PlacementService
{
    private readonly BuildingCatalog _catalog;
    private readonly BuildingManager _buildingManager;
    private readonly MapService _map;
    private readonly EconomyService _economy;
    private readonly InventoryService _inventory;
    private readonly CastlePlotRegion _plot;
    private readonly CharacterService _character;

    public string? SelectedBuildingId { get; private set; }
    public BuildingDefinition? SelectedDefinition { get; private set; }
    public Point GhostTile { get; set; }
    public bool IsPlacementValid { get; private set; }
    public bool IsActive => SelectedBuildingId != null;
    public bool BuildModeEnabled { get; private set; }

    public PlacementService(
        BuildingCatalog catalog,
        BuildingManager buildingManager,
        MapService map,
        EconomyService economy,
        InventoryService inventory,
        CastlePlotRegion plot,
        CharacterService character)
    {
        _catalog = catalog;
        _buildingManager = buildingManager;
        _map = map;
        _economy = economy;
        _inventory = inventory;
        _plot = plot;
        _character = character;
    }

    public void SetBuildMode(bool enabled)
    {
        BuildModeEnabled = enabled;
        if (!enabled)
            Cancel();
    }

    public void SelectBuilding(string buildingId)
    {
        if (!BuildModeEnabled) return;
        SelectedBuildingId = buildingId;
        SelectedDefinition = _catalog.Get(buildingId);
    }

    public void Cancel()
    {
        SelectedBuildingId = null;
        SelectedDefinition = null;
    }

    public void UpdateGhost(Point tile)
    {
        GhostTile = tile;
        if (SelectedDefinition == null)
        {
            IsPlacementValid = false;
            return;
        }

        IsPlacementValid = ValidatePlacement(tile, SelectedDefinition);
    }

    public bool TryPlace()
    {
        if (SelectedDefinition == null || !IsPlacementValid)
            return false;

        float matMul = _character.GetBuildMaterialMultiplier();
        int woodCost = Math.Max(1, (int)MathF.Ceiling(SelectedDefinition.Cost.Wood * matMul));
        int stoneCost = Math.Max(1, (int)MathF.Ceiling(SelectedDefinition.Cost.Stone * matMul));
        int goldCost = SelectedDefinition.Cost.Gold;

        if (!_inventory.HasItem("wood", woodCost)) return false;
        if (!_inventory.HasItem("stone", stoneCost)) return false;
        if (_inventory.Money < goldCost) return false;

        if (!_inventory.RemoveItem("wood", woodCost)) return false;
        if (!_inventory.RemoveItem("stone", stoneCost))
        {
            _inventory.AddItem("wood", woodCost);
            return false;
        }
        if (!_inventory.SpendMoney(goldCost))
        {
            _inventory.AddItem("wood", woodCost);
            _inventory.AddItem("stone", stoneCost);
            return false;
        }

        var building = new PlacedBuilding
        {
            DefinitionId = SelectedDefinition.Id,
            TileX = GhostTile.X,
            TileY = GhostTile.Y
        };

        _buildingManager.PlaceBuilding(building);
        _economy.RecalculateFromBuildings(_buildingManager);
        return true;
    }

    private bool ValidatePlacement(Point tile, BuildingDefinition def)
    {
        if (!_plot.BuildModeUnlocked || !BuildModeEnabled) return false;

        for (int dx = 0; dx < def.FootprintWidth; dx++)
        {
            for (int dy = 0; dy < def.FootprintHeight; dy++)
            {
                int tx = tile.X + dx;
                int ty = tile.Y + dy;
                if (!_map.InBounds(tx, ty))
                    return false;
                if (!_plot.ContainsTile(tx, ty))
                    return false;
                if (_plot.TownBounds.Contains(tx, ty))
                    return false;
                if (_map.GroundTiles[tx, ty] == MapService.GroundWater)
                    return false;
            }
        }

        if (!_buildingManager.IsFootprintClear(tile.X, tile.Y, def.FootprintWidth, def.FootprintHeight, _map))
            return false;

        float matMul = _character.GetBuildMaterialMultiplier();
        int woodCost = Math.Max(1, (int)MathF.Ceiling(def.Cost.Wood * matMul));
        int stoneCost = Math.Max(1, (int)MathF.Ceiling(def.Cost.Stone * matMul));
        return _inventory.HasItem("wood", woodCost)
            && _inventory.HasItem("stone", stoneCost)
            && _inventory.Money >= def.Cost.Gold;
    }
}
