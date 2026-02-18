using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.Services;

public class LocationService
{
    private readonly Dictionary<string, LocationDef> _locations = new();
    private readonly HashSet<string> _playerInside = new();

    public IReadOnlyDictionary<string, LocationDef> Locations => _locations;

    public void Load(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var defs = JsonSerializer.Deserialize<List<LocationDef>>(json) ?? new List<LocationDef>();
        _locations.Clear();
        foreach (var def in defs)
            _locations[def.Id] = def;
        _playerInside.Clear();
    }

    public LocationDef? Get(string id) =>
        _locations.TryGetValue(id, out var loc) ? loc : null;

    public bool IsInside(string locationId, Vector2 tilePos)
    {
        if (!_locations.TryGetValue(locationId, out var loc)) return false;
        var rect = new Rectangle(loc.X, loc.Y, loc.Width, loc.Height);
        return rect.Contains((int)tilePos.X, (int)tilePos.Y);
    }

    public List<string> UpdateAndGetEntered(Vector2 tilePos)
    {
        var entered = new List<string>();
        foreach (var loc in _locations.Values)
        {
            bool inside = new Rectangle(loc.X, loc.Y, loc.Width, loc.Height).Contains((int)tilePos.X, (int)tilePos.Y);
            if (inside && !_playerInside.Contains(loc.Id))
            {
                _playerInside.Add(loc.Id);
                entered.Add(loc.Id);
            }
            else if (!inside && _playerInside.Contains(loc.Id))
            {
                _playerInside.Remove(loc.Id);
            }
        }
        return entered;
    }

    public IEnumerable<LocationDef> GetAll() => _locations.Values.OrderBy(l => l.Id);
}
