using System;
using System.Collections.Generic;
using CastleBuilder.Engine;
using CastleBuilder.Services;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Rendering;

public class CitizenSystem
{
    private readonly List<Citizen> _citizens = new();
    private readonly Random _random = new(77);
    private readonly MapService _map;

    public CitizenSystem(MapService map)
    {
        _map = map;
    }

    public void InitializeVillage(int count, Point center)
    {
        _citizens.Clear();
        for (int i = 0; i < count; i++)
        {
            var start = new Vector2(
                center.X + _random.Next(-6, 7),
                center.Y + _random.Next(-6, 7));
            _citizens.Add(new Citizen
            {
                TilePos = ClampToMap(start),
                TargetTile = ClampToMap(start + new Vector2(_random.Next(-3, 4), _random.Next(-3, 4))),
                Speed = 0.6f + (float)_random.NextDouble() * 0.55f,
                Color = i % 2 == 0 ? new Color(225, 205, 170) : new Color(185, 195, 220),
                VariantIndex = _random.Next(0, 4)
            });
        }
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        for (int i = 0; i < _citizens.Count; i++)
        {
            var c = _citizens[i];
            Vector2 delta = c.TargetTile - c.TilePos;
            if (delta.LengthSquared() < 0.02f)
            {
                c.TargetTile = PickNearbyTarget(c.TilePos);
            }
            else
            {
                delta.Normalize();
                c.TilePos += delta * c.Speed * dt;
                c.TilePos = ClampToMap(c.TilePos);
            }
            _citizens[i] = c;
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D[] variants, Texture2D fallback)
    {
        if (variants == null || variants.Length == 0)
            variants = new[] { fallback };

        foreach (var citizen in _citizens)
        {
            Vector2 pos = new(
                (citizen.TilePos.X - citizen.TilePos.Y) * (IsometricHelper.TileWidth / 2f),
                (citizen.TilePos.X + citizen.TilePos.Y) * (IsometricHelper.TileHeight / 2f));
            int idx = Math.Abs(citizen.VariantIndex % variants.Length);
            Texture2D sprite = variants[idx];
            var drawPos = new Vector2(pos.X - sprite.Width / 2f, pos.Y - sprite.Height + 2f);
            spriteBatch.Draw(sprite, drawPos, Color.White * 0.95f);
        }
    }

    private Vector2 PickNearbyTarget(Vector2 from)
    {
        for (int i = 0; i < 8; i++)
        {
            var candidate = ClampToMap(from + new Vector2(_random.Next(-4, 5), _random.Next(-4, 5)));
            int tx = (int)candidate.X;
            int ty = (int)candidate.Y;
            if (_map.InBounds(tx, ty) && _map.GroundTiles[tx, ty] != MapService.GroundWater)
                return candidate;
        }

        return ClampToMap(from + new Vector2(1, 0));
    }

    private Vector2 ClampToMap(Vector2 p)
    {
        return new Vector2(
            Math.Clamp(p.X, 0f, _map.Width - 1),
            Math.Clamp(p.Y, 0f, _map.Height - 1));
    }

    private struct Citizen
    {
        public Vector2 TilePos;
        public Vector2 TargetTile;
        public float Speed;
        public Color Color;
        public int VariantIndex;
    }
}
