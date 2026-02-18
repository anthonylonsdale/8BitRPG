using System.Collections.Generic;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class BuildingManager
{
    private readonly List<PlacedBuilding> _buildings = new();
    private readonly HashSet<Point> _occupiedTiles = new();
    private readonly BuildingCatalog _catalog;

    public IReadOnlyList<PlacedBuilding> Buildings => _buildings;

    public BuildingManager(BuildingCatalog catalog)
    {
        _catalog = catalog;
    }

    public bool IsTileOccupied(int x, int y) => _occupiedTiles.Contains(new Point(x, y));

    public bool IsTileOccupied(Point p) => _occupiedTiles.Contains(p);

    public bool IsFootprintClear(int tileX, int tileY, int footW, int footH, MapService map)
    {
        for (int dx = 0; dx < footW; dx++)
        {
            for (int dy = 0; dy < footH; dy++)
            {
                int tx = tileX + dx;
                int ty = tileY + dy;
                if (!map.InBounds(tx, ty) || IsTileOccupied(tx, ty))
                    return false;
            }
        }
        return true;
    }

    public void PlaceBuilding(PlacedBuilding building)
    {
        var def = _catalog.Get(building.DefinitionId);
        if (def == null) return;

        building.Definition = def;
        _buildings.Add(building);

        for (int dx = 0; dx < def.FootprintWidth; dx++)
            for (int dy = 0; dy < def.FootprintHeight; dy++)
                _occupiedTiles.Add(new Point(building.TileX + dx, building.TileY + dy));
    }

    public void Clear()
    {
        _buildings.Clear();
        _occupiedTiles.Clear();
    }

    public void LoadBuildings(List<PlacedBuilding> buildings)
    {
        Clear();
        foreach (var b in buildings)
            PlaceBuilding(b);
    }
}
