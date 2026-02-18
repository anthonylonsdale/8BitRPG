using System;
using System.Collections.Generic;
using System.Linq;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class ReputationService
{
    private readonly Dictionary<string, int> _rep = new(StringComparer.OrdinalIgnoreCase);

    public int Get(string npcId) => _rep.TryGetValue(npcId, out var value) ? value : 0;

    public void Set(string npcId, int value) => _rep[npcId] = value;

    public void Add(string npcId, int delta) => _rep[npcId] = Get(npcId) + delta;

    public List<ReputationSave> ToSave() =>
        _rep.Select(k => new ReputationSave { NpcId = k.Key, Value = k.Value }).ToList();

    public void Load(List<ReputationSave>? entries)
    {
        _rep.Clear();
        if (entries == null) return;
        foreach (var entry in entries)
            _rep[entry.NpcId] = entry.Value;
    }
}
