using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class BuildingCatalog
{
    private readonly Dictionary<string, BuildingDefinition> _definitions = new();

    public IReadOnlyDictionary<string, BuildingDefinition> Definitions => _definitions;

    public void Load(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var list = JsonSerializer.Deserialize<List<BuildingDefinition>>(json)
            ?? throw new InvalidOperationException("Failed to parse buildings.json");

        _definitions.Clear();
        foreach (var def in list)
            _definitions[def.Id] = def;
    }

    public BuildingDefinition? Get(string id) =>
        _definitions.TryGetValue(id, out var def) ? def : null;

    public List<BuildingDefinition> GetAll() => _definitions.Values.ToList();

    public List<BuildingDefinition> GetByCategory(string category) =>
        _definitions.Values.Where(d => d.Category == category).ToList();
}
