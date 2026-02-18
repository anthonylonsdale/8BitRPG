using System;
using System.Collections.Generic;
using System.Linq;
using CastleBuilder.Engine;
using CastleBuilder.Models;
using CastleBuilder.Services;
using CastleBuilder.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Rendering;

public class RenderSystem
{
    private static readonly Vector2[] OutlineOffsetsFar =
    {
        new(-2, 0), new(2, 0), new(0, -2), new(0, 2),
        new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
        new(-2, -1), new(2, 1)
    };

    private static readonly Vector2[] OutlineOffsetsMid =
    {
        new(-1, 0), new(1, 0), new(0, -1), new(0, 1),
        new(-1, -1), new(1, 1)
    };

    private static readonly Vector2[] OutlineOffsetsNear =
    {
        new(-1, 0), new(1, 0), new(0, 1), new(0, -1)
    };
    private readonly MapService _map;
    private readonly BuildingManager _buildingManager;
    private readonly PlacementService _placementService;
    private readonly SpriteGenerator _sprites;
    private readonly ParticleSystem _particles;
    private readonly PlayerService _player;
    private readonly NpcService _npcs;
    private readonly CastlePlotRegion _plot;
    private readonly QuestService _quests;
    private readonly LocationService _locations;
    private readonly CitizenSystem _citizens;
    private readonly Dictionary<string, float> _buildingRoofAlpha = new(StringComparer.OrdinalIgnoreCase);

    private Texture2D _pixel = null!;
    private float _waterTimer;
    private int _waterFrame;
    private float _smokeTimer;
    private float _indicatorTime;
    private readonly Random _random = new(11);
    public Point CursorTile { get; set; }
    public float ViewZoom { get; set; } = 1f;

    public RenderSystem(
        MapService map,
        BuildingManager buildingManager,
        PlacementService placementService,
        SpriteGenerator sprites,
        ParticleSystem particles,
        PlayerService player,
        NpcService npcs,
        CastlePlotRegion plot,
        QuestService quests,
        LocationService locations)
    {
        _map = map;
        _buildingManager = buildingManager;
        _placementService = placementService;
        _sprites = sprites;
        _particles = particles;
        _player = player;
        _npcs = npcs;
        _plot = plot;
        _quests = quests;
        _locations = locations;
        _citizens = new CitizenSystem(_map);
    }

    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _waterTimer += dt;
        if (_waterTimer >= 0.35f)
        {
            _waterTimer = 0f;
            _waterFrame = (_waterFrame + 1) % _sprites.WaterTiles.Length;
        }

        _smokeTimer += dt;
        if (_smokeTimer >= 0.22f)
        {
            _smokeTimer = 0f;
            SpawnBuildingSmoke();
        }

        _particles.Update(gameTime);
        _indicatorTime += dt;
        _citizens.Update(gameTime);

