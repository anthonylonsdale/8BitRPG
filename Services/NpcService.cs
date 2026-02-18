using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Entities;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class NpcService
{
    private readonly List<Npc> _allNpcs = new();
    private readonly List<Npc> _activeNpcs = new();
    private readonly Random _wanderRandom = new(127);
    public IReadOnlyList<Npc> Npcs => _activeNpcs;
    public IReadOnlyList<Npc> AllNpcs => _allNpcs;

    public void Load(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var defs = JsonSerializer.Deserialize<List<NpcDef>>(json) ?? new List<NpcDef>();
        _allNpcs.Clear();
        _activeNpcs.Clear();
        foreach (var def in defs)
        {
            _allNpcs.Add(new Npc
            {
                Id = def.Id,
                Name = def.Name,
                DialogueId = def.DialogueId,
                Role = def.Role,
                CityId = def.CityId,
                TilePosition = new Vector2(def.TileX, def.TileY),
                CanShop = def.CanShop,
                HomePosition = new Vector2(def.TileX, def.TileY),
                WanderTarget = new Vector2(def.TileX, def.TileY),
                WanderIdleTimer = (float)_wanderRandom.NextDouble() * 1.5f
            });
        }
    }

    public void SetActiveCity(string cityId)
    {
        _activeNpcs.Clear();
        foreach (var npc in _allNpcs)
        {
            if (npc.CityId.Equals(cityId, StringComparison.OrdinalIgnoreCase))
            {
                npc.HomePosition = npc.TilePosition;
                npc.WanderTarget = npc.TilePosition;
                npc.WanderIdleTimer = 0.4f + (float)_wanderRandom.NextDouble() * 1.2f;
                npc.IsMoving = false;
                npc.IsWanderer = true;
                npc.WanderSpeed = npc.Role.Equals("citizen", StringComparison.OrdinalIgnoreCase)
                    ? 0.9f + (float)_wanderRandom.NextDouble() * 0.35f
                    : 0.5f + (float)_wanderRandom.NextDouble() * 0.2f;
                _activeNpcs.Add(npc);
            }
        }
    }

    public Npc? GetNearestInteractable(Vector2 playerTilePos, float radius)
    {
        float bestDist2 = radius * radius;
        Npc? best = null;
        foreach (var npc in _activeNpcs)
        {
            float d2 = Vector2.DistanceSquared(playerTilePos, npc.TilePosition);
            if (d2 <= bestDist2)
            {
                bestDist2 = d2;
                best = npc;
            }
        }
        return best;
    }

    public Npc? GetById(string id) =>
        _allNpcs.FirstOrDefault(n => n.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public Npc? GetActiveById(string id) =>
        _activeNpcs.FirstOrDefault(n => n.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public bool IsTileBlocked(int tileX, int tileY)
    {
        foreach (var npc in _activeNpcs)
        {
            int nx = (int)MathF.Floor(npc.TilePosition.X);
            int ny = (int)MathF.Floor(npc.TilePosition.Y);
            if (nx == tileX && ny == tileY)
                return true;
        }
        return false;
    }

    public List<NpcSave> ToSave() =>
        _allNpcs.Select(n => new NpcSave
        {
            Id = n.Id,
            TileX = n.TilePosition.X,
            TileY = n.TilePosition.Y
        }).ToList();

    public void ApplySave(List<NpcSave>? saves)
    {
        if (saves == null) return;
        foreach (var save in saves)
        {
            var npc = GetById(save.Id);
            if (npc != null)
            {
                npc.TilePosition = new Vector2(save.TileX, save.TileY);
                npc.HomePosition = npc.TilePosition;
                npc.WanderTarget = npc.TilePosition;
            }
        }
    }

    public void UpdateWander(float dt, MapService map, BuildingManager buildingManager)
    {
        foreach (var npc in _activeNpcs)
        {
            if (!npc.IsWanderer) continue;

            if (!npc.IsMoving)
            {
                npc.WanderIdleTimer -= dt;
                if (npc.WanderIdleTimer > 0f) continue;
                if (!TryPickTarget(npc, map, buildingManager))
                {
                    npc.WanderIdleTimer = 0.5f + (float)_wanderRandom.NextDouble() * 0.8f;
                    continue;
                }
                npc.IsMoving = true;
            }

            Vector2 delta = npc.WanderTarget - npc.TilePosition;
            float distance = delta.Length();
            if (distance < 0.05f)
            {
                npc.TilePosition = npc.WanderTarget;
                npc.IsMoving = false;
                npc.WanderIdleTimer = 0.35f + (float)_wanderRandom.NextDouble() * 1.5f;
                continue;
            }

            delta /= Math.Max(0.001f, distance);
            float speed = Math.Max(0.3f, npc.WanderSpeed);
            Vector2 next = npc.TilePosition + delta * speed * dt;
            int tx = (int)MathF.Round(next.X);
            int ty = (int)MathF.Round(next.Y);
            if (IsWalkable(tx, ty, map, buildingManager))
                npc.TilePosition = next;
            else
                npc.IsMoving = false;
        }
    }

    private bool TryPickTarget(Npc npc, MapService map, BuildingManager buildingManager)
    {
        int radius = npc.Role.Equals("citizen", StringComparison.OrdinalIgnoreCase) ? 8 : 3;
        for (int i = 0; i < 16; i++)
        {
            int tx = (int)MathF.Round(npc.HomePosition.X) + _wanderRandom.Next(-radius, radius + 1);
            int ty = (int)MathF.Round(npc.HomePosition.Y) + _wanderRandom.Next(-radius, radius + 1);
            if (!IsWalkable(tx, ty, map, buildingManager)) continue;
            npc.WanderTarget = new Vector2(tx + 0.2f, ty + 0.2f);
            return true;
        }
        return false;
    }

    private bool IsWalkable(int tx, int ty, MapService map, BuildingManager buildingManager)
    {
        if (!map.InBounds(tx, ty)) return false;
        if (map.GroundTiles[tx, ty] == MapService.GroundWater) return false;
        if (buildingManager.IsTileOccupied(tx, ty)) return false;
        return true;
    }
}
