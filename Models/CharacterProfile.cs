using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CastleBuilder.Models;

public class CharacterProfile
{
    public string Name { get; set; } = "Alden";
    public string Archetype { get; set; } = "Builder";
    public bool IsConfigured { get; set; }
    public Dictionary<string, SkillState> Skills { get; set; } = new();
}

public class SkillState
{
    [JsonPropertyName("level")]
    public int Level { get; set; } = 1;

    [JsonPropertyName("xp")]
    public int Xp { get; set; }
}

public class CharacterSave
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("archetype")]
    public string Archetype { get; set; } = "";

    [JsonPropertyName("isConfigured")]
    public bool IsConfigured { get; set; }

    [JsonPropertyName("skills")]
    public Dictionary<string, SkillState> Skills { get; set; } = new();
}
