using System;
using System.Collections.Generic;
using CastleBuilder.Engine;
using CastleBuilder.Models;
using CastleBuilder.Services;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Rendering;

public class OverworldRenderer
{
    public const int OverTileWidth = 32;
    public const int OverTileHeight = 16;

    private readonly OverworldService _overworld;
    private readonly SpriteGenerator _sprites;
    private Texture2D _pixel = null!;
    private SpriteFont? _font;

    private float _indicatorTime;
    private float _trailTimer;
    private float _dayNightTime;
    private readonly Queue<Vector2> _trail = new();

    public OverworldRenderer(OverworldService overworld, SpriteGenerator sprites)
    {
        _overworld = overworld;
        _sprites = sprites;
    }

    public void LoadContent(GraphicsDevice gd)
    {
        _pixel = new Texture2D(gd, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void SetFont(SpriteFont font)
    {
        _font = font;
    }

    public void Update(GameTime gameTime, Vector2 playerPos)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _indicatorTime += dt;
        _dayNightTime += dt;

        _trailTimer += dt;
        if (_trailTimer >= 0.08f)
        {
            _trailTimer = 0f;
            _trail.Enqueue(playerPos);
            while (_trail.Count > 40)
                _trail.Dequeue();
        }
    }

    public void Draw(SpriteBatch sb, Vector2 playerPos, IEnumerable<CityDef> cities, string currentCityId, CityDef? nearbyCity)
    {
        DrawTerrain(sb);
        DrawTrail(sb);
        DrawCityMarkers(sb, cities, currentCityId, nearbyCity);
        DrawPlayerMarker(sb, playerPos);
        DrawDayNightOverlay(sb);
        DrawCompass(sb, 840, 490);
    }

    public Vector2 OverworldTileToScreen(float tileX, float tileY)
    {
        float screenX = (tileX - tileY) * (OverTileWidth / 2f);
        float screenY = (tileX + tileY) * (OverTileHeight / 2f);
        return new Vector2(screenX, screenY);
    }

    public Vector2 GetPlayerScreenPosition(Vector2 overworldPos)
    {
        return OverworldTileToScreen(overworldPos.X, overworldPos.Y);
    }

    private void DrawTerrain(SpriteBatch sb)
    {
        for (int y = 0; y < OverworldService.Height; y++)
        {
            for (int x = 0; x < OverworldService.Width; x++)
            {
                int tile = _overworld.Tiles[x, y];
                float h = _overworld.HeightMap[x, y];

                Color color = tile switch
                {
                    (int)OverworldTile.Road => new Color(172, 142, 94),
                    (int)OverworldTile.Forest => new Color(34, 82, 38),
                    (int)OverworldTile.Water => new Color(38, 92, 150),
                    (int)OverworldTile.Mountain => new Color(118, 118, 128),
                    (int)OverworldTile.Hill => new Color(110, 132, 94),
                    (int)OverworldTile.Shoreline => new Color(198, 178, 126),
                    _ => GrassFromHeight(h)
                };

                Vector2 screen = OverworldTileToScreen(x, y);
                DrawOverworldDiamond(sb, screen, color);

                if (tile == (int)OverworldTile.Forest)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int ox = ((x * 37 + y * 19 + i * 11) % 9) - 4;
                        int oy = ((x * 13 + y * 31 + i * 7) % 5) - 2;
                        sb.Draw(_pixel, new Rectangle((int)screen.X + ox - 1, (int)screen.Y + oy - 5, 3, 3), new Color(26, 62, 28, 200));
                    }
                }
                else if (tile == (int)OverworldTile.Water)
                {
                    int shimmer = (int)((MathF.Sin(_indicatorTime * 3f + x * 0.5f + y * 0.2f) * 0.5f + 0.5f) * 2f);
                    sb.Draw(_pixel, new Rectangle((int)screen.X - 3, (int)screen.Y - 2, 6, 1), new Color(160, 200, 235, 60 + shimmer * 30));
                }
                else if (tile == (int)OverworldTile.Road)
                {
                    sb.Draw(_pixel, new Rectangle((int)screen.X - 7, (int)screen.Y - 1, 14, 1), new Color(96, 74, 48, 170));
                    sb.Draw(_pixel, new Rectangle((int)screen.X - 7, (int)screen.Y + 1, 14, 1), new Color(96, 74, 48, 170));
                }
                else if (tile == (int)OverworldTile.Hill)
                {
                    sb.Draw(_pixel, new Rectangle((int)screen.X - 4, (int)screen.Y + 2, 8, 1), new Color(80, 94, 70, 130));
                }
                else if (tile == (int)OverworldTile.Shoreline)
                {
                    sb.Draw(_pixel, new Rectangle((int)screen.X - 5, (int)screen.Y + 2, 10, 1), new Color(178, 198, 210, 120));
                }
            }
        }
    }

    private void DrawTrail(SpriteBatch sb)
    {
        if (_trail.Count <= 1)
            return;

        int idx = 0;
        int count = _trail.Count;
        foreach (var p in _trail)
        {
            float t = idx / (float)Math.Max(1, count - 1);
            byte a = (byte)(26 + t * 120);
            Vector2 s = OverworldTileToScreen(p.X, p.Y);
            sb.Draw(_pixel, new Rectangle((int)s.X - 1, (int)s.Y - 1, 2, 2), new Color((byte)140, (byte)176, (byte)232, a));
            idx++;
        }
    }

    private void DrawCityMarkers(SpriteBatch sb, IEnumerable<CityDef> cities, string currentCityId, CityDef? nearbyCity)
    {
        foreach (var city in cities)
        {
            Vector2 screen = OverworldTileToScreen(city.WorldX, city.WorldY);
            bool isCurrent = city.Id.Equals(currentCityId, StringComparison.OrdinalIgnoreCase);
            bool isNearby = nearbyCity != null && city.Id.Equals(nearbyCity.Id, StringComparison.OrdinalIgnoreCase);

            Color markerColor = isCurrent ? new Color(240, 220, 160) : new Color(180, 170, 155);
            float pulse = isNearby ? 0.8f + 0.2f * (0.5f + 0.5f * MathF.Sin(_indicatorTime * 4f)) : 1f;

            sb.Draw(_pixel, new Rectangle((int)screen.X - 12, (int)screen.Y - 18, 24, 18), markerColor * pulse);
            sb.Draw(_pixel, new Rectangle((int)screen.X - 14, (int)screen.Y - 26, 5, 26), markerColor * pulse * 0.9f);
            sb.Draw(_pixel, new Rectangle((int)screen.X + 9, (int)screen.Y - 26, 5, 26), markerColor * pulse * 0.9f);
            sb.Draw(_pixel, new Rectangle((int)screen.X - 2, (int)screen.Y - 30, 4, 12), markerColor * pulse * 0.9f);
            DrawBorder(sb, new Rectangle((int)screen.X - 14, (int)screen.Y - 30, 28, 30), isCurrent ? new Color(200, 180, 120) : new Color(100, 90, 75));

            if (_font != null)
            {
                Vector2 namePos = new((int)screen.X - 28, (int)screen.Y + 6);
                sb.DrawString(_font, city.Name, namePos + new Vector2(1f, 1f), new Color(10, 10, 10, 180));
                sb.DrawString(_font, city.Name, namePos, new Color(220, 212, 188));
            }

            if (isNearby)
            {
                int glowA = (int)(70 * pulse);
                sb.Draw(_pixel, new Rectangle((int)screen.X - 18, (int)screen.Y - 32, 36, 40), new Color(255, 230, 120, glowA));
            }
        }
    }

    private void DrawPlayerMarker(SpriteBatch sb, Vector2 playerPos)
    {
        Vector2 screen = OverworldTileToScreen(playerPos.X, playerPos.Y);
        float bob = MathF.Sin(_indicatorTime * 3f) * 1.5f;

        Color markerColor = new Color(80, 140, 220);
        int cx = (int)screen.X;
        int cy = (int)(screen.Y + bob);

        sb.Draw(_pixel, new Rectangle(cx - 1, cy - 4, 2, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 2, cy - 3, 4, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 3, cy - 2, 6, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 4, cy - 1, 8, 2), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 3, cy + 1, 6, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 2, cy + 2, 4, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 1, cy + 3, 2, 1), markerColor);
        sb.Draw(_pixel, new Rectangle(cx - 1, cy - 1, 2, 2), Color.White);
    }

    private void DrawDayNightOverlay(SpriteBatch sb)
    {
        float t = (_dayNightTime % 180f) / 180f;
        Color tint = t switch
        {
            < 0.25f => Color.Lerp(new Color(255, 185, 132, 44), new Color(255, 240, 220, 14), t / 0.25f),
            < 0.5f => Color.Lerp(new Color(255, 240, 220, 14), new Color(248, 186, 210, 30), (t - 0.25f) / 0.25f),
            < 0.75f => Color.Lerp(new Color(248, 186, 210, 30), new Color(90, 120, 210, 52), (t - 0.5f) / 0.25f),
            _ => Color.Lerp(new Color(90, 120, 210, 52), new Color(255, 185, 132, 44), (t - 0.75f) / 0.25f)
        };

        sb.Draw(_pixel, new Rectangle(-1400, -900, 2800, 1800), tint);
    }

    private void DrawCompass(SpriteBatch sb, int x, int y)
    {
        var panel = new Rectangle(x, y, 72, 72);
        sb.Draw(_pixel, panel, new Color(16, 18, 22, 150));
        DrawBorder(sb, panel, new Color(128, 140, 156, 180));

        int cx = x + 36;
        int cy = y + 36;
        sb.Draw(_pixel, new Rectangle(cx - 1, cy - 24, 2, 48), new Color(204, 214, 228));
        sb.Draw(_pixel, new Rectangle(cx - 24, cy - 1, 48, 2), new Color(204, 214, 228));
        sb.Draw(_pixel, new Rectangle(cx - 16, cy - 16, 32, 1), new Color(176, 190, 206));
        sb.Draw(_pixel, new Rectangle(cx - 16, cy + 15, 32, 1), new Color(176, 190, 206));

        if (_font != null)
        {
            sb.DrawString(_font, "N", new Vector2(cx - 4, y + 4), new Color(236, 232, 220));
            sb.DrawString(_font, "S", new Vector2(cx - 4, y + 58), new Color(236, 232, 220));
            sb.DrawString(_font, "W", new Vector2(x + 4, cy - 6), new Color(236, 232, 220));
            sb.DrawString(_font, "E", new Vector2(x + 60, cy - 6), new Color(236, 232, 220));
        }
    }

    private static Color GrassFromHeight(float h)
    {
        if (h > 0.68f) return new Color(88, 152, 76);
        if (h < 0.38f) return new Color(52, 110, 48);
        return new Color(70, 132, 58);
    }

    private void DrawOverworldDiamond(SpriteBatch sb, Vector2 center, Color color)
    {
        int hw = OverTileWidth / 2;
        int hh = OverTileHeight / 2;
        for (int y = -hh; y <= hh; y++)
        {
            float ratio = 1f - Math.Abs(y) / (float)Math.Max(1, hh);
            int lineHalfWidth = (int)(hw * ratio);
            if (lineHalfWidth <= 0) continue;
            sb.Draw(_pixel, new Rectangle((int)center.X - lineHalfWidth, (int)center.Y + y, lineHalfWidth * 2, 1), color);
        }
    }

    private void DrawBorder(SpriteBatch sb, Rectangle rect, Color color)
    {
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 1), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), color);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, 1, rect.Height), color);
        sb.Draw(_pixel, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), color);
    }
}
