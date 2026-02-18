using System;
using System.Collections.Generic;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class TownGenerator
{
    private readonly MapService _map;
    private readonly BuildingManager _buildingManager;
    private readonly BuildingCatalog _catalog;

    public TownGenerator(MapService map, BuildingManager buildingManager, BuildingCatalog catalog)
    {
        _map = map;
        _buildingManager = buildingManager;
        _catalog = catalog;
    }

    public void Generate(string cityId, int mapWidth, int mapHeight)
    {
        int seed = GetCitySeed(cityId);
        var rng = new Random(seed);
        int cx = mapWidth / 2 + rng.Next(-2, 3);
        int cy = mapHeight / 2 + rng.Next(-2, 3);

        LayoutArchetype layout = (LayoutArchetype)(Math.Abs(seed) % 3);

        PaintTownGround(cx, cy, rng, layout);
        PlaceCoreBuildings(cx, cy, rng, layout);
        PlaceHousingDistricts(cx, cy, rng, layout);
        PlaceIndustryDistricts(cx, cy, rng, layout);
        PlaceDefensiveRing(cx, cy, rng, layout);
        PaintConnectorRoads();
    }

    public Dictionary<string, Point> GetBuildingPositions()
    {
        var result = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);
        foreach (var b in _buildingManager.Buildings)
        {
            if (!result.ContainsKey(b.DefinitionId))
                result[b.DefinitionId] = new Point(b.TileX, b.TileY);
        }
        return result;
    }

    private void PaintTownGround(int cx, int cy, Random rng, LayoutArchetype layout)
    {
        int plazaRadius = 5 + rng.Next(4);
        FillArea(cx - plazaRadius, cy - plazaRadius, cx + plazaRadius, cy + plazaRadius, MapService.GroundStonePath);

        switch (layout)
        {
            case LayoutArchetype.Grid:
                PaintGridRoads(cx, cy, rng);
                break;
            case LayoutArchetype.Crescent:
                PaintCrescentRoads(cx, cy, rng);
                break;
            default:
                PaintRadialRoads(cx, cy, rng);
                break;
        }
    }

    private void PaintRadialRoads(int cx, int cy, Random rng)
    {
        int roadLength = 14 + rng.Next(5);
        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };
        for (int dir = 0; dir < 4; dir++)
        {
            for (int i = 0; i <= roadLength; i++)
            {
                PaintGround(cx + dx[dir] * i, cy + dy[dir] * i, MapService.GroundStonePath);
                if (i % 3 == 0)
                    PaintGround(cx + dx[dir] * i + (dir < 2 ? 0 : 1), cy + dy[dir] * i + (dir < 2 ? 1 : 0), MapService.GroundStonePath);
            }
        }
    }

    private void PaintGridRoads(int cx, int cy, Random rng)
    {
        int spacing = 4 + rng.Next(2);
        for (int x = cx - 16; x <= cx + 16; x++)
        {
            for (int y = cy - 16; y <= cy + 16; y++)
            {
                bool isRoad = ((x - cx) % spacing == 0) || ((y - cy) % spacing == 0);
                if (isRoad)
                    PaintGround(x, y, MapService.GroundStonePath);
            }
        }
    }

    private void PaintCrescentRoads(int cx, int cy, Random rng)
    {
        int radius = 10 + rng.Next(4);
        for (int i = -radius; i <= radius; i++)
        {
            int y = cy + (int)MathF.Round(MathF.Sin(i * 0.32f) * 4f);
            PaintGround(cx + i, y, MapService.GroundStonePath);
            PaintGround(cx + i, y + 1, MapService.GroundStonePath);
        }

        for (int y = cy - 14; y <= cy + 14; y++)
        {
            PaintGround(cx, y, MapService.GroundStonePath);
            if ((y - cy) % 2 == 0)
                PaintGround(cx + 1, y, MapService.GroundStonePath);
        }
    }

    private void PlaceCoreBuildings(int cx, int cy, Random rng, LayoutArchetype layout)
    {
        TryPlaceNear("keep", cx + rng.Next(-1, 2), cy + rng.Next(-1, 2), 4);

        Point marketAnchor = layout switch
        {
            LayoutArchetype.Grid => new Point(cx + 7 + rng.Next(-2, 3), cy - 5 + rng.Next(-2, 3)),
            LayoutArchetype.Crescent => new Point(cx + 9 + rng.Next(-2, 3), cy + rng.Next(-2, 3)),
            _ => new Point(cx + rng.Next(-1, 2), cy + 6 + rng.Next(-2, 3))
        };
        TryPlaceNear("market", marketAnchor.X, marketAnchor.Y, 5);

        Point lumberAnchor = layout switch
        {
            LayoutArchetype.Grid => new Point(cx - 8 + rng.Next(-2, 3), cy + 5 + rng.Next(-2, 3)),
            LayoutArchetype.Crescent => new Point(cx - 9 + rng.Next(-2, 3), cy - 4 + rng.Next(-2, 3)),
            _ => new Point(cx - 6 + rng.Next(-2, 3), cy + rng.Next(-2, 3))
        };
        TryPlaceNear("lumbermill", lumberAnchor.X, lumberAnchor.Y, 5);
    }

    private void PlaceHousingDistricts(int cx, int cy, Random rng, LayoutArchetype layout)
    {
        int clusterCount = layout == LayoutArchetype.Grid ? 5 : 4;
        int housesPerCluster = 4 + rng.Next(4);
        int ringRadius = 8 + rng.Next(4);

        for (int i = 0; i < clusterCount; i++)
        {
            float angle = (MathF.Tau / clusterCount) * i + (float)(rng.NextDouble() - 0.5) * 0.6f;
            int hx = cx + (int)(MathF.Cos(angle) * ringRadius) + rng.Next(-2, 3);
            int hy = cy + (int)(MathF.Sin(angle) * ringRadius) + rng.Next(-2, 3);
            PlaceHouseCluster(hx, hy, housesPerCluster + rng.Next(-1, 2), rng);
        }

        if (layout == LayoutArchetype.Crescent)
        {
            for (int i = -4; i <= 4; i++)
                TryPlaceNear("house", cx + i * 2, cy + 9 + (int)MathF.Sin(i * 0.6f) * 2, 2);
        }
    }

    private void PlaceHouseCluster(int cx, int cy, int count, Random rng)
    {
        for (int i = 0; i < count; i++)
        {
            int tx = cx + rng.Next(-3, 4);
            int ty = cy + rng.Next(-3, 4);
            TryPlaceNear("house", tx, ty, 2);
        }
    }

    private void PlaceIndustryDistricts(int cx, int cy, Random rng, LayoutArchetype layout)
    {
        int farmCount = 3 + rng.Next(2);
        for (int i = 0; i < farmCount; i++)
        {
            float angle = (float)(rng.NextDouble() * MathF.Tau);
            int radius = 11 + rng.Next(5);
            int fx = cx + (int)(MathF.Cos(angle) * radius);
            int fy = cy + (int)(MathF.Sin(angle) * radius);
            TryPlaceNear("farm", fx, fy, 4);
        }

        Point quarryAnchor = layout switch
        {
            LayoutArchetype.Grid => new Point(cx - 12 + rng.Next(-2, 3), cy - 10 + rng.Next(-2, 3)),
            LayoutArchetype.Crescent => new Point(cx - 13 + rng.Next(-2, 3), cy + 8 + rng.Next(-2, 3)),
            _ => new Point(cx + 12 + rng.Next(-2, 3), cy - 10 + rng.Next(-2, 3))
        };
        TryPlaceNear("quarry", quarryAnchor.X, quarryAnchor.Y, 5);

        Point barracksAnchor = layout switch
        {
            LayoutArchetype.Grid => new Point(cx + 10 + rng.Next(-2, 3), cy + 9 + rng.Next(-2, 3)),
            LayoutArchetype.Crescent => new Point(cx + 11 + rng.Next(-2, 3), cy - 8 + rng.Next(-2, 3)),
            _ => new Point(cx - 10 + rng.Next(-2, 3), cy - 9 + rng.Next(-2, 3))
        };
        TryPlaceNear("barracks", barracksAnchor.X, barracksAnchor.Y, 5);
    }

    private void PlaceDefensiveRing(int cx, int cy, Random rng, LayoutArchetype layout)
    {
        int baseRadius = 10 + rng.Next(4);
        int radiusX = layout == LayoutArchetype.Crescent ? baseRadius + 2 : baseRadius + rng.Next(-1, 2);
        int radiusY = layout == LayoutArchetype.Grid ? baseRadius - 1 : baseRadius + rng.Next(-1, 2);

        for (int x = -radiusX; x <= radiusX; x += 2)
        {
            TryPlaceNear("wall", cx + x, cy - radiusY, 0);
            TryPlaceNear("wall", cx + x, cy + radiusY, 0);
        }

        for (int y = -radiusY; y <= radiusY; y += 2)
        {
            TryPlaceNear("wall", cx - radiusX, cy + y, 0);
            TryPlaceNear("wall", cx + radiusX, cy + y, 0);
        }

        TryPlaceNear("gatehouse", cx, cy - radiusY - 1, 2);
        TryPlaceNear("gatehouse", cx, cy + radiusY - 1, 2);
        if (layout != LayoutArchetype.Crescent)
        {
            TryPlaceNear("gatehouse", cx - radiusX - 1, cy, 2);
            TryPlaceNear("gatehouse", cx + radiusX - 1, cy, 2);
        }
    }

    private void PaintConnectorRoads()
    {
        var positions = GetBuildingPositions();
        if (!positions.TryGetValue("keep", out var keep))
            return;

        foreach (var kvp in positions)
        {
            if (kvp.Key.Equals("keep", StringComparison.OrdinalIgnoreCase) ||
                kvp.Key.Equals("wall", StringComparison.OrdinalIgnoreCase))
                continue;

            PaintRoadLine(keep.X, keep.Y, kvp.Value.X, kvp.Value.Y);
        }
    }

    private void PaintRoadLine(int x0, int y0, int x1, int y1)
    {
        int dx = Math.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            PaintGround(x0, y0, MapService.GroundStonePath);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    private bool TryPlaceNear(string id, int tileX, int tileY, int maxRadius)
    {
        var def = _catalog.Get(id);
        if (def == null) return false;

        for (int r = 0; r <= Math.Max(0, maxRadius); r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (r > 0 && Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                    int tx = tileX + dx;
                    int ty = tileY + dy;
                    if (!CanPlace(def, tx, ty)) continue;

                    _buildingManager.PlaceBuilding(new PlacedBuilding
                    {
                        DefinitionId = id,
                        TileX = tx,
                        TileY = ty
                    });
                    return true;
                }
            }
        }

        return false;
    }

    private bool CanPlace(BuildingDefinition def, int tileX, int tileY)
    {
        for (int dx = 0; dx < def.FootprintWidth; dx++)
            for (int dy = 0; dy < def.FootprintHeight; dy++)
                if (!_map.InBounds(tileX + dx, tileY + dy))
                    return false;
        if (!_buildingManager.IsFootprintClear(tileX, tileY, def.FootprintWidth, def.FootprintHeight, _map))
            return false;

        for (int dx = 0; dx < def.FootprintWidth; dx++)
        {
            for (int dy = 0; dy < def.FootprintHeight; dy++)
            {
                int tx = tileX + dx;
                int ty = tileY + dy;
                if (_map.GroundTiles[tx, ty] == MapService.GroundWater)
                    return false;
            }
        }

        return true;
    }

    private void FillArea(int minX, int minY, int maxX, int maxY, int type)
    {
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
                PaintGround(x, y, type);
    }

    private void PaintGround(int x, int y, int type)
    {
        if (!_map.InBounds(x, y)) return;
        _map.GroundTiles[x, y] = type;
        _map.GroundVariant[x, y] = 0;
        _map.DecorationLayer[x, y] = 0;
    }

    private static int GetCitySeed(string cityId)
    {
        unchecked
        {
            int hash = 17;
            foreach (char c in cityId)
                hash = hash * 31 + c;
            return hash & int.MaxValue;
        }
    }

    private enum LayoutArchetype
    {
        Radial,
        Grid,
        Crescent
    }
}
