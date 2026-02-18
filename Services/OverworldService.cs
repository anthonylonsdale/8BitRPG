using System;
using System.Collections.Generic;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public enum OverworldTile
{
    Grass = 0,
    Road = 1,
    Forest = 2,
    Water = 3,
    Mountain = 4,
    Hill = 5,
    Shoreline = 6
}

public class OverworldService
{
    public const int Width = 128;
    public const int Height = 64;

    public int[,] Tiles { get; private set; } = new int[Width, Height];
    public float[,] HeightMap { get; private set; } = new float[Width, Height];
    private List<CityDef> _cities = new();

    public void Generate(IEnumerable<CityDef> cities)
    {
        _cities = new List<CityDef>(cities);
        Tiles = new int[Width, Height];
        HeightMap = new float[Width, Height];

        // Fill with grass
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                Tiles[x, y] = (int)OverworldTile.Grass;
                float sx = MathF.Sin(x * 0.12f) * 0.5f + 0.5f;
                float sy = MathF.Sin(y * 0.17f + 1.7f) * 0.5f + 0.5f;
                float mix = MathF.Sin((x + y) * 0.06f + 0.4f) * 0.5f + 0.5f;
                HeightMap[x, y] = Math.Clamp((sx * 0.38f) + (sy * 0.34f) + (mix * 0.28f), 0f, 1f);
            }
        }

        var rng = new Random(42);

        // Mountains along edges
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                float edgeDist = Math.Min(Math.Min(x, Width - 1 - x), Math.Min(y, Height - 1 - y));
                if (edgeDist < 3)
                    Tiles[x, y] = (int)OverworldTile.Mountain;
                else if (edgeDist < 5 && Hash(x, y, 17) % 3 == 0)
                    Tiles[x, y] = (int)OverworldTile.Mountain;
            }
        }

        // River diagonal (water stripe)
        for (int x = 0; x < Width; x++)
        {
            int ry = Height / 3 + (int)(Math.Sin(x * 0.08) * 3) + x / 6;
            for (int w = -1; w <= 1; w++)
            {
                int ty = Math.Clamp(ry + w, 0, Height - 1);
                if (Tiles[x, ty] != (int)OverworldTile.Mountain)
                    Tiles[x, ty] = (int)OverworldTile.Water;
            }
        }

        // Forest clusters
        for (int i = 0; i < 18; i++)
        {
            int cx = 8 + rng.Next(Width - 16);
            int cy = 8 + rng.Next(Height - 16);
            int radius = 3 + rng.Next(5);
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int fx = cx + dx;
                    int fy = cy + dy;
                    if (fx < 0 || fy < 0 || fx >= Width || fy >= Height) continue;
                    if (dx * dx + dy * dy > radius * radius) continue;
                    if (Tiles[fx, fy] == (int)OverworldTile.Grass)
                        Tiles[fx, fy] = (int)OverworldTile.Forest;
                }
            }
        }

        // Roads connecting cities via Bresenham paths
        for (int i = 0; i < _cities.Count; i++)
        {
            for (int j = i + 1; j < _cities.Count; j++)
            {
                DrawRoad(_cities[i].WorldX, _cities[i].WorldY, _cities[j].WorldX, _cities[j].WorldY);
            }
        }

        // Clear area around cities
        foreach (var city in _cities)
        {
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    int cx = city.WorldX + dx;
                    int cy = city.WorldY + dy;
                    if (cx >= 0 && cy >= 0 && cx < Width && cy < Height)
                        Tiles[cx, cy] = (int)OverworldTile.Grass;
                }
        }

        // Interior hill pockets where height map is elevated.
        for (int x = 2; x < Width - 2; x++)
        {
            for (int y = 2; y < Height - 2; y++)
            {
                if (Tiles[x, y] != (int)OverworldTile.Grass) continue;
                if (HeightMap[x, y] < 0.68f) continue;
                int grassNeighbors = 0;
                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        int n = Tiles[x + ox, y + oy];
                        if (n == (int)OverworldTile.Grass || n == (int)OverworldTile.Forest)
                            grassNeighbors++;
                    }
                }
                if (grassNeighbors >= 6)
                    Tiles[x, y] = (int)OverworldTile.Hill;
            }
        }

        // Shoreline where land touches water.
        for (int x = 1; x < Width - 1; x++)
        {
            for (int y = 1; y < Height - 1; y++)
            {
                if (Tiles[x, y] == (int)OverworldTile.Water || Tiles[x, y] == (int)OverworldTile.Mountain)
                    continue;
                bool nearWater = false;
                for (int ox = -1; ox <= 1 && !nearWater; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        if (Tiles[x + ox, y + oy] == (int)OverworldTile.Water)
                        {
                            nearWater = true;
                            break;
                        }
                    }
                }
                if (nearWater && Tiles[x, y] != (int)OverworldTile.Road)
                    Tiles[x, y] = (int)OverworldTile.Shoreline;
            }
        }
    }

    public bool IsPassable(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        int tile = Tiles[x, y];
        return tile != (int)OverworldTile.Water && tile != (int)OverworldTile.Mountain;
    }

    public CityDef? GetCityAt(Vector2 playerPos)
    {
        foreach (var city in _cities)
        {
            float dist = Vector2.Distance(playerPos, new Vector2(city.WorldX, city.WorldY));
            if (dist < 1.5f)
                return city;
        }
        return null;
    }

    public CityDef? GetNearbyCity(Vector2 playerPos, float radius = 3f)
    {
        CityDef? best = null;
        float bestDist = radius;
        foreach (var city in _cities)
        {
            float dist = Vector2.Distance(playerPos, new Vector2(city.WorldX, city.WorldY));
            if (dist < bestDist)
            {
                bestDist = dist;
                best = city;
            }
        }
        return best;
    }

    private void DrawRoad(int x0, int y0, int x1, int y1)
    {
        int dx = Math.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            if (x0 >= 0 && y0 >= 0 && x0 < Width && y0 < Height)
            {
                if (Tiles[x0, y0] != (int)OverworldTile.Water &&
                    Tiles[x0, y0] != (int)OverworldTile.Mountain)
                    Tiles[x0, y0] = (int)OverworldTile.Road;
            }
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    private static int Hash(int x, int y, int seed)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + x * 92821;
            hash = hash * 31 + y * 86273;
            hash = hash * 31 + seed;
            return hash & int.MaxValue;
        }
    }
}