        foreach (var building in _buildingManager.Buildings)
        {
            string key = $"{building.TileX},{building.TileY}";
            float current = _buildingRoofAlpha.TryGetValue(key, out var a) ? a : 1f;
            float target = 1f;
            if (building.Definition != null &&
                (building.Definition.Id.Equals("keep", StringComparison.OrdinalIgnoreCase) ||
                 building.Definition.Id.Equals("market", StringComparison.OrdinalIgnoreCase) ||
                 building.Definition.Id.Equals("barracks", StringComparison.OrdinalIgnoreCase)))
            {
                float d = DistanceToFootprint(_player.Player.TilePosition, building);
                // Keep roofs opaque until the player is almost at the footprint.
                if (d <= 0.05f) target = 0f;
                else if (d >= 0.90f) target = 1f;
                else target = (d - 0.05f) / 0.85f;
            }
            _buildingRoofAlpha[key] = MathHelper.Lerp(current, target, Math.Clamp(dt * 3f, 0f, 1f));
        }
    }

    public void InitializeCitizens(Point center)
    {
        _citizens.InitializeVillage(10, center);
    }

    public void SpawnPlacementDust(PlacedBuilding building)
    {
        if (building.Definition == null) return;
        var center = GetFootprintCenter(building.TileX, building.TileY,
            building.Definition.FootprintWidth, building.Definition.FootprintHeight);
        _particles.SpawnDust(center + new Vector2(0f, 6f));
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        DrawGround(spriteBatch);
        DrawWater(spriteBatch);
        DrawDecorations(spriteBatch);
        DrawPlotBoundary(spriteBatch);
        DrawObjectiveMarkers(spriteBatch);
        DrawShadows(spriteBatch);
        DrawBuildings(spriteBatch);
        DrawNpcs(spriteBatch);
        _citizens.Draw(spriteBatch, _sprites.CitizenSpriteVariants, _sprites.CitizenSprite);
        DrawPlayer(spriteBatch);
        _particles.Draw(spriteBatch, _pixel);
        DrawCursorHighlight(spriteBatch);
        DrawPlacementGhost(spriteBatch);
    }

    private void DrawGround(SpriteBatch spriteBatch)
    {
        for (int y = 0; y < _map.Height; y++)
        {
            for (int x = 0; x < _map.Width; x++)
            {
                int type = _map.GroundTiles[x, y];
                if (type == MapService.GroundWater) continue;

                Texture2D tex = type switch
                {
                    MapService.GroundDirt => _sprites.DirtTile,
                    MapService.GroundStonePath => _sprites.StonePathTile,
                    _ => _sprites.GrassTiles[_map.GroundVariant[x, y] % _sprites.GrassTiles.Length]
                };
                DrawTile(spriteBatch, tex, x, y);
            }
        }
    }

    private void DrawWater(SpriteBatch spriteBatch)
    {
        for (int y = 0; y < _map.Height; y++)
        {
            for (int x = 0; x < _map.Width; x++)
            {
                if (_map.GroundTiles[x, y] != MapService.GroundWater) continue;
                DrawTile(spriteBatch, _sprites.WaterTiles[_waterFrame], x, y);
            }
        }
    }

    private void DrawDecorations(SpriteBatch spriteBatch)
    {
        for (int y = 0; y < _map.Height; y++)
        {
            for (int x = 0; x < _map.Width; x++)
            {
                if (_buildingManager.IsTileOccupied(x, y)) continue;

                int decoration = _map.DecorationLayer[x, y];
                if (decoration == 0) continue;
                if (!_sprites.DecorationTextures.TryGetValue(decoration, out var tex)) continue;

                Vector2 pos = IsometricHelper.TileToScreen(x, y);
                var drawPos = pos - new Vector2(tex.Width / 2f, tex.Height - 16f);
                spriteBatch.Draw(_pixel, new Rectangle((int)pos.X - 5, (int)pos.Y - 1, 10, 3), new Color(0, 0, 0, 60));
                spriteBatch.Draw(tex, drawPos, Color.White);
            }
        }
    }

    private void DrawPlotBoundary(SpriteBatch spriteBatch)
    {
        Color c = _plot.IsGranted ? new Color(80, 210, 160, 130) : new Color(210, 95, 80, 120);
        // Scale boundary visibility with zoom
        Color cStrong = _plot.IsGranted ? new Color(80, 210, 160, 170) : new Color(210, 95, 80, 160);
        Color usedC = ViewZoom < 0.7f ? cStrong : c;

        for (int x = _plot.PlotBounds.Left; x < _plot.PlotBounds.Right; x++)
        {
            DrawTileOutline(spriteBatch, x, _plot.PlotBounds.Top, usedC);
            DrawTileOutline(spriteBatch, x, _plot.PlotBounds.Bottom - 1, usedC);
        }
        for (int y = _plot.PlotBounds.Top; y < _plot.PlotBounds.Bottom; y++)
        {
            DrawTileOutline(spriteBatch, _plot.PlotBounds.Left, y, usedC);
            DrawTileOutline(spriteBatch, _plot.PlotBounds.Right - 1, y, usedC);
        }

        // Excavation marker with pulsing highlight
        float pulse = 0.7f + 0.3f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 4f));
        DrawTileOutline(spriteBatch, _plot.ExcavationMarker.X, _plot.ExcavationMarker.Y, new Color(240, 220, 120, (int)(200 * pulse)));
        if (!_plot.IsExcavated && _plot.IsGranted)
        {
            Vector2 markerScreen = IsometricHelper.TileToScreen(_plot.ExcavationMarker.X, _plot.ExcavationMarker.Y);
            DrawGroundPulse(spriteBatch, markerScreen, new Color(240, 220, 120, (int)(50 * pulse)));
        }
    }

    private void DrawShadows(SpriteBatch spriteBatch)
    {
        float shadowAlphaScale = GetShadowAlphaScale();
        foreach (var building in _buildingManager.Buildings.OrderBy(b => b.TileX + b.TileY).ThenBy(b => b.TileX))
        {
            if (building.Definition == null) continue;
            int fw = building.Definition.FootprintWidth;
            int fh = building.Definition.FootprintHeight;
            Vector2 center = GetFootprintCenter(building.TileX, building.TileY, fw, fh) + new Vector2(8f, 6f);
            DrawFootprintDiamond(spriteBatch, center, fw, fh, new Color(0, 0, 0, (int)(65 * shadowAlphaScale)));
        }
    }

    private void DrawBuildings(SpriteBatch spriteBatch)
    {
        foreach (var building in _buildingManager.Buildings.OrderBy(b => b.TileX + b.TileY).ThenBy(b => b.TileX))
        {
            if (building.Definition == null) continue;
            if (!_sprites.BuildingTextures.TryGetValue(building.DefinitionId, out var sprite)) continue;
            if (_sprites.BuildingVariants.TryGetValue(building.DefinitionId, out var variants) && variants.Length > 0)
            {
                int variantIndex = Math.Abs((building.TileX * 17 + building.TileY * 31) % variants.Length);
                sprite = variants[variantIndex];
            }
            Vector2 anchor = IsometricHelper.TileToScreen(building.TileX, building.TileY);
            var drawPos = anchor - new Vector2(sprite.Origin.X, sprite.Origin.Y);
            string key = $"{building.TileX},{building.TileY}";
            float roofAlpha = _buildingRoofAlpha.TryGetValue(key, out var a) ? a : 1f;

            if (sprite.InteriorTexture != null && roofAlpha < 0.99f)
                spriteBatch.Draw(sprite.InteriorTexture, drawPos, Color.White * (1f - roofAlpha));
            spriteBatch.Draw(sprite.ExteriorTexture, drawPos, Color.White * roofAlpha);
        }
    }

    private void DrawNpcs(SpriteBatch spriteBatch)
    {
        foreach (var npc in _npcs.Npcs.OrderBy(n => n.TilePosition.X + n.TilePosition.Y))
        {
            Vector2 screen = new(
                (npc.TilePosition.X - npc.TilePosition.Y) * (IsometricHelper.TileWidth / 2f),
                (npc.TilePosition.X + npc.TilePosition.Y) * (IsometricHelper.TileHeight / 2f));
            DrawEntityShadow(spriteBatch, screen);
            string spriteKey = $"{npc.CityId}_{npc.Role}";
            Texture2D body;
            if (!_sprites.RoleSprites.TryGetValue(spriteKey, out body!))
                body = npc.Role == "vendor" ? _sprites.VendorSprite : _sprites.CitizenSpriteVariants[Math.Abs(npc.Id.GetHashCode()) % Math.Max(1, _sprites.CitizenSpriteVariants.Length)];
            var pos = new Vector2(screen.X - body.Width / 2f, screen.Y - body.Height + 2f);
            spriteBatch.Draw(body, pos, Color.White);
        }
    }

    private void DrawObjectiveMarkers(SpriteBatch spriteBatch)
    {
        var locationTargets = _quests.GetActiveLocationTargets();
        foreach (var locId in locationTargets)
        {
            var loc = _locations.Get(locId);
            if (loc == null) continue;
            int cx = loc.X + loc.Width / 2;
            int cy = loc.Y + loc.Height / 2;
            Vector2 screen = IsometricHelper.TileToScreen(cx, cy);
            float pulse = 0.7f + 0.3f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 5f + cx * 0.1f + cy * 0.08f));
            int topY = (int)screen.Y - 42;

            // Outer glow for far-zoom readability
            if (ViewZoom < 0.8f)
            {
                int glowSize = ViewZoom < 0.55f ? 18 : 12;
                spriteBatch.Draw(_pixel, new Rectangle((int)screen.X - glowSize / 2, topY - 2, glowSize, glowSize),
                    new Color(255, 230, 120, (int)(40 * pulse)));
            }

            DrawBeacon(spriteBatch, (int)screen.X, topY, new Color(255, 228, 120, (int)(220 * pulse)));
            spriteBatch.Draw(_pixel, new Rectangle((int)screen.X - 1, (int)screen.Y - 26, 2, 14), new Color(245, 218, 120, (int)(170 * pulse)));
            DrawGroundPulse(spriteBatch, screen, new Color(255, 230, 140, (int)(80 * pulse)));
        }
    }

    private void DrawPlayer(SpriteBatch spriteBatch)
    {
        Vector2 screen = _player.GetWorldScreenPosition();

        // Ground presence ring for readability at all zoom levels
        int ringW = ViewZoom < 0.65f ? 20 : 16;
        int ringH = ViewZoom < 0.65f ? 8 : 6;
        float pulse = 0.6f + 0.4f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 3f));
        spriteBatch.Draw(_pixel, new Rectangle((int)screen.X - ringW / 2, (int)screen.Y - ringH / 2, ringW, ringH), new Color(80, 130, 210, (int)(55 * pulse)));

        DrawEntityShadow(spriteBatch, screen);
        var body = _sprites.PlayerSprite;
        var pos = new Vector2(screen.X - body.Width / 2f, screen.Y - body.Height + 2f);
        spriteBatch.Draw(body, pos, Color.White);
    }

    private void DrawEntityShadow(SpriteBatch spriteBatch, Vector2 screen)
    {
        int w = ViewZoom < 0.65f ? 14 : 12;
        int h = ViewZoom < 0.65f ? 4 : 3;
        int a = (int)(90 * GetShadowAlphaScale());
        spriteBatch.Draw(_pixel, new Rectangle((int)screen.X - w / 2, (int)screen.Y - 2, w, h), new Color(0, 0, 0, a));
    }

    private void DrawNpcIndicator(SpriteBatch spriteBatch, CastleBuilder.Entities.Npc npc, Vector2 screen)
    {
        var questState = _quests.GetNpcObjectiveState(npc.Id);
        bool roleQuestGiver = npc.Role.Equals("steward", StringComparison.OrdinalIgnoreCase) ||
                              npc.Role.Equals("foreman", StringComparison.OrdinalIgnoreCase) ||
                              npc.Role.Equals("builder", StringComparison.OrdinalIgnoreCase);
        bool showQuest = questState != NpcObjectiveState.None || roleQuestGiver;

        float phase = (npc.TilePosition.X * 0.31f + npc.TilePosition.Y * 0.21f);
        float bob = MathF.Sin(_indicatorTime * 2.9f + phase) * 1.8f;
        float pulse = 0.78f + 0.22f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 5.1f + phase * 1.9f));
        int iconY = (int)(screen.Y - 28 + bob);
        if (showQuest)
        {
            Color badge = questState switch
            {
                NpcObjectiveState.TurnInReady => new Color(96, 214, 132),
                NpcObjectiveState.ActiveTarget => new Color(255, 220, 112),
                _ => new Color(120, 132, 142)
            };
            if (questState != NpcObjectiveState.None)
                badge = Color.Lerp(badge, Color.White, 0.18f * pulse);

            DrawBadge(spriteBatch, new Vector2(screen.X, iconY), badge * (0.88f + 0.12f * pulse), new Color(20, 22, 24, 230), true);
            spriteBatch.Draw(_pixel, new Rectangle((int)screen.X - 1, (int)screen.Y - 23, 2, 9), new Color(255, 238, 160, (int)(130 * pulse)));
            DrawGroundPulse(spriteBatch, screen, new Color(255, 232, 146, (int)(54 * pulse)));

            if (questState == NpcObjectiveState.TurnInReady)
                DrawQuestionGlyph(spriteBatch, (int)screen.X, iconY - 4, new Color(20, 35, 25));
            else
                DrawExclamationGlyph(spriteBatch, (int)screen.X, iconY - 4, new Color(28, 28, 20));
        }

        if (npc.CanShop)
        {
            int shopOffsetX = showQuest ? 12 : 0;
            float shopPulse = 0.86f + 0.14f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 4.2f + phase * 2.4f));
            DrawBadge(
                spriteBatch,
                new Vector2(screen.X + shopOffsetX, iconY + 1),
                new Color(202, 164, 88) * shopPulse,
                new Color(45, 28, 12, 220),
                shopPulse > 0.95f);
            DrawCoinGlyph(spriteBatch, (int)screen.X + shopOffsetX, iconY - 1, new Color(244, 225, 142), new Color(92, 70, 30));
        }
    }

    private void DrawBeacon(SpriteBatch spriteBatch, int centerX, int topY, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(centerX - 2, topY + 2, 4, 8), color);
        spriteBatch.Draw(_pixel, new Rectangle(centerX - 5, topY + 10, 10, 2), color * 0.9f);
        spriteBatch.Draw(_pixel, new Rectangle(centerX - 3, topY, 6, 3), color);
        DrawBorder(spriteBatch, new Rectangle(centerX - 3, topY, 6, 12), new Color(60, 50, 30, 220));
    }

    private void DrawGroundPulse(SpriteBatch spriteBatch, Vector2 center, Color color)
    {
        int w = ViewZoom < 0.8f ? 30 : 24;
        int h = ViewZoom < 0.8f ? 10 : 8;
        spriteBatch.Draw(_pixel, new Rectangle((int)center.X - w / 2, (int)center.Y - h / 2, w, h), color);
    }

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle rect, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, 1, rect.Height), color);
        spriteBatch.Draw(_pixel, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), color);
    }

    private void DrawBadge(SpriteBatch spriteBatch, Vector2 center, Color fill, Color border, bool emphasize)
    {
        int cx = (int)center.X;
        int cy = (int)center.Y;
        int r = emphasize ? 5 : 4;
        spriteBatch.Draw(_pixel, new Rectangle(cx - r, cy - r, r * 2, r * 2), fill);
        spriteBatch.Draw(_pixel, new Rectangle(cx - r - 1, cy - r - 1, r * 2 + 2, 1), border);
        spriteBatch.Draw(_pixel, new Rectangle(cx - r - 1, cy + r, r * 2 + 2, 1), border);
        spriteBatch.Draw(_pixel, new Rectangle(cx - r - 1, cy - r - 1, 1, r * 2 + 2), border);
        spriteBatch.Draw(_pixel, new Rectangle(cx + r, cy - r - 1, 1, r * 2 + 2), border);
    }

    private void DrawExclamationGlyph(SpriteBatch spriteBatch, int x, int y, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(x - 1, y - 2, 2, 4), color);
        spriteBatch.Draw(_pixel, new Rectangle(x - 1, y + 3, 2, 1), color);
    }

    private void DrawQuestionGlyph(SpriteBatch spriteBatch, int x, int y, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(x - 1, y - 2, 2, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(x + 1, y - 1, 1, 2), color);
        spriteBatch.Draw(_pixel, new Rectangle(x - 1, y + 1, 2, 1), color);
        spriteBatch.Draw(_pixel, new Rectangle(x - 1, y + 3, 2, 1), color);
    }

    private void DrawCoinGlyph(SpriteBatch spriteBatch, int x, int y, Color fill, Color rim)
    {
        spriteBatch.Draw(_pixel, new Rectangle(x - 2, y - 2, 4, 4), fill);
        spriteBatch.Draw(_pixel, new Rectangle(x - 2, y - 2, 4, 1), rim);
        spriteBatch.Draw(_pixel, new Rectangle(x - 2, y + 1, 4, 1), rim);
        spriteBatch.Draw(_pixel, new Rectangle(x - 2, y - 2, 1, 4), rim);
        spriteBatch.Draw(_pixel, new Rectangle(x + 1, y - 2, 1, 4), rim);
    }

    private void DrawCursorHighlight(SpriteBatch spriteBatch)
    {
        DrawFootprintDiamond(spriteBatch, IsometricHelper.TileToScreen(CursorTile.X, CursorTile.Y), 1, 1, new Color(255, 255, 255, 18));
        DrawTileOutline(spriteBatch, CursorTile.X, CursorTile.Y, new Color(255, 255, 255, 120));
    }

    private void DrawPlacementGhost(SpriteBatch spriteBatch)
    {
        if (!_placementService.IsActive || _placementService.SelectedDefinition == null)
            return;

        var def = _placementService.SelectedDefinition;
        if (!_sprites.BuildingTextures.TryGetValue(def.Id, out var sprite))
            return;

        Color tint = _placementService.IsPlacementValid
            ? new Color(130, 230, 130, 210)
            : new Color(230, 100, 100, 210);

        var ghostTile = _placementService.GhostTile;
        Vector2 anchor = IsometricHelper.TileToScreen(ghostTile.X, ghostTile.Y);
        var drawPos = anchor - new Vector2(sprite.Origin.X, sprite.Origin.Y);
        spriteBatch.Draw(sprite.ExteriorTexture, drawPos, tint);
    }

    private void DrawTile(SpriteBatch spriteBatch, Texture2D texture, int tileX, int tileY)
    {
        Vector2 center = IsometricHelper.TileToScreen(tileX, tileY);
        var drawPos = center - new Vector2(SpriteGenerator.TileWidth / 2f, SpriteGenerator.TileHeight / 2f);
        spriteBatch.Draw(texture, drawPos, Color.White);
    }

    private void DrawTileOutline(SpriteBatch spriteBatch, int tileX, int tileY, Color color)
    {
        Vector2 center = IsometricHelper.TileToScreen(tileX, tileY);
        int hw = IsometricHelper.TileWidth / 2;
        int hh = IsometricHelper.TileHeight / 2;
        DrawLine(spriteBatch, center + new Vector2(0, -hh), center + new Vector2(hw, 0), color);
        DrawLine(spriteBatch, center + new Vector2(hw, 0), center + new Vector2(0, hh), color);
        DrawLine(spriteBatch, center + new Vector2(0, hh), center + new Vector2(-hw, 0), color);
        DrawLine(spriteBatch, center + new Vector2(-hw, 0), center + new Vector2(0, -hh), color);
    }

    private void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color)
    {
        Vector2 diff = end - start;
        float length = diff.Length();
        float angle = (float)Math.Atan2(diff.Y, diff.X);
        spriteBatch.Draw(_pixel, start, null, color, angle, Vector2.Zero, new Vector2(length, 1f), SpriteEffects.None, 0f);
    }

    private void SpawnBuildingSmoke()
    {
        foreach (var building in _buildingManager.Buildings)
        {
            if (building.Definition == null) continue;
            if (!CanEmitSmoke(building.Definition.Id)) continue;
            if (_random.NextDouble() > 0.65) continue;

            Vector2 anchor = IsometricHelper.TileToScreen(building.TileX, building.TileY);
            Vector2 offset = building.Definition.Id.Equals("keep", StringComparison.OrdinalIgnoreCase)
                ? new Vector2(8f, -40f)
                : new Vector2(4f, -26f);
            _particles.SpawnSmoke(anchor + offset);
        }
    }

    private static bool CanEmitSmoke(string id) =>
        id.Equals("house", StringComparison.OrdinalIgnoreCase) ||
        id.Equals("keep", StringComparison.OrdinalIgnoreCase) ||
        id.Equals("barracks", StringComparison.OrdinalIgnoreCase) ||
        id.Equals("lumbermill", StringComparison.OrdinalIgnoreCase) ||
        id.Equals("market", StringComparison.OrdinalIgnoreCase);

    private static Vector2 GetFootprintCenter(int tileX, int tileY, int footprintW, int footprintH)
    {
        Vector2 sum = Vector2.Zero;
        int count = 0;
        for (int dx = 0; dx < footprintW; dx++)
            for (int dy = 0; dy < footprintH; dy++)
            {
                sum += IsometricHelper.TileToScreen(tileX + dx, tileY + dy);
                count++;
            }
        return sum / Math.Max(1, count);
    }

    private static float DistanceToFootprint(Vector2 playerPos, PlacedBuilding building)
    {
        if (building.Definition == null)
            return float.MaxValue;

        float minX = building.TileX;
        float minY = building.TileY;
        float maxX = building.TileX + building.Definition.FootprintWidth;
        float maxY = building.TileY + building.Definition.FootprintHeight;

        float dx = playerPos.X < minX ? minX - playerPos.X :
                   playerPos.X > maxX ? playerPos.X - maxX : 0f;
        float dy = playerPos.Y < minY ? minY - playerPos.Y :
                   playerPos.Y > maxY ? playerPos.Y - maxY : 0f;

        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private void DrawFootprintDiamond(SpriteBatch spriteBatch, Vector2 center, int footprintW, int footprintH, Color color)
    {
        int halfW = (footprintW + footprintH) * 16;
        int halfH = (footprintW + footprintH) * 8;
        for (int y = -halfH; y <= halfH; y++)
        {
            float ratio = 1f - Math.Abs(y) / (float)Math.Max(1, halfH);
            int lineHalfWidth = (int)(halfW * ratio);
            if (lineHalfWidth <= 0) continue;
            spriteBatch.Draw(_pixel, new Rectangle((int)center.X - lineHalfWidth, (int)center.Y + y, lineHalfWidth * 2, 1), color);
        }
    }

    private Vector2[] GetOutlineOffsetsForZoom()
    {
        if (ViewZoom < 0.55f)
            return OutlineOffsetsFar;
        if (ViewZoom < 0.85f)
            return OutlineOffsetsMid;
        return OutlineOffsetsNear;
    }

    private float GetOutlineAlphaScale() =>
        ViewZoom < 0.55f ? 1.35f :
        ViewZoom < 0.85f ? 1.15f :
        1f;

    private float GetShadowAlphaScale() =>
        ViewZoom < 0.55f ? 1.35f :
        ViewZoom < 0.85f ? 1.15f :
        1f;
}
