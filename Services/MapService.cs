using System;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class MapService
{
    public const int GroundGrass = 0;
    public const int GroundDirt = 1;
    public const int GroundStonePath = 2;
    public const int GroundWater = 3;

    public int Width { get; private set; }
    public int Height { get; private set; }
    public int[,] GroundTiles { get; private set; } = null!;
    public int[,] GroundVariant { get; private set; } = null!;
    public int[,] DecorationLayer { get; private set; } = null!;

    public void Initialize(int width, int height)
    {
        Width = width;
        Height = height;
        GroundTiles = new int[width, height];
        GroundVariant = new int[width, height];
        DecorationLayer = new int[width, height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                GroundTiles[x, y] = GroundGrass;

        GenerateTerrainFeatures();
        GenerateVisualLayers();
    }

    public void LoadTiles(int[][] tiles, int width, int height)
    {
        Width = width;
        Height = height;
        GroundTiles = new int[width, height];
        GroundVariant = new int[width, height];
        DecorationLayer = new int[width, height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                GroundTiles[x, y] = tiles[x][y];

        GenerateVisualLayers();
    }

    public int[][] SaveTiles()
    {
        var tiles = new int[Width][];
        for (int x = 0; x < Width; x++)
        {
            tiles[x] = new int[Height];
            for (int y = 0; y < Height; y++)
                tiles[x][y] = GroundTiles[x, y];
        }
        return tiles;
    }

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public bool InBounds(Point p) => InBounds(p.X, p.Y);

    private void GenerateTerrainFeatures()
    {
        GeneratePond();
        GeneratePathAndDirt();
    }

    private void GenerateVisualLayers()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                GroundVariant[x, y] = (GroundTiles[x, y] == GroundGrass)
                    ? PositiveHash(x, y, Width, Height) % 4
                    : 0;
                DecorationLayer[x, y] = 0;
            }
        }

        GenerateDecorations();
    }

    private void GeneratePathAndDirt()
    {
        int midY = Height / 2;
        for (int x = 0; x < Width; x++)
        {
            int wobble = (PositiveHash(x, midY, Width) % 3) - 1;
            int y = Math.Clamp(midY + wobble, 0, Height - 1);
            if (GroundTiles[x, y] != GroundWater)
                GroundTiles[x, y] = GroundStonePath;
        }

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (GroundTiles[x, y] != GroundGrass) continue;
                if (PositiveHash(x, y, 97) % 100 < 12)
                    GroundTiles[x, y] = GroundDirt;
            }
        }
    }

    private void GeneratePond()
    {
        int edge = PositiveHash(Width, Height, 311) % 4;
        int radiusX = Math.Clamp(Width / 7, 3, 7);
        int radiusY = Math.Clamp(Height / 7, 3, 7);

        int centerX;
        int centerY;
        switch (edge)
        {
            case 0:
                centerX = Width / 2;
                centerY = 2 + radiusY / 2;
                break;
            case 1:
                centerX = Width - 3 - radiusX / 2;
                centerY = Height / 2;
                break;
            case 2:
                centerX = Width / 2;
                centerY = Height - 3 - radiusY / 2;
                break;
            default:
                centerX = 2 + radiusX / 2;
                centerY = Height / 2;
                break;
        }

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                float nx = (x - centerX) / (float)radiusX;
                float ny = (y - centerY) / (float)radiusY;
                float dist = nx * nx + ny * ny;
                int noise = PositiveHash(x, y, centerX, centerY) % 100;
                if (dist < 0.95f + (noise - 50) * 0.002f)
                    GroundTiles[x, y] = GroundWater;
            }
        }
    }

    private void GenerateDecorations()
    {
        float centerX = (Width - 1) * 0.5f;
        float centerY = (Height - 1) * 0.5f;
        float maxDist = MathF.Max(1f, MathF.Sqrt(centerX * centerX + centerY * centerY));

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (GroundTiles[x, y] != GroundGrass) continue;

                float distCenter = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, centerY)) / maxDist;
                if (distCenter < 0.24f) continue;

                float edgeDist = MathF.Min(MathF.Min(x, Width - 1 - x), MathF.Min(y, Height - 1 - y));
                float edgeWeight = 1f - Math.Clamp(edgeDist / 7f, 0f, 1f);

                int roll = PositiveHash(x, y, 701) % 100;
                int threshold = (int)(18f + edgeWeight * 16f);
                if (roll >= threshold) continue;

                int pick = PositiveHash(x, y, 991) % 100;
                if (edgeWeight > 0.45f)
                {
                    DecorationLayer[x, y] = pick < 58 ? 1 : pick < 82 ? 2 : pick < 90 ? 3 : pick < 96 ? 5 : 6;
                }
                else
                {
                    DecorationLayer[x, y] = pick < 18 ? 1 : pick < 30 ? 2 : pick < 58 ? 3 : pick < 74 ? 4 : pick < 90 ? 5 : 6;
                }
            }
        }
    }

    private static int PositiveHash(params int[] values)
    {
        unchecked
        {
            int hash = 17;
            foreach (var value in values)
                hash = hash * 31 + value * 92821;
            return hash & int.MaxValue;
        }
    }
}
