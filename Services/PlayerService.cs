using System;
using CastleBuilder.Entities;
using CastleBuilder.Engine;
using CastleBuilder.Services;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class PlayerService
{
    private readonly MapService _map;
    private readonly BuildingManager _buildings;
    private readonly NpcService _npcs;

    public Player Player { get; } = new();
    public float MaxSpeedTiles { get; set; } = 4.8f;
    public float Acceleration { get; set; } = 18f;
    public float Friction { get; set; } = 14f;
    public float CollisionRadiusTiles { get; set; } = 0.28f;

    public PlayerService(MapService map, BuildingManager buildings, NpcService npcs)
    {
        _map = map;
        _buildings = buildings;
        _npcs = npcs;
    }

    public void SpawnAt(float tileX, float tileY)
    {
        Player.TilePosition = new Vector2(tileX, tileY);
        Player.Velocity = Vector2.Zero;
    }

    public void UpdateFixed(float dt, Vector2 inputAxis)
    {
        Vector2 target = inputAxis * MaxSpeedTiles;
        if (inputAxis != Vector2.Zero)
            Player.Velocity = Vector2.Lerp(Player.Velocity, target, 1f - MathF.Exp(-Acceleration * dt));
        else
            Player.Velocity = Vector2.Lerp(Player.Velocity, Vector2.Zero, 1f - MathF.Exp(-Friction * dt));

        Vector2 pos = Player.TilePosition;
        Vector2 next = pos + Player.Velocity * dt;

        Vector2 xMove = new(next.X, pos.Y);
        if (IsPassable(xMove))
            pos.X = xMove.X;
        else
            Player.Velocity = new Vector2(0f, Player.Velocity.Y);

        Vector2 yMove = new(pos.X, next.Y);
        if (IsPassable(yMove))
            pos.Y = yMove.Y;
        else
            Player.Velocity = new Vector2(Player.Velocity.X, 0f);

        Player.TilePosition = ClampInsideWorld(pos);
    }

    public void UpdateFixedOverworld(float dt, Vector2 inputAxis, OverworldService overworld)
    {
        float overworldSpeed = 8f;
        Vector2 target = inputAxis * overworldSpeed;
        if (inputAxis != Vector2.Zero)
            Player.Velocity = Vector2.Lerp(Player.Velocity, target, 1f - MathF.Exp(-Acceleration * dt));
        else
            Player.Velocity = Vector2.Lerp(Player.Velocity, Vector2.Zero, 1f - MathF.Exp(-Friction * dt));

        Vector2 pos = Player.OverworldPosition;
        Vector2 next = pos + Player.Velocity * dt;

        Vector2 xMove = new(next.X, pos.Y);
        if (overworld.IsPassable((int)MathF.Floor(xMove.X), (int)MathF.Floor(xMove.Y)))
            pos.X = xMove.X;
        else
            Player.Velocity = new Vector2(0f, Player.Velocity.Y);

        Vector2 yMove = new(pos.X, next.Y);
        if (overworld.IsPassable((int)MathF.Floor(yMove.X), (int)MathF.Floor(yMove.Y)))
            pos.Y = yMove.Y;
        else
            Player.Velocity = new Vector2(Player.Velocity.X, 0f);

        pos.X = Math.Clamp(pos.X, 0.1f, OverworldService.Width - 1.1f);
        pos.Y = Math.Clamp(pos.Y, 0.1f, OverworldService.Height - 1.1f);
        Player.OverworldPosition = pos;
    }

    public Vector2 GetWorldScreenPosition()
    {
        return new Vector2(
            (Player.TilePosition.X - Player.TilePosition.Y) * (IsometricHelper.TileWidth / 2f),
            (Player.TilePosition.X + Player.TilePosition.Y) * (IsometricHelper.TileHeight / 2f));
    }

    private Vector2 ClampInsideWorld(Vector2 p)
    {
        return new Vector2(
            Math.Clamp(p.X, 0.1f, _map.Width - 1.1f),
            Math.Clamp(p.Y, 0.1f, _map.Height - 1.1f));
    }

    private bool IsPassable(Vector2 tilePos)
    {
        float r = CollisionRadiusTiles;
        Vector2[] samples =
        {
            tilePos + new Vector2(-r, -r),
            tilePos + new Vector2(r, -r),
            tilePos + new Vector2(-r, r),
            tilePos + new Vector2(r, r)
        };

        foreach (var sample in samples)
        {
            int tx = (int)MathF.Floor(sample.X);
            int ty = (int)MathF.Floor(sample.Y);
            if (!_map.InBounds(tx, ty)) return false;
            if (_map.GroundTiles[tx, ty] == MapService.GroundWater) return false;
            if (_buildings.IsTileOccupied(tx, ty)) return false;
        }
        return true;
    }
}
