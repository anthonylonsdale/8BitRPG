using System;
using System.Collections.Generic;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class CharacterService
{
    private static readonly string[] SkillKeys = { "Stewardship", "Trade", "Labor", "Engineering" };

    public CharacterProfile Profile { get; private set; } = new();

    public void StartNewUnconfigured()
    {
        Profile = new CharacterProfile
        {
            Name = "Alden",
            Archetype = "Builder",
            IsConfigured = false,
            Skills = CreateBaseSkills()
        };
    }

    public void Configure(string archetype)
    {
        var skills = CreateBaseSkills();
        switch (archetype)
        {
            case "Merchant":
                skills["Trade"].Level = 3;
                skills["Stewardship"].Level = 2;
                break;
            case "Forester":
                skills["Labor"].Level = 3;
                skills["Engineering"].Level = 2;
                break;
            default:
                archetype = "Builder";
                skills["Engineering"].Level = 3;
                skills["Stewardship"].Level = 2;
                break;
        }

        Profile.Archetype = archetype;
        Profile.IsConfigured = true;
        Profile.Skills = skills;
        Profile.Name = archetype switch
        {
            "Merchant" => "Serin",
            "Forester" => "Rowan",
            _ => "Alden"
        };
    }

    public void Load(CharacterSave? save)
    {
        if (save == null)
        {
            StartNewUnconfigured();
            return;
        }

        Profile = new CharacterProfile
        {
            Name = string.IsNullOrWhiteSpace(save.Name) ? "Alden" : save.Name,
            Archetype = string.IsNullOrWhiteSpace(save.Archetype) ? "Builder" : save.Archetype,
            IsConfigured = save.IsConfigured,
            Skills = save.Skills.Count == 0 ? CreateBaseSkills() : save.Skills
        };
        EnsureSkills();
    }

    public CharacterSave ToSave()
    {
        return new CharacterSave
        {
            Name = Profile.Name,
            Archetype = Profile.Archetype,
            IsConfigured = Profile.IsConfigured,
            Skills = new Dictionary<string, SkillState>(Profile.Skills, StringComparer.OrdinalIgnoreCase)
        };
    }

    public void GainSkillXp(string skill, int amount)
    {
        if (amount <= 0) return;
        EnsureSkills();
        var state = Profile.Skills[skill];
        state.Xp += amount;
        while (state.Xp >= XpForNextLevel(state.Level))
        {
            state.Xp -= XpForNextLevel(state.Level);
            state.Level++;
        }
    }

    public int GetSkillLevel(string skill)
    {
        EnsureSkills();
        return Profile.Skills.TryGetValue(skill, out var state) ? state.Level : 1;
    }

    public int GetGatherBonus(string resourceType)
    {
        int labor = GetSkillLevel("Labor");
        return resourceType == "wood" || resourceType == "stone" ? labor / 3 : 0;
    }

    public float GetBuyMultiplierModifier()
    {
        int trade = GetSkillLevel("Trade");
        return Math.Clamp(1f - trade * 0.03f, 0.72f, 1f);
    }

    public float GetSellMultiplier()
    {
        int trade = GetSkillLevel("Trade");
        return Math.Clamp(0.75f + trade * 0.025f, 0.75f, 1.05f);
    }

    public float GetBuildMaterialMultiplier()
    {
        int eng = GetSkillLevel("Engineering");
        return Math.Clamp(1f - eng * 0.03f, 0.7f, 1f);
    }

    public int GetReputationBonus()
    {
        int steward = GetSkillLevel("Stewardship");
        return steward >= 4 ? 1 : 0;
    }

    private static int XpForNextLevel(int level) => 60 + level * 30;

    private void EnsureSkills()
    {
        foreach (var key in SkillKeys)
        {
            if (!Profile.Skills.ContainsKey(key))
                Profile.Skills[key] = new SkillState();
        }
    }

    private static Dictionary<string, SkillState> CreateBaseSkills()
    {
        return new Dictionary<string, SkillState>(StringComparer.OrdinalIgnoreCase)
        {
            ["Stewardship"] = new SkillState(),
            ["Trade"] = new SkillState(),
            ["Labor"] = new SkillState(),
            ["Engineering"] = new SkillState()
        };
    }
}
