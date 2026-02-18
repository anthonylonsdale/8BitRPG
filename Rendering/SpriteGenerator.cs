using System;
using System.Collections.Generic;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Rendering;

public class SpriteGenerator : IDisposable
{
    public const int TileWidth = 64;
    public const int TileHeight = 32;

    private readonly List<Texture2D> _ownedTextures = new();

    public Texture2D[] GrassTiles { get; private set; } = Array.Empty<Texture2D>();
    public Texture2D DirtTile { get; private set; } = null!;
    public Texture2D StonePathTile { get; private set; } = null!;
    public Texture2D[] WaterTiles { get; private set; } = Array.Empty<Texture2D>();
    public Dictionary<int, Texture2D> DecorationTextures { get; private set; } = new();
    public Dictionary<string, BuildingSprite> BuildingTextures { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, BuildingSprite[]> BuildingVariants { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Texture2D> ResourceIcons { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
    public Texture2D PlayerSprite { get; private set; } = null!;
    public Texture2D CitizenSprite { get; private set; } = null!;
    public Texture2D[] CitizenSpriteVariants { get; private set; } = Array.Empty<Texture2D>();
    public Texture2D VendorSprite { get; private set; } = null!;
    public Dictionary<string, Texture2D> RoleSprites { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    public const int CharWidth = 24;
    public const int CharHeight = 32;

    public void Generate(GraphicsDevice graphicsDevice, IEnumerable<BuildingDefinition> buildings)
    {
        DisposeOwnedTextures();
        GrassTiles = new[]
        {
            CreateGrassTile(graphicsDevice, new Color(55, 120, 45), 0),
            CreateGrassTile(graphicsDevice, new Color(76, 140, 60), 1),
            CreateGrassTile(graphicsDevice, new Color(95, 165, 75), 2),
            CreateGrassTile(graphicsDevice, new Color(120, 185, 90), 3)
        };
        DirtTile = CreateDirtTile(graphicsDevice);
        StonePathTile = CreateStonePathTile(graphicsDevice);
        WaterTiles = new[]
        {
            CreateWaterTile(graphicsDevice, 0),
            CreateWaterTile(graphicsDevice, 1)
        };

        DecorationTextures = new Dictionary<int, Texture2D>
        {
            [1] = CreatePineTree(graphicsDevice),
            [2] = CreateOakTree(graphicsDevice),
            [3] = CreateLargeRock(graphicsDevice),
            [4] = CreateSmallRock(graphicsDevice),
            [5] = CreateBush(graphicsDevice),
            [6] = CreateFlowers(graphicsDevice)
        };

        BuildingTextures = new Dictionary<string, BuildingSprite>(StringComparer.OrdinalIgnoreCase);
        BuildingVariants = new Dictionary<string, BuildingSprite[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var building in buildings)
        {
            var variants = new[]
            {
                CreateBuildingSprite(graphicsDevice, building, 0),
                CreateBuildingSprite(graphicsDevice, building, 1),
                CreateBuildingSprite(graphicsDevice, building, 2)
            };
            BuildingVariants[building.Id] = variants;
            BuildingTextures[building.Id] = variants[0];
        }

        ResourceIcons = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase)
        {
            ["wood"] = CreateItemIcon(graphicsDevice, "wood"),
            ["stone"] = CreateItemIcon(graphicsDevice, "stone"),
            ["food"] = CreateItemIcon(graphicsDevice, "food"),
            ["gold"] = CreateItemIcon(graphicsDevice, "gold"),
            ["tools"] = CreateItemIcon(graphicsDevice, "tools"),
            ["bread"] = CreateItemIcon(graphicsDevice, "bread"),
            ["iron_nails"] = CreateItemIcon(graphicsDevice, "iron_nails"),
            ["charter_seal"] = CreateItemIcon(graphicsDevice, "charter_seal"),
            ["timber"] = CreateItemIcon(graphicsDevice, "timber"),
            ["ore"] = CreateItemIcon(graphicsDevice, "ore"),
            ["clay"] = CreateItemIcon(graphicsDevice, "clay"),
            ["flax"] = CreateItemIcon(graphicsDevice, "flax"),
            ["hides"] = CreateItemIcon(graphicsDevice, "hides"),
            ["planks"] = CreateItemIcon(graphicsDevice, "planks"),
            ["ingots"] = CreateItemIcon(graphicsDevice, "ingots"),
            ["bricks"] = CreateItemIcon(graphicsDevice, "bricks"),
            ["linen"] = CreateItemIcon(graphicsDevice, "linen"),
            ["leather"] = CreateItemIcon(graphicsDevice, "leather"),
            ["fish"] = CreateItemIcon(graphicsDevice, "fish"),
            ["grain"] = CreateItemIcon(graphicsDevice, "grain"),
            ["ale"] = CreateItemIcon(graphicsDevice, "ale"),
            ["cheese"] = CreateItemIcon(graphicsDevice, "cheese"),
            ["dried_meat"] = CreateItemIcon(graphicsDevice, "dried_meat"),
            ["spices"] = CreateItemIcon(graphicsDevice, "spices"),
            ["wine"] = CreateItemIcon(graphicsDevice, "wine"),
            ["silk"] = CreateItemIcon(graphicsDevice, "silk"),
            ["jewelry"] = CreateItemIcon(graphicsDevice, "jewelry")
        };

        PlayerSprite = CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
        {
            TunicDark = new Color(70, 110, 186),
            TunicLight = new Color(86, 130, 210),
            PantsColor = new Color(48, 38, 32),
            BootColor = new Color(58, 42, 28),
            BeltColor = new Color(90, 70, 40),
            SkinColor = new Color(236, 208, 180),
            HairColor = new Color(66, 52, 36),
            HairStyle = 0,
            Role = ""
        });
        CitizenSprite = CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
        {
            TunicDark = new Color(104, 128, 146),
            TunicLight = new Color(150, 176, 196),
            PantsColor = new Color(52, 44, 36),
            BootColor = new Color(60, 46, 32),
            BeltColor = new Color(80, 68, 46),
            SkinColor = new Color(236, 208, 180),
            HairColor = new Color(80, 60, 40),
            HairStyle = 1,
            Role = ""
        });
        CitizenSpriteVariants = new[]
        {
            CitizenSprite,
            CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
            {
                TunicDark = new Color(118, 102, 148),
                TunicLight = new Color(158, 138, 186),
                PantsColor = new Color(56, 46, 38),
                BootColor = new Color(62, 46, 34),
                BeltColor = new Color(88, 70, 52),
                SkinColor = new Color(226, 198, 172),
                HairColor = new Color(60, 44, 30),
                HairStyle = 0,
                Role = ""
            }),
            CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
            {
                TunicDark = new Color(70, 118, 132),
                TunicLight = new Color(112, 168, 184),
                PantsColor = new Color(50, 44, 38),
                BootColor = new Color(62, 46, 32),
                BeltColor = new Color(96, 74, 40),
                SkinColor = new Color(234, 206, 180),
                HairColor = new Color(106, 80, 48),
                HairStyle = 1,
                Role = ""
            }),
            CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
            {
                TunicDark = new Color(136, 94, 74),
                TunicLight = new Color(178, 128, 102),
                PantsColor = new Color(54, 45, 36),
                BootColor = new Color(64, 48, 34),
                BeltColor = new Color(108, 84, 48),
                SkinColor = new Color(240, 212, 185),
                HairColor = new Color(36, 28, 24),
                HairStyle = 2,
                Role = ""
            })
        };
        VendorSprite = CreateDetailedHumanoid(graphicsDevice, new HumanoidSpriteConfig
        {
            TunicDark = new Color(150, 108, 54),
            TunicLight = new Color(194, 154, 92),
            PantsColor = new Color(52, 44, 36),
            BootColor = new Color(60, 46, 32),
            BeltColor = new Color(100, 80, 44),
            SkinColor = new Color(236, 208, 180),
            HairColor = new Color(120, 72, 34),
            HairStyle = 0,
            Role = "vendor"
        });

        GenerateRoleSprites(graphicsDevice);
    }

    public void Dispose()
    {
        DisposeOwnedTextures();
    }

    private void DisposeOwnedTextures()
    {
        foreach (var texture in _ownedTextures)
            texture.Dispose();
        _ownedTextures.Clear();
    }

    private Texture2D CreateGrassTile(GraphicsDevice gd, Color baseColor, int variant)
    {
        var pixels = NewTransparentTile();
        FillDiamond(pixels, TileWidth, TileHeight, baseColor);
        for (int y = 0; y < TileHeight; y++)
        {
            float t = y / (float)Math.Max(1, TileHeight - 1);
            float shade = 0.9f + t * 0.18f;
            for (int x = 0; x < TileWidth; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                Color c = pixels[y * TileWidth + x];
                pixels[y * TileWidth + x] = Multiply(c, shade);
            }
        }
        var outlineShade = Multiply(baseColor, 0.85f);
        OutlineDiamond(pixels, TileWidth, TileHeight, outlineShade);

        for (int i = 0; i < 20; i++)
        {
            int x = 6 + ((variant * 67 + i * 19) % (TileWidth - 12));
            int y = 3 + ((variant * 31 + i * 29) % (TileHeight - 6));
            if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;

            var tuft = (i % 5 == 0) ? Multiply(baseColor, 1.15f) : Multiply(baseColor, 0.9f);
            SetPixel(pixels, TileWidth, TileHeight, x, y, tuft);
            SetPixel(pixels, TileWidth, TileHeight, x, y - 1, Multiply(tuft, 1.1f));
        }

        for (int i = 0; i < 3; i++)
        {
            int x = 8 + ((variant * 41 + i * 23) % (TileWidth - 16));
            int y = 8 + ((variant * 17 + i * 13) % (TileHeight - 12));
            if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
            SetPixel(pixels, TileWidth, TileHeight, x, y, new Color(230, 180, 140));
            SetPixel(pixels, TileWidth, TileHeight, x + 1, y, new Color(240, 210, 160));
        }

        return CreateTexture(gd, TileWidth, TileHeight, pixels);
    }

    private Texture2D CreateDirtTile(GraphicsDevice gd)
    {
        var pixels = NewTransparentTile();
        var baseColor = new Color(150, 115, 70);
        FillDiamond(pixels, TileWidth, TileHeight, baseColor);
        for (int y = 0; y < TileHeight; y++)
        {
            float t = y / (float)Math.Max(1, TileHeight - 1);
            float shade = 0.86f + t * 0.2f;
            for (int x = 0; x < TileWidth; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                Color c = pixels[y * TileWidth + x];
                pixels[y * TileWidth + x] = Multiply(c, shade);
            }
        }
        OutlineDiamond(pixels, TileWidth, TileHeight, new Color(120, 90, 50));

        for (int i = 0; i < 40; i++)
        {
            int x = 4 + ((i * 17) % (TileWidth - 8));
            int y = 2 + ((i * 31) % (TileHeight - 4));
            if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
            var c = (i % 2 == 0) ? new Color(175, 140, 95) : new Color(120, 90, 50);
            SetPixel(pixels, TileWidth, TileHeight, x, y, c);
        }

        return CreateTexture(gd, TileWidth, TileHeight, pixels);
    }

    private Texture2D CreateStonePathTile(GraphicsDevice gd)
    {
        var pixels = NewTransparentTile();
        FillDiamond(pixels, TileWidth, TileHeight, new Color(140, 140, 145));
        for (int y = 0; y < TileHeight; y++)
        {
            float t = y / (float)Math.Max(1, TileHeight - 1);
            float shade = 0.88f + t * 0.16f;
            for (int x = 0; x < TileWidth; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                Color c = pixels[y * TileWidth + x];
                pixels[y * TileWidth + x] = Multiply(c, shade);
            }
        }
        OutlineDiamond(pixels, TileWidth, TileHeight, new Color(100, 100, 105));

        for (int y = 6; y < TileHeight - 6; y += 6)
        {
            for (int x = 6; x < TileWidth - 6; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                SetPixel(pixels, TileWidth, TileHeight, x, y, new Color(175, 175, 180));
            }
        }
        for (int x = 10; x < TileWidth - 10; x += 10)
        {
            for (int y = 4; y < TileHeight - 4; y++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                SetPixel(pixels, TileWidth, TileHeight, x, y, new Color(115, 115, 120));
            }
        }

        return CreateTexture(gd, TileWidth, TileHeight, pixels);
    }

    private Texture2D CreateWaterTile(GraphicsDevice gd, int frame)
    {
        var pixels = NewTransparentTile();
        FillDiamond(pixels, TileWidth, TileHeight, new Color(30, 80, 140));
        for (int y = 0; y < TileHeight; y++)
        {
            float t = y / (float)Math.Max(1, TileHeight - 1);
            float shade = 0.82f + t * 0.28f;
            for (int x = 0; x < TileWidth; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                Color c = pixels[y * TileWidth + x];
                pixels[y * TileWidth + x] = Multiply(c, shade);
            }
        }
        OutlineDiamond(pixels, TileWidth, TileHeight, new Color(20, 60, 110));

        int offset = frame * 5;
        for (int y = 4; y < TileHeight - 3; y += 5)
        {
            for (int x = 5; x < TileWidth - 5; x++)
            {
                if (!IsInsideDiamond(x, y, TileWidth, TileHeight)) continue;
                int wave = (x + y + offset) % 16;
                if (wave < 2)
                    SetPixel(pixels, TileWidth, TileHeight, x, y, new Color(140, 190, 230));
                else if (wave < 5)
                    SetPixel(pixels, TileWidth, TileHeight, x, y, new Color(80, 140, 200));
            }
        }

        return CreateTexture(gd, TileWidth, TileHeight, pixels);
    }

    private Texture2D CreatePineTree(GraphicsDevice gd)
    {
        const int w = 24;
        const int h = 40;
        var pixels = NewTransparent(w, h);
        FillRect(pixels, w, h, 10, 29, 4, 10, new Color(80, 50, 25));
        FillTriangle(pixels, w, h, new Point(12, 2), new Point(2, 25), new Point(22, 25), new Color(30, 80, 35));
        FillTriangle(pixels, w, h, new Point(12, 8), new Point(1, 30), new Point(23, 30), new Color(45, 110, 50));
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateOakTree(GraphicsDevice gd)
    {
        const int w = 28;
        const int h = 44;
        var pixels = NewTransparent(w, h);
        FillRect(pixels, w, h, 12, 30, 4, 12, new Color(95, 60, 30));
        FillCircle(pixels, w, h, 14, 18, 10, new Color(55, 120, 45));
        FillCircle(pixels, w, h, 8, 20, 7, new Color(76, 140, 60));
        FillCircle(pixels, w, h, 20, 20, 7, new Color(76, 140, 60));
        FillCircle(pixels, w, h, 14, 12, 7, new Color(95, 165, 75));
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateLargeRock(GraphicsDevice gd)
    {
        const int w = 18;
        const int h = 12;
        var pixels = NewTransparent(w, h);
        FillEllipse(pixels, w, h, 1, 2, 16, 9, new Color(140, 140, 145));
        FillEllipse(pixels, w, h, 4, 1, 10, 4, new Color(175, 175, 180));
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateSmallRock(GraphicsDevice gd)
    {
        const int w = 12;
        const int h = 8;
        var pixels = NewTransparent(w, h);
        FillEllipse(pixels, w, h, 1, 2, 10, 5, new Color(130, 130, 135));
        FillEllipse(pixels, w, h, 3, 1, 5, 3, new Color(170, 170, 175));
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateBush(GraphicsDevice gd)
    {
        const int w = 16;
        const int h = 10;
        var pixels = NewTransparent(w, h);
        FillCircle(pixels, w, h, 5, 5, 4, new Color(60, 120, 50));
        FillCircle(pixels, w, h, 10, 5, 4, new Color(80, 145, 65));
        FillCircle(pixels, w, h, 8, 3, 3, new Color(95, 165, 75));
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateFlowers(GraphicsDevice gd)
    {
        const int w = 14;
        const int h = 10;
        var pixels = NewTransparent(w, h);
        for (int i = 0; i < 5; i++)
        {
            int x = 2 + i * 2;
            int y = 3 + (i % 2);
            SetPixel(pixels, w, h, x, y, new Color(220, 90, 100));
            SetPixel(pixels, w, h, x + 1, y + 1, new Color(240, 200, 110));
            SetPixel(pixels, w, h, x, y + 2, new Color(100, 170, 70));
        }
        return CreateTexture(gd, w, h, pixels);
    }

    private Texture2D CreateResourceIcon(GraphicsDevice gd, Color dark, Color light)
    {
        const int size = 8;
        var pixels = NewTransparent(size, size);
        FillRect(pixels, size, size, 1, 1, 6, 6, dark);
        FillRect(pixels, size, size, 2, 2, 4, 2, light);
        FillRect(pixels, size, size, 2, 4, 2, 2, Multiply(light, 0.9f));
        return CreateTexture(gd, size, size, pixels);
    }

    private Texture2D CreateItemIcon(GraphicsDevice gd, string id)
    {
        const int size = 8;
        var pixels = NewTransparent(size, size);

        switch (id.ToLowerInvariant())
        {
            case "wood":
                FillRect(pixels, size, size, 1, 2, 6, 4, new Color(118, 78, 40));
                DrawLine(pixels, size, size, new Point(1, 3), new Point(6, 3), new Color(86, 56, 30));
                DrawLine(pixels, size, size, new Point(2, 5), new Point(6, 5), new Color(86, 56, 30));
                break;
            case "stone":
                FillRect(pixels, size, size, 1, 2, 6, 4, new Color(142, 142, 148));
                SetPixel(pixels, size, size, 2, 3, new Color(178, 178, 184));
                SetPixel(pixels, size, size, 5, 4, new Color(106, 106, 114));
                break;
            case "food":
            case "bread":
                FillEllipse(pixels, size, size, 1, 2, 6, 4, new Color(184, 132, 74));
                FillEllipse(pixels, size, size, 2, 2, 4, 2, new Color(220, 180, 120));
                break;
            case "gold":
                FillRect(pixels, size, size, 1, 2, 6, 4, new Color(210, 176, 64));
                DrawBorderRect(pixels, size, size, 1, 2, 6, 4, new Color(242, 220, 124));
                break;
            case "tools":
                DrawLine(pixels, size, size, new Point(1, 6), new Point(6, 1), new Color(92, 92, 98));
                DrawLine(pixels, size, size, new Point(2, 6), new Point(6, 2), new Color(170, 170, 178));
                FillRect(pixels, size, size, 1, 5, 2, 2, new Color(120, 78, 42));
                break;
            case "iron_nails":
                for (int i = 0; i < 4; i++)
                {
                    int x = 1 + i * 2;
                    DrawLine(pixels, size, size, new Point(x, 2), new Point(x, 6), new Color(170, 170, 178));
                    SetPixel(pixels, size, size, x, 1, new Color(118, 118, 126));
                }
                break;
            case "charter_seal":
                FillRect(pixels, size, size, 1, 1, 6, 5, new Color(214, 198, 166));
                DrawBorderRect(pixels, size, size, 1, 1, 6, 5, new Color(154, 134, 102));
                FillCircle(pixels, size, size, 4, 6, 2, new Color(180, 44, 42));
                break;
            case "timber":
            case "planks":
                FillRect(pixels, size, size, 0, 2, 8, 2, new Color(134, 90, 46));
                FillRect(pixels, size, size, 0, 5, 8, 2, new Color(118, 78, 40));
                DrawLine(pixels, size, size, new Point(0, 3), new Point(7, 3), new Color(86, 56, 30));
                break;
            case "ore":
                FillCircle(pixels, size, size, 2, 4, 2, new Color(86, 88, 98));
                FillCircle(pixels, size, size, 5, 3, 2, new Color(76, 80, 90));
                FillCircle(pixels, size, size, 5, 6, 1, new Color(120, 124, 136));
                break;
            case "clay":
                FillRect(pixels, size, size, 1, 3, 6, 3, new Color(150, 90, 72));
                FillRect(pixels, size, size, 2, 2, 4, 1, new Color(178, 112, 94));
                break;
            case "flax":
                DrawLine(pixels, size, size, new Point(1, 6), new Point(3, 2), new Color(186, 178, 86));
                DrawLine(pixels, size, size, new Point(4, 6), new Point(5, 1), new Color(202, 192, 98));
                DrawLine(pixels, size, size, new Point(6, 6), new Point(7, 3), new Color(186, 178, 86));
                break;
            case "hides":
            case "leather":
                FillEllipse(pixels, size, size, 1, 2, 6, 4, new Color(132, 92, 58));
                FillEllipse(pixels, size, size, 2, 2, 4, 3, new Color(160, 116, 74));
                break;
            case "ingots":
                FillRect(pixels, size, size, 1, 4, 6, 3, new Color(146, 150, 162));
                FillRect(pixels, size, size, 2, 3, 4, 1, new Color(192, 196, 210));
                break;
            case "bricks":
                FillRect(pixels, size, size, 1, 2, 6, 5, new Color(164, 88, 62));
                DrawLine(pixels, size, size, new Point(1, 4), new Point(6, 4), new Color(128, 66, 48));
                DrawLine(pixels, size, size, new Point(3, 2), new Point(3, 6), new Color(128, 66, 48));
                break;
            case "linen":
            case "silk":
                for (int x = 0; x < size; x++)
                    SetPixel(pixels, size, size, x, 3 + (int)MathF.Sin(x * 0.8f) % 2, id == "silk" ? new Color(150, 98, 194) : new Color(198, 202, 212));
                FillRect(pixels, size, size, 1, 4, 6, 2, id == "silk" ? new Color(126, 76, 168) : new Color(168, 174, 186));
                break;
            case "fish":
                FillEllipse(pixels, size, size, 1, 2, 5, 4, new Color(100, 140, 182));
                FillTriangle(pixels, size, size, new Point(6, 4), new Point(7, 2), new Point(7, 6), new Color(88, 126, 166));
                SetPixel(pixels, size, size, 2, 4, new Color(220, 230, 240));
                break;
            case "grain":
                for (int i = 0; i < 6; i++)
                    SetPixel(pixels, size, size, 1 + i, 5 - (i % 3), new Color(206, 174, 74));
                break;
            case "ale":
            case "wine":
                FillRect(pixels, size, size, 2, 1, 4, 6, id == "wine" ? new Color(142, 58, 72) : new Color(168, 122, 62));
                DrawBorderRect(pixels, size, size, 2, 1, 4, 6, new Color(196, 186, 170));
                break;
            case "cheese":
                FillTriangle(pixels, size, size, new Point(1, 6), new Point(1, 2), new Point(7, 5), new Color(238, 218, 112));
                SetPixel(pixels, size, size, 3, 4, new Color(196, 166, 70));
                SetPixel(pixels, size, size, 5, 5, new Color(196, 166, 70));
                break;
            case "dried_meat":
                FillRect(pixels, size, size, 1, 2, 6, 4, new Color(132, 62, 52));
                FillRect(pixels, size, size, 2, 3, 4, 2, new Color(168, 86, 70));
                break;
            case "spices":
                for (int i = 0; i < 9; i++)
                    SetPixel(pixels, size, size, (i * 2) % 8, 1 + ((i * 3) % 6), new Color(214, 74, 62));
                break;
            case "jewelry":
                DrawBorderRect(pixels, size, size, 2, 2, 4, 4, new Color(222, 184, 78));
                SetPixel(pixels, size, size, 4, 1, new Color(166, 214, 230));
                break;
            default:
                return CreateResourceIcon(gd, new Color(120, 120, 125), new Color(175, 175, 180));
        }

        return CreateTexture(gd, size, size, pixels);
    }

    private Texture2D CreateDetailedHumanoid(GraphicsDevice gd, HumanoidSpriteConfig cfg)
    {
        const int w = CharWidth;  // 24
        const int h = CharHeight; // 32
        var pixels = NewTransparent(w, h);

        // Boots (3x4 each)
        FillRect(pixels, w, h, 7, 27, 3, 4, cfg.BootColor);
        FillRect(pixels, w, h, 14, 27, 3, 4, cfg.BootColor);
        // Boot sole highlight
        FillRect(pixels, w, h, 7, 30, 3, 1, Multiply(cfg.BootColor, 0.7f));
        FillRect(pixels, w, h, 14, 30, 3, 1, Multiply(cfg.BootColor, 0.7f));

        // Legs/pants
        FillRect(pixels, w, h, 7, 22, 3, 5, cfg.PantsColor);
        FillRect(pixels, w, h, 14, 22, 3, 5, cfg.PantsColor);
        // Pants highlight
        FillRect(pixels, w, h, 8, 23, 1, 3, Multiply(cfg.PantsColor, 1.15f));
        FillRect(pixels, w, h, 15, 23, 1, 3, Multiply(cfg.PantsColor, 1.15f));

        // Belt
        FillRect(pixels, w, h, 6, 20, 12, 2, cfg.BeltColor);
        // Belt buckle
        SetPixel(pixels, w, h, 11, 20, Multiply(cfg.BeltColor, 1.4f));
        SetPixel(pixels, w, h, 12, 20, Multiply(cfg.BeltColor, 1.4f));

        // Torso (10x9 area)
        FillRect(pixels, w, h, 6, 11, 12, 9, cfg.TunicDark);
        FillRect(pixels, w, h, 8, 12, 8, 7, cfg.TunicLight);
        // Torso shading: darker on sides
        FillRect(pixels, w, h, 6, 11, 2, 9, Multiply(cfg.TunicDark, 0.85f));
        FillRect(pixels, w, h, 16, 11, 2, 9, Multiply(cfg.TunicDark, 0.85f));

        // Arms with sleeves
        FillRect(pixels, w, h, 4, 12, 2, 6, cfg.TunicDark);
        FillRect(pixels, w, h, 18, 12, 2, 6, cfg.TunicDark);
        // Hands (skin)
        FillRect(pixels, w, h, 4, 18, 2, 2, cfg.SkinColor);
        FillRect(pixels, w, h, 18, 18, 2, 2, cfg.SkinColor);

        // Head (6x7)
        FillRect(pixels, w, h, 9, 3, 6, 7, cfg.SkinColor);
        // Face shading
        FillRect(pixels, w, h, 9, 3, 1, 7, Multiply(cfg.SkinColor, 0.92f));
        FillRect(pixels, w, h, 14, 3, 1, 7, Multiply(cfg.SkinColor, 0.92f));
        // Eyes
        SetPixel(pixels, w, h, 10, 6, new Color(80, 50, 35));
        SetPixel(pixels, w, h, 13, 6, new Color(80, 50, 35));
        // Eye whites
        SetPixel(pixels, w, h, 10, 5, new Color(240, 240, 240));
        SetPixel(pixels, w, h, 13, 5, new Color(240, 240, 240));
        // Mouth
        SetPixel(pixels, w, h, 11, 8, Multiply(cfg.SkinColor, 0.78f));
        SetPixel(pixels, w, h, 12, 8, Multiply(cfg.SkinColor, 0.78f));

        // Hair based on style
        switch (cfg.HairStyle)
        {
            case 0: // Short
                FillRect(pixels, w, h, 9, 2, 6, 2, cfg.HairColor);
                FillRect(pixels, w, h, 8, 3, 1, 3, cfg.HairColor);
                FillRect(pixels, w, h, 15, 3, 1, 3, cfg.HairColor);
                break;
            case 1: // Long
                FillRect(pixels, w, h, 9, 1, 6, 2, cfg.HairColor);
                FillRect(pixels, w, h, 8, 2, 1, 7, cfg.HairColor);
                FillRect(pixels, w, h, 15, 2, 1, 7, cfg.HairColor);
                break;
            case 2: // Bald — no hair
                break;
            case 3: // Hood
                FillRect(pixels, w, h, 8, 1, 8, 3, cfg.HairColor);
                FillRect(pixels, w, h, 7, 3, 2, 5, cfg.HairColor);
                FillRect(pixels, w, h, 15, 3, 2, 5, cfg.HairColor);
                break;
        }

        // Role accessories
        switch (cfg.Role.ToLowerInvariant())
        {
            case "vendor":
                // Apron/lighter overcoat on lower torso
                FillRect(pixels, w, h, 7, 16, 10, 4, Multiply(cfg.TunicLight, 1.15f));
                FillRect(pixels, w, h, 8, 17, 8, 2, Multiply(cfg.TunicLight, 1.25f));
                break;
            case "steward":
                // Cape/cloak on shoulders + gold chain
                FillRect(pixels, w, h, 4, 11, 3, 8, Multiply(cfg.TunicDark, 1.1f));
                FillRect(pixels, w, h, 17, 11, 3, 8, Multiply(cfg.TunicDark, 1.1f));
                // Gold chain across chest
                DrawLine(pixels, w, h, new Point(8, 12), new Point(15, 12), new Color(210, 176, 64));
                SetPixel(pixels, w, h, 11, 13, new Color(210, 176, 64));
                break;
            case "foreman":
                // Helmet on head
                FillRect(pixels, w, h, 8, 1, 8, 3, new Color(140, 140, 148));
                FillRect(pixels, w, h, 7, 3, 10, 1, new Color(160, 160, 168));
                // Helmet highlight
                FillRect(pixels, w, h, 10, 1, 4, 1, new Color(180, 180, 188));
                break;
            case "builder":
                // Tool at hip (hammer silhouette)
                FillRect(pixels, w, h, 19, 17, 2, 5, new Color(92, 72, 42));
                FillRect(pixels, w, h, 18, 17, 4, 2, new Color(140, 140, 148));
                break;
        }

        // Outline
        DrawBorderRect(pixels, w, h, 4, 1, 16, 30, new Color(26, 24, 24));

        return CreateTexture(gd, w, h, pixels);
    }

    private void GenerateRoleSprites(GraphicsDevice gd)
    {
        RoleSprites.Clear();
        string[] cities = { "aldenford", "riverwatch", "blackharbor" };
        string[] roles = { "steward", "vendor", "foreman", "builder" };

        foreach (var cityId in cities)
        {
            var theme = GetCityColorTheme(cityId);
            foreach (var role in roles)
            {
                var config = new HumanoidSpriteConfig
                {
                    TunicDark = theme.Dark,
                    TunicLight = theme.Light,
                    PantsColor = new Color(52, 44, 36),
                    BootColor = new Color(58, 42, 28),
                    BeltColor = new Color(90, 70, 40),
                    SkinColor = new Color(236, 208, 180),
                    HairColor = theme.Hair,
                    HairStyle = role == "steward" ? 3 : role == "foreman" ? 0 : role == "builder" ? 1 : 0,
                    Role = role
                };
                string key = $"{cityId}_{role}";
                RoleSprites[key] = CreateDetailedHumanoid(gd, config);
            }
        }
    }

    private static (Color Dark, Color Light, Color Hair) GetCityColorTheme(string cityId)
    {
        return cityId.ToLowerInvariant() switch
        {
            "aldenford" => (new Color(70, 100, 170), new Color(95, 130, 200), new Color(66, 52, 36)),
            "riverwatch" => (new Color(50, 120, 100), new Color(80, 160, 130), new Color(90, 68, 40)),
            "blackharbor" => (new Color(100, 60, 130), new Color(130, 85, 160), new Color(44, 36, 52)),
            _ => (new Color(104, 128, 146), new Color(150, 176, 196), new Color(80, 60, 40))
        };
    }

    private BuildingSprite CreateBuildingSprite(GraphicsDevice gd, BuildingDefinition def, int variantSeed)
    {
        int wTiles = Math.Max(1, def.FootprintWidth);
        int hTiles = Math.Max(1, def.FootprintHeight);
        int width = (wTiles + hTiles) * 32 + 68;
        int height = (wTiles + hTiles) * 16 + 88;
        int bodyHeight = Math.Clamp(22 + (wTiles + hTiles) * 5 + GetHeightBias(def.Id), 24, 56);
        int roofLift = Math.Clamp(bodyHeight / 3, 8, 16);
        int roofSkew = variantSeed == 0 ? 0 : (variantSeed == 1 ? -3 : 3);
        int roofPeakLift = variantSeed == 2 ? 2 : (variantSeed == 1 ? -1 : 0);

        var pixels = NewTransparent(width, height);

        Point t0 = new(width / 2 + roofSkew, 22 + bodyHeight + roofLift + roofPeakLift);
        Point t1 = new(t0.X + wTiles * 32, t0.Y + wTiles * 16);
        Point t2 = new(t0.X + (wTiles - hTiles) * 32, t0.Y + (wTiles + hTiles) * 16);
        Point t3 = new(t0.X - hTiles * 32, t0.Y + hTiles * 16);

        Point r0 = new(t0.X, t0.Y - bodyHeight);
        Point r1 = new(t1.X, t1.Y - bodyHeight);
        Point r2 = new(t2.X, t2.Y - bodyHeight);
        Point r3 = new(t3.X, t3.Y - bodyHeight);

        var topColor = Multiply(GetTopColor(def.Id), 0.96f + variantSeed * 0.03f);
        var leftColor = Multiply(topColor, 0.8f);
        var rightColor = Multiply(topColor, 0.62f);
        var frontColor = Multiply(topColor, 0.74f);
        var backRightColor = Multiply(topColor, 0.52f);

        FillQuad(pixels, width, height, r0, r1, r2, r3, topColor);
        // Fully enclose the prism: this closes the camera-facing hollow gaps at r1-r2-t2-t1.
        FillQuad(pixels, width, height, r1, r2, t2, t1, backRightColor);
        FillQuad(pixels, width, height, r3, r0, t0, t3, leftColor);
        FillQuad(pixels, width, height, r0, r1, t1, t0, rightColor);
        FillQuad(pixels, width, height, r3, r2, t2, t3, frontColor);

        // Force-ink major silhouette edges so camera-facing seams are always closed.
        DrawThickLine(pixels, width, height, r3, r0, Multiply(topColor, 0.52f), 2);
        DrawThickLine(pixels, width, height, r0, r1, Multiply(topColor, 0.48f), 2);
        DrawThickLine(pixels, width, height, r1, r2, Multiply(topColor, 0.64f), 2);
        DrawThickLine(pixels, width, height, r2, r3, Multiply(topColor, 0.68f), 2);
        DrawThickLine(pixels, width, height, t3, t2, Multiply(frontColor, 0.68f), 2);
        DrawThickLine(pixels, width, height, t0, t3, Multiply(leftColor, 0.7f), 2);
        DrawThickLine(pixels, width, height, t0, t1, Multiply(rightColor, 0.68f), 2);
        DrawThickLine(pixels, width, height, t1, t2, Multiply(backRightColor, 0.7f), 2);
        DrawThickLine(pixels, width, height, t2, r2, Multiply(frontColor, 0.62f), 2);
        DrawThickLine(pixels, width, height, t3, r3, Multiply(frontColor, 0.6f), 2);
        DrawThickLine(pixels, width, height, t1, r1, Multiply(backRightColor, 0.62f), 2);

        AddBuildingDetails(pixels, width, height, def.Id, variantSeed, r0, r1, r2, r3, t0, t1, t2, t3);
        AddWeathering(pixels, width, height, r3.Y, t3.Y, variantSeed);
        FillUnintendedTransparency(pixels, width, height);
        SealPixelGaps(pixels, width, height, 3);

        var exteriorTexture = CreateTexture(gd, width, height, pixels);
        Texture2D? interiorTexture = CreateInteriorSprite(gd, width, height, def.Id, r0, r1, r2, r3, t0, t1, t2, t3);
        return new BuildingSprite(exteriorTexture, interiorTexture, r0);
    }

    private static int GetHeightBias(string id) => id.ToLowerInvariant() switch
    {
        "keep" => 10,
        "gatehouse" => 7,
        "house" => 4,
        "barracks" => 3,
        "wall" => -6,
        "farm" => -7,
        "market" => -5,
        _ => 0
    };

    private static Color GetTopColor(string id) => id.ToLowerInvariant() switch
    {
        "keep" => new Color(190, 185, 180),
        "barracks" => new Color(155, 105, 55),
        "wall" => new Color(175, 175, 180),
        "gatehouse" => new Color(165, 160, 155),
        "house" => new Color(190, 170, 145),
        "market" => new Color(180, 150, 95),
        "farm" => new Color(170, 145, 90),
        "lumbermill" => new Color(145, 102, 58),
        "quarry" => new Color(160, 160, 165),
        _ => new Color(170, 170, 170)
    };

    private static void AddBuildingDetails(
        Color[] pixels, int width, int height, string id, int variantSeed,
        Point r0, Point r1, Point r2, Point r3, Point t0, Point t1, Point t2, Point t3)
    {
        AddMasonryLines(pixels, width, height, r3, r2, t2, t3, new Color(95, 95, 100));
        AddWindowBand(pixels, width, height, r3, r2, t2, t3, new Color(185, 210, 225));
        AddMasonryLines(pixels, width, height, r1, r2, t2, t1, new Color(82, 82, 88));
        AddWindowBand(pixels, width, height, r1, r2, t2, t1, new Color(158, 184, 200));

        switch (id.ToLowerInvariant())
        {
            case "keep":
                AddMasonryLines(pixels, width, height, r3, r0, t0, t3, new Color(90, 90, 95));
                AddFaceCourses(pixels, width, height, r0, r1, t1, t0, new Color(108, 108, 112), 6, 7);
                AddFaceCourses(pixels, width, height, r1, r2, t2, t1, new Color(92, 92, 98), 5, 6);
                FillRect(pixels, width, height, r0.X - 3, r0.Y - 14, 6, 14, new Color(120, 115, 110));
                FillRect(pixels, width, height, r0.X + 1, r0.Y - 18, 2, 14, new Color(185, 50, 50));
                FillRect(pixels, width, height, (t0.X + t1.X) / 2 - 3, (t0.Y + t1.Y) / 2 - 11, 6, 9, new Color(38, 38, 44));
                AddCrenellations(pixels, width, height, r3, r2, new Color(215, 210, 205));
                AddCrenellations(pixels, width, height, r0, r1, new Color(205, 200, 195));
                break;
            case "barracks":
                FillTriangle(pixels, width, height,
                    new Point((r0.X + r1.X) / 2, r0.Y - 10),
                    new Point(r0.X + 8, r0.Y),
                    new Point(r1.X - 8, r1.Y),
                    new Color(140, 50, 40));
                AddRoofRibs(pixels, width, height, r0, r1, new Color(105, 38, 32), 8);
                if (variantSeed > 0)
                {
                    DrawLine(pixels, width, height, new Point(t0.X - 10, t0.Y - 4), new Point(t0.X - 2, t0.Y - 10), new Color(68, 44, 30));
                    DrawLine(pixels, width, height, new Point(t0.X - 2, t0.Y - 10), new Point(t0.X + 8, t0.Y - 4), new Color(68, 44, 30));
                }
                FillRect(pixels, width, height, t0.X - 2, t0.Y - 10, 4, 10, new Color(70, 45, 25));
                FillRect(pixels, width, height, (t3.X + t2.X) / 2 - 2, (t3.Y + t2.Y) / 2 - 7, 4, 7, new Color(55, 35, 20));
                break;
            case "wall":
                for (int i = 0; i < 6; i++)
                    FillRect(pixels, width, height, r3.X + 6 + i * 10, r3.Y - 3, 5, 3, new Color(200, 200, 205));
                AddMasonryLines(pixels, width, height, r3, r2, t2, t3, new Color(105, 105, 115));
                break;
            case "gatehouse":
                FillEllipse(pixels, width, height, t0.X - 8, t0.Y - 12, 16, 12, new Color(30, 30, 35));
                FillRect(pixels, width, height, t0.X - 1, t0.Y - 10, 2, 10, new Color(18, 18, 20));
                AddFaceCourses(pixels, width, height, r3, r2, t2, t3, new Color(95, 95, 100), 5, 6);
                AddFaceCourses(pixels, width, height, r1, r2, t2, t1, new Color(84, 84, 92), 4, 5);
                break;
            case "house":
                FillTriangle(pixels, width, height,
                    new Point((r0.X + r1.X) / 2, r0.Y - 11),
                    new Point(r0.X + 5, r0.Y),
                    new Point(r1.X - 5, r1.Y),
                    new Color(175, 65, 50));
                AddRoofRibs(pixels, width, height, r0, r1, new Color(130, 45, 38), 7);
                if (variantSeed == 1)
                    FillRect(pixels, width, height, t0.X + 10, t0.Y - 8, 5, 2, new Color(110, 66, 42));
                if (variantSeed == 2)
                    FillRect(pixels, width, height, t0.X + 6, t0.Y - 12, 2, 10, new Color(86, 54, 34));
                FillRect(pixels, width, height, t0.X - 2, t0.Y - 10, 4, 8, new Color(80, 55, 30));
                FillRect(pixels, width, height, t0.X + 6, t0.Y - 10, 5, 4, new Color(180, 210, 230));
                FillRect(pixels, width, height, (t3.X + t2.X) / 2 - 1, (t3.Y + t2.Y) / 2 - 8, 2, 5, new Color(190, 210, 225));
                break;
            case "market":
                FillRect(pixels, width, height, t0.X - 12, t0.Y - 11, 24, 5, new Color(210, 60, 55));
                FillRect(pixels, width, height, t0.X - 10, t0.Y - 10, 4, 4, new Color(240, 220, 170));
                FillRect(pixels, width, height, t0.X - 2, t0.Y - 10, 4, 4, new Color(240, 220, 170));
                FillRect(pixels, width, height, t0.X + 6, t0.Y - 10, 4, 4, new Color(240, 220, 170));
                AddStripedAwning(pixels, width, height, t0.X - 12, t0.Y - 11, 24, 5);
                if (variantSeed > 0)
                {
                    DrawLine(pixels, width, height, new Point(t0.X + 12, t0.Y - 6), new Point(t0.X + 18, t0.Y - 10), new Color(72, 60, 46));
                    FillRect(pixels, width, height, t0.X + 17, t0.Y - 11, 5, 3, new Color(180, 148, 84));
                }
                break;
            case "farm":
                for (int i = 0; i < 5; i++)
                    DrawLine(pixels, width, height, new Point(r3.X + 6 + i * 10, r3.Y + 2), new Point(r2.X - 6 + i * 2, r2.Y - 2), new Color(120, 90, 50));
                FillRect(pixels, width, height, t0.X + 10, t0.Y - 10, 8, 8, new Color(140, 80, 45));
                break;
            case "lumbermill":
                FillRect(pixels, width, height, t0.X - 12, t0.Y - 8, 16, 4, new Color(95, 60, 30));
                FillRect(pixels, width, height, t0.X - 10, t0.Y - 4, 12, 3, new Color(120, 78, 40));
                for (int i = 0; i < 4; i++)
                    FillRect(pixels, width, height, t0.X - 12 + i * 4, t0.Y - 8, 2, 7, new Color(72, 46, 25));
                break;
            case "quarry":
                FillQuad(pixels, width, height,
                    new Point(r3.X + 10, r3.Y + 6),
                    new Point(r0.X + 12, r0.Y + 8),
                    new Point(t0.X + 12, t0.Y - 1),
                    new Point(t3.X + 8, t3.Y - 1),
                    new Color(110, 110, 115));
                DrawLine(pixels, width, height, new Point(r3.X + 10, r3.Y + 6), new Point(t0.X + 12, t0.Y - 1), new Color(85, 85, 92));
                break;
        }
    }

    private Texture2D? CreateInteriorSprite(
        GraphicsDevice gd,
        int width,
        int height,
        string buildingId,
        Point r0, Point r1, Point r2, Point r3, Point t0, Point t1, Point t2, Point t3)
    {
        if (!buildingId.Equals("keep", StringComparison.OrdinalIgnoreCase) &&
            !buildingId.Equals("market", StringComparison.OrdinalIgnoreCase) &&
            !buildingId.Equals("barracks", StringComparison.OrdinalIgnoreCase))
            return null;

        var pixels = NewTransparent(width, height);
        Color floor = buildingId.Equals("keep", StringComparison.OrdinalIgnoreCase)
            ? new Color(118, 118, 126)
            : new Color(126, 92, 66);
        FillQuad(pixels, width, height, r3, r0, t0, t3, Multiply(floor, 0.92f));
        FillQuad(pixels, width, height, r0, r1, t1, t0, Multiply(floor, 0.86f));
        FillQuad(pixels, width, height, r3, r2, t2, t3, floor);

        if (buildingId.Equals("keep", StringComparison.OrdinalIgnoreCase))
        {
            FillRect(pixels, width, height, t0.X - 12, t0.Y - 8, 24, 6, new Color(146, 96, 76));
            FillRect(pixels, width, height, t0.X - 3, t0.Y - 14, 6, 10, new Color(156, 72, 62));
            FillRect(pixels, width, height, t3.X + 10, t3.Y - 8, 10, 3, new Color(120, 88, 66));
            FillRect(pixels, width, height, t2.X - 20, t2.Y - 8, 10, 3, new Color(120, 88, 66));
        }
        else if (buildingId.Equals("market", StringComparison.OrdinalIgnoreCase))
        {
            FillRect(pixels, width, height, t3.X + 6, t3.Y - 8, (t2.X - t3.X) - 12, 4, new Color(98, 64, 42));
            for (int i = 0; i < 3; i++)
                FillRect(pixels, width, height, t0.X - 16 + i * 12, t0.Y - 12, 8, 3, i % 2 == 0 ? new Color(170, 132, 74) : new Color(110, 146, 86));
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                FillRect(pixels, width, height, t0.X - 20 + i * 10, t0.Y - 10, 8, 4, new Color(148, 116, 86));
                FillRect(pixels, width, height, t0.X - 20 + i * 10, t0.Y - 9, 8, 1, new Color(190, 176, 142));
            }
            FillRect(pixels, width, height, t2.X - 18, t2.Y - 16, 16, 3, new Color(88, 72, 64));
        }

        return CreateTexture(gd, width, height, pixels);
    }

    private static void AddWeathering(Color[] pixels, int width, int height, int topY, int bottomY, int variant)
    {
        int h = Math.Max(8, bottomY - topY);
        int lowerStart = topY + (int)(h * 0.75f);
        int upperEnd = topY + (int)(h * 0.15f);
        for (int y = Math.Clamp(lowerStart, 0, height - 1); y < Math.Clamp(bottomY, 0, height); y += 3)
        {
            for (int x = 0; x < width; x++)
            {
                Color c = pixels[y * width + x];
                if (c.A == 0) continue;
                if (((x + y + variant * 11) % 9) < 2)
                    pixels[y * width + x] = Multiply(c, 0.84f);
            }
        }

        for (int y = Math.Clamp(topY, 0, height - 1); y <= Math.Clamp(upperEnd, 0, height - 1); y += 2)
        {
            for (int x = 0; x < width; x++)
            {
                Color c = pixels[y * width + x];
                if (c.A == 0) continue;
                if (((x * 3 + y + variant * 7) % 10) < 2)
                    pixels[y * width + x] = Multiply(c, 1.08f);
            }
        }
    }

    private static void AddFaceCourses(
        Color[] pixels, int width, int height,
        Point topLeft, Point topRight, Point bottomRight, Point bottomLeft,
        Color lineColor, int rows, int cols)
    {
        for (int r = 1; r < rows; r++)
        {
            float t = r / (float)rows;
            var a = Vector2.Lerp(new Vector2(topLeft.X, topLeft.Y), new Vector2(bottomLeft.X, bottomLeft.Y), t);
            var b = Vector2.Lerp(new Vector2(topRight.X, topRight.Y), new Vector2(bottomRight.X, bottomRight.Y), t);
            DrawLine(pixels, width, height, new Point((int)a.X, (int)a.Y), new Point((int)b.X, (int)b.Y), lineColor);
        }

        for (int c = 1; c < cols; c++)
        {
            float t = c / (float)cols;
            var a = Vector2.Lerp(new Vector2(topLeft.X, topLeft.Y), new Vector2(topRight.X, topRight.Y), t);
            var b = Vector2.Lerp(new Vector2(bottomLeft.X, bottomLeft.Y), new Vector2(bottomRight.X, bottomRight.Y), t);
            DrawLine(
                pixels, width, height,
                new Point((int)a.X, (int)a.Y + 1),
                new Point((int)b.X, (int)b.Y - 1),
                Multiply(lineColor, 0.9f));
        }
    }

    private static void AddRoofRibs(Color[] pixels, int width, int height, Point left, Point right, Color color, int ribCount)
    {
        for (int i = 1; i < ribCount; i++)
        {
            float t = i / (float)ribCount;
            int x = (int)MathHelper.Lerp(left.X, right.X, t);
            int y = (int)MathHelper.Lerp(left.Y, right.Y, t);
            DrawLine(pixels, width, height, new Point(x, y), new Point(x, y - 6), color);
        }
    }

    private static void AddMasonryLines(Color[] pixels, int width, int height, Point r3, Point r2, Point t2, Point t3, Color color)
    {
        int layers = 5;
        for (int i = 1; i < layers; i++)
        {
            float t = i / (float)layers;
            var a = Vector2.Lerp(new Vector2(r3.X, r3.Y), new Vector2(t3.X, t3.Y), t);
            var b = Vector2.Lerp(new Vector2(r2.X, r2.Y), new Vector2(t2.X, t2.Y), t);
            DrawLine(pixels, width, height, new Point((int)a.X, (int)a.Y), new Point((int)b.X, (int)b.Y), color);
        }
    }

    private static void AddWindowBand(Color[] pixels, int width, int height, Point r3, Point r2, Point t2, Point t3, Color color)
    {
        var left = Vector2.Lerp(new Vector2(r3.X, r3.Y), new Vector2(t3.X, t3.Y), 0.45f);
        var right = Vector2.Lerp(new Vector2(r2.X, r2.Y), new Vector2(t2.X, t2.Y), 0.45f);
        int winCount = 4;
        for (int i = 0; i < winCount; i++)
        {
            float t = (i + 0.5f) / winCount;
            var p = Vector2.Lerp(left, right, t);
            FillRect(pixels, width, height, (int)p.X - 1, (int)p.Y - 2, 2, 3, color);
        }
    }

    private static void AddCrenellations(Color[] pixels, int width, int height, Point left, Point right, Color color)
    {
        int count = 6;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            int x = (int)MathHelper.Lerp(left.X, right.X, t);
            int y = (int)MathHelper.Lerp(left.Y, right.Y, t);
            FillRect(pixels, width, height, x - 2, y - 3, 3, 3, color);
        }
    }

    private static void AddStripedAwning(Color[] pixels, int width, int height, int x, int y, int w, int h)
    {
        for (int xx = 0; xx < w; xx++)
        {
            Color stripe = (xx / 3) % 2 == 0 ? new Color(230, 210, 150) : new Color(190, 50, 45);
            for (int yy = 0; yy < h; yy++)
                SetPixel(pixels, width, height, x + xx, y + yy, stripe);
        }
    }

    private static Color[] NewTransparentTile() => NewTransparent(TileWidth, TileHeight);

    private static Color[] NewTransparent(int width, int height)
    {
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.Transparent;
        return pixels;
    }

    private Texture2D CreateTexture(GraphicsDevice gd, int width, int height, Color[] pixels)
    {
        var texture = new Texture2D(gd, width, height);
        texture.SetData(pixels);
        _ownedTextures.Add(texture);
        return texture;
    }

    private static void FillDiamond(Color[] pixels, int width, int height, Color color)
    {
        int halfW = width / 2;
        int halfH = height / 2;
        for (int y = 0; y < height; y++)
        {
            float ny = Math.Abs((y - halfH) / (float)halfH);
            int span = (int)(halfW * (1f - ny));
            int left = halfW - span;
            int right = halfW + span;
            for (int x = left; x <= right; x++)
                SetPixel(pixels, width, height, x, y, color);
        }
    }

    private static void OutlineDiamond(Color[] pixels, int width, int height, Color color)
    {
        int halfW = width / 2;
        int halfH = height / 2;
        DrawLine(pixels, width, height, new Point(halfW, 0), new Point(width - 1, halfH), color);
        DrawLine(pixels, width, height, new Point(width - 1, halfH), new Point(halfW, height - 1), color);
        DrawLine(pixels, width, height, new Point(halfW, height - 1), new Point(0, halfH), color);
        DrawLine(pixels, width, height, new Point(0, halfH), new Point(halfW, 0), color);
    }

    private static bool IsInsideDiamond(int x, int y, int width, int height)
    {
        float nx = Math.Abs((x - width / 2f) / (width / 2f));
        float ny = Math.Abs((y - height / 2f) / (height / 2f));
        return nx + ny <= 1f;
    }

    private static void FillRect(Color[] pixels, int width, int height, int x, int y, int w, int h, Color color)
    {
        for (int yy = 0; yy < h; yy++)
            for (int xx = 0; xx < w; xx++)
                SetPixel(pixels, width, height, x + xx, y + yy, color);
    }

    private static void DrawBorderRect(Color[] pixels, int width, int height, int x, int y, int w, int h, Color color)
    {
        for (int xx = x; xx < x + w; xx++)
        {
            SetPixel(pixels, width, height, xx, y, color);
            SetPixel(pixels, width, height, xx, y + h - 1, color);
        }
        for (int yy = y; yy < y + h; yy++)
        {
            SetPixel(pixels, width, height, x, yy, color);
            SetPixel(pixels, width, height, x + w - 1, yy, color);
        }
    }

    private static void FillCircle(Color[] pixels, int width, int height, int cx, int cy, int radius, Color color)
    {
        int r2 = radius * radius;
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y <= r2)
                    SetPixel(pixels, width, height, cx + x, cy + y, color);
            }
        }
    }

    private static void FillEllipse(Color[] pixels, int width, int height, int x, int y, int w, int h, Color color)
    {
        float rx = w * 0.5f;
        float ry = h * 0.5f;
        float cx = x + rx;
        float cy = y + ry;
        for (int yy = y; yy < y + h; yy++)
        {
            for (int xx = x; xx < x + w; xx++)
            {
                float nx = (xx - cx) / rx;
                float ny = (yy - cy) / ry;
                if (nx * nx + ny * ny <= 1f)
                    SetPixel(pixels, width, height, xx, yy, color);
            }
        }
    }

    private static void FillTriangle(Color[] pixels, int width, int height, Point a, Point b, Point c, Color color)
    {
        FillTriangle(
            pixels,
            width,
            height,
            new Vector2(a.X, a.Y),
            new Vector2(b.X, b.Y),
            new Vector2(c.X, c.Y),
            color);
    }

    private static void FillTriangle(Color[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        int minX = (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)));
        int maxX = (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X)));
        int minY = (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
        int maxY = (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));

        float area = Edge(a, b, c);
        if (Math.Abs(area) < 0.001f) return;
        const float edgeTolerance = 0.025f;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float w0 = Edge(b, c, p);
                float w1 = Edge(c, a, p);
                float w2 = Edge(a, b, p);
                if ((w0 >= -edgeTolerance && w1 >= -edgeTolerance && w2 >= -edgeTolerance) ||
                    (w0 <= edgeTolerance && w1 <= edgeTolerance && w2 <= edgeTolerance))
                    SetPixel(pixels, width, height, x, y, color);
            }
        }
    }

    private static void FillQuad(Color[] pixels, int width, int height, Point p0, Point p1, Point p2, Point p3, Color color)
    {
        FillTriangle(pixels, width, height, p0, p1, p2, color);
        FillTriangle(pixels, width, height, p0, p2, p3, color);
    }

    private static float Edge(Vector2 a, Vector2 b, Vector2 p) =>
        (p.X - a.X) * (b.Y - a.Y) - (p.Y - a.Y) * (b.X - a.X);

    private static void DrawLine(Color[] pixels, int width, int height, Point start, Point end, Color color)
    {
        int x0 = start.X;
        int y0 = start.Y;
        int x1 = end.X;
        int y1 = end.Y;

        int dx = Math.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            SetPixel(pixels, width, height, x0, y0, color);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy)
            {
                err += dy;
                x0 += sx;
            }
            if (e2 <= dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    private static void DrawThickLine(Color[] pixels, int width, int height, Point start, Point end, Color color, int radius)
    {
        DrawLine(pixels, width, height, start, end, color);
        for (int oy = -radius; oy <= radius; oy++)
        {
            for (int ox = -radius; ox <= radius; ox++)
            {
                if (ox == 0 && oy == 0) continue;
                if (Math.Abs(ox) + Math.Abs(oy) > radius) continue;
                DrawLine(
                    pixels,
                    width,
                    height,
                    new Point(start.X + ox, start.Y + oy),
                    new Point(end.X + ox, end.Y + oy),
                    color);
            }
        }
    }

    private static void SetPixel(Color[] pixels, int width, int height, int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return;
        pixels[y * width + x] = color;
    }

    // Fill tiny transparent cracks caused by rasterization between adjacent faces.
    private static void SealPixelGaps(Color[] pixels, int width, int height, int passes)
    {
        for (int pass = 0; pass < passes; pass++)
        {
            var next = (Color[])pixels.Clone();
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    int idx = y * width + x;
                    if (pixels[idx].A != 0) continue;

                    int count = 0;
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            if (ox == 0 && oy == 0) continue;
                            Color n = pixels[(y + oy) * width + (x + ox)];
                            if (n.A == 0) continue;
                            count++;
                            r += n.R;
                            g += n.G;
                            b += n.B;
                            a += n.A;
                        }
                    }

                    if (count >= 5)
                    {
                        next[idx] = new Color((byte)(r / count), (byte)(g / count), (byte)(b / count), (byte)(a / count));
                    }
                }
            }
            Array.Copy(next, pixels, pixels.Length);
        }
    }

    // Ensure building bodies are visually solid by filling transparent islands that are fully enclosed by sprite pixels.
    private static void FillUnintendedTransparency(Color[] pixels, int width, int height)
    {
        int minX = width, minY = height, maxX = -1, maxY = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].A == 0) continue;
                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < minX || maxY < minY) return;

        bool[] visited = new bool[width * height];
        var queue = new Queue<Point>(128);
        var region = new List<Point>(128);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int idx = y * width + x;
                if (visited[idx] || pixels[idx].A != 0) continue;

                visited[idx] = true;
                queue.Enqueue(new Point(x, y));
                region.Clear();
                bool touchesBound = false;

                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    region.Add(p);
                    if (p.X <= minX || p.X >= maxX || p.Y <= minY || p.Y >= maxY)
                        touchesBound = true;

                    EnqueueIfTransparent(p.X - 1, p.Y);
                    EnqueueIfTransparent(p.X + 1, p.Y);
                    EnqueueIfTransparent(p.X, p.Y - 1);
                    EnqueueIfTransparent(p.X, p.Y + 1);
                }

                if (touchesBound) continue;
                FillRegionByNeighbors(region);
            }
        }

        void EnqueueIfTransparent(int x, int y)
        {
            if (x < minX || x > maxX || y < minY || y > maxY) return;
            int i = y * width + x;
            if (visited[i] || pixels[i].A != 0) return;
            visited[i] = true;
            queue.Enqueue(new Point(x, y));
        }

        void FillRegionByNeighbors(List<Point> points)
        {
            if (points.Count == 0) return;
            foreach (var p in points)
            {
                int count = 0;
                int r = 0, g = 0, b = 0, a = 0;
                for (int oy = -1; oy <= 1; oy++)
                {
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        int nx = p.X + ox;
                        int ny = p.Y + oy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        Color n = pixels[ny * width + nx];
                        if (n.A == 0) continue;
                        count++;
                        r += n.R;
                        g += n.G;
                        b += n.B;
                        a += n.A;
                    }
                }

                if (count >= 2)
                {
                    pixels[p.Y * width + p.X] = new Color((byte)(r / count), (byte)(g / count), (byte)(b / count), (byte)(a / count));
                }
            }
        }
    }

    private static Color Multiply(Color color, float factor)
    {
        return new Color(
            (byte)Math.Clamp((int)(color.R * factor), 0, 255),
            (byte)Math.Clamp((int)(color.G * factor), 0, 255),
            (byte)Math.Clamp((int)(color.B * factor), 0, 255),
            color.A);
    }
}

public struct HumanoidSpriteConfig
{
    public Color TunicDark;
    public Color TunicLight;
    public Color PantsColor;
    public Color BootColor;
    public Color BeltColor;
    public Color SkinColor;
    public Color HairColor;
    public int HairStyle; // 0=short, 1=long, 2=bald, 3=hood
    public string Role;   // vendor, steward, foreman, builder, or ""
}

public readonly record struct BuildingSprite(Texture2D ExteriorTexture, Texture2D? InteriorTexture, Point Origin);
