using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class QuestService
{
    private readonly Dictionary<string, QuestDef> _defs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestRuntimeState> _states = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _completed = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);
    private InventoryService _inventory = null!;

    public event Action? Changed;
    public event Action<QuestSignal>? Signal;

    public IReadOnlyCollection<string> Flags => _flags;
    public IReadOnlyCollection<string> CompletedQuestIds => _completed;

    public void LoadDefinitions(string jsonPath, InventoryService inventory)
    {
        _inventory = inventory;
        string json = File.ReadAllText(jsonPath);
        var defs = JsonSerializer.Deserialize<List<QuestDef>>(json) ?? new List<QuestDef>();
        _defs.Clear();
        foreach (var def in defs)
            _defs[def.Id] = def;
    }

    public void StartNewGame()
    {
        _states.Clear();
        _completed.Clear();
        _flags.Clear();
        foreach (var def in _defs.Values.Where(d => d.AutoStart))
            StartQuest(def.Id);
        EvaluatePassiveObjectives();
        Changed?.Invoke();
    }

    public void LoadState(QuestSave? save)
    {
        if (save == null)
        {
            StartNewGame();
            return;
        }

        _states.Clear();
        foreach (var state in save.ActiveQuests)
            _states[state.QuestId] = state;

        _completed.Clear();
        foreach (var id in save.CompletedQuestIds)
            _completed.Add(id);

        _flags.Clear();
        foreach (var flag in save.Flags)
            _flags.Add(flag);

        EvaluatePassiveObjectives();
        Changed?.Invoke();
    }

    public QuestSave ToSave()
    {
        return new QuestSave
        {
            ActiveQuests = _states.Values.ToList(),
            CompletedQuestIds = _completed.ToList(),
            Flags = _flags.ToList()
        };
    }

    public bool HasFlag(string flag) => _flags.Contains(flag);
    public bool IsQuestCompleted(string questId) => _completed.Contains(questId);
    public bool IsQuestActive(string questId) => _states.ContainsKey(questId);

    public void SetFlag(string flag)
    {
        if (_flags.Add(flag))
            Changed?.Invoke();
    }

    public QuestStartResult StartQuest(string questId)
    {
        if (!_defs.ContainsKey(questId)) return QuestStartResult.NotFound;
        if (_completed.Contains(questId)) return QuestStartResult.AlreadyCompleted;
        if (_states.ContainsKey(questId)) return QuestStartResult.AlreadyActive;

        _states[questId] = new QuestRuntimeState { QuestId = questId };
        Signal?.Invoke(new QuestSignal(QuestSignalType.Accepted, questId));
        Changed?.Invoke();
        return QuestStartResult.Started;
    }

    public void OnTalkToNpc(string npcId)
    {
        AdvanceSimpleObjective("TalkToNpc", o => string.Equals(o.NpcId, npcId, StringComparison.OrdinalIgnoreCase), 1);
    }

    public void OnEnterLocation(string locationId)
    {
        AdvanceSimpleObjective("ReachLocation", o => string.Equals(o.LocationId, locationId, StringComparison.OrdinalIgnoreCase), 1);
    }

    public void OnPerformAction(string actionId)
    {
        AdvanceSimpleObjective("PerformAction", o => string.Equals(o.ActionId, actionId, StringComparison.OrdinalIgnoreCase), 1);
    }

    public bool TryDeliverItem(string npcId, string itemId, int qty)
    {
        if (!_inventory.HasItem(itemId, qty)) return false;
        bool needed = false;

        foreach (var kvp in _states)
        {
            var quest = _defs[kvp.Key];
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var objective = quest.Objectives[i];
                if (!objective.Type.Equals("DeliverItem", StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.Equals(objective.NpcId, npcId, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.Equals(objective.ItemId, itemId, StringComparison.OrdinalIgnoreCase)) continue;
                if (GetObjectiveProgress(kvp.Value, i) >= objective.Quantity) continue;
                needed = true;
            }
        }

        if (!needed) return false;
        if (!_inventory.RemoveItem(itemId, qty)) return false;

        AdvanceSimpleObjective("DeliverItem", o =>
            string.Equals(o.NpcId, npcId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(o.ItemId, itemId, StringComparison.OrdinalIgnoreCase), qty);
        return true;
    }

    public void EvaluatePassiveObjectives()
    {
        foreach (var kvp in _states.ToList())
        {
            var quest = _defs[kvp.Key];
            var state = kvp.Value;
            bool questChanged = false;

            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var objective = quest.Objectives[i];
                int before = GetObjectiveProgress(state, i);
                int after = before;
                if (objective.Type.Equals("AcquireMoney", StringComparison.OrdinalIgnoreCase))
                    after = Math.Max(before, _inventory.Money);
                else if (objective.Type.Equals("AcquireItem", StringComparison.OrdinalIgnoreCase) && objective.ItemId != null)
                    after = Math.Max(before, _inventory.Inventory.GetCount(objective.ItemId));

                if (after > before)
                {
                    state.ObjectiveProgress[i] = after;
                    questChanged = true;
                }
            }

            if (questChanged)
                Signal?.Invoke(new QuestSignal(QuestSignalType.ObjectiveProgress, quest.Id));

            if (IsQuestComplete(quest, state))
                CompleteQuest(quest, state);
        }
    }

    public List<QuestLogEntry> GetQuestLog()
    {
        var entries = new List<QuestLogEntry>();
        foreach (var kvp in _states)
        {
            var def = _defs[kvp.Key];
            var state = kvp.Value;
            var objectives = new List<string>();
            for (int i = 0; i < def.Objectives.Count; i++)
            {
                var obj = def.Objectives[i];
                int current = GetObjectiveProgress(state, i);
                int target = GetObjectiveTarget(obj);
                objectives.Add($"{DescribeObjective(obj)} ({Math.Min(current, target)}/{target})");
            }
            entries.Add(new QuestLogEntry(def.Name, objectives, false));
        }

        foreach (var completedId in _completed)
        {
            if (_defs.TryGetValue(completedId, out var def))
                entries.Add(new QuestLogEntry(def.Name, new List<string> { "Completed" }, true));
        }
        return entries;
    }

    public HashSet<string> GetActiveLocationTargets()
    {
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var state in _states.Values)
        {
            if (!_defs.TryGetValue(state.QuestId, out var quest)) continue;
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var obj = quest.Objectives[i];
                if (GetObjectiveProgress(state, i) >= GetObjectiveTarget(obj)) continue;
                if (obj.Type.Equals("ReachLocation", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(obj.LocationId))
                    targets.Add(obj.LocationId);
            }
        }
        return targets;
    }

    public HashSet<string> GetActiveNpcTargets()
    {
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var state in _states.Values)
        {
            if (!_defs.TryGetValue(state.QuestId, out var quest)) continue;
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var obj = quest.Objectives[i];
                if (GetObjectiveProgress(state, i) >= GetObjectiveTarget(obj)) continue;
                if ((obj.Type.Equals("TalkToNpc", StringComparison.OrdinalIgnoreCase)
                    || obj.Type.Equals("DeliverItem", StringComparison.OrdinalIgnoreCase))
                    && !string.IsNullOrWhiteSpace(obj.NpcId))
                {
                    targets.Add(obj.NpcId!);
                }
            }
        }
        return targets;
    }

    public NpcObjectiveState GetNpcObjectiveState(string npcId)
    {
        if (string.IsNullOrWhiteSpace(npcId))
            return NpcObjectiveState.None;

        bool hasTalkObjective = false;
        bool hasDeliverReady = false;
        foreach (var state in _states.Values)
        {
            if (!_defs.TryGetValue(state.QuestId, out var quest)) continue;
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var obj = quest.Objectives[i];
                if (GetObjectiveProgress(state, i) >= GetObjectiveTarget(obj)) continue;
                if (!string.Equals(obj.NpcId, npcId, StringComparison.OrdinalIgnoreCase)) continue;

                if (obj.Type.Equals("DeliverItem", StringComparison.OrdinalIgnoreCase))
                {
                    hasTalkObjective = true;
                    if (!string.IsNullOrWhiteSpace(obj.ItemId) &&
                        _inventory.HasItem(obj.ItemId, Math.Max(1, obj.Quantity)))
                    {
                        hasDeliverReady = true;
                    }
                }
                else if (obj.Type.Equals("TalkToNpc", StringComparison.OrdinalIgnoreCase))
                {
                    hasTalkObjective = true;
                }
            }
        }

        if (hasDeliverReady) return NpcObjectiveState.TurnInReady;
        if (hasTalkObjective) return NpcObjectiveState.ActiveTarget;
        return NpcObjectiveState.None;
    }

    private void AdvanceSimpleObjective(string type, Func<ObjectiveDef, bool> predicate, int amount)
    {
        bool changedAny = false;
        foreach (var kvp in _states.ToList())
        {
            var quest = _defs[kvp.Key];
            var state = kvp.Value;
            bool questChanged = false;
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                var obj = quest.Objectives[i];
                if (!obj.Type.Equals(type, StringComparison.OrdinalIgnoreCase)) continue;
                if (!predicate(obj)) continue;

                state.ObjectiveProgress[i] = GetObjectiveProgress(state, i) + amount;
                questChanged = true;
                changedAny = true;
            }

            if (questChanged)
                Signal?.Invoke(new QuestSignal(QuestSignalType.ObjectiveProgress, quest.Id));
            if (IsQuestComplete(quest, state))
                CompleteQuest(quest, state);
        }

        if (changedAny)
        {
            EvaluatePassiveObjectives();
            Changed?.Invoke();
        }
    }

    private void CompleteQuest(QuestDef quest, QuestRuntimeState state)
    {
        if (_completed.Contains(quest.Id)) return;
        _completed.Add(quest.Id);
        _states.Remove(quest.Id);

        if (quest.Rewards.Money > 0) _inventory.AddMoney(quest.Rewards.Money);
        foreach (var item in quest.Rewards.Items)
            _inventory.AddItem(item.ItemId, item.Quantity);
        foreach (var flag in quest.Rewards.Flags)
            _flags.Add(flag);
        foreach (var next in quest.NextQuestIds)
            StartQuest(next);

        Signal?.Invoke(new QuestSignal(QuestSignalType.Completed, quest.Id));
        Changed?.Invoke();
    }

    private static int GetObjectiveProgress(QuestRuntimeState state, int index) =>
        state.ObjectiveProgress.TryGetValue(index, out var value) ? value : 0;

    private static int GetObjectiveTarget(ObjectiveDef objective)
    {
        if (objective.Type.Equals("AcquireMoney", StringComparison.OrdinalIgnoreCase)) return Math.Max(1, objective.Amount);
        if (objective.Type.Equals("AcquireItem", StringComparison.OrdinalIgnoreCase)) return Math.Max(1, objective.Quantity);
        if (objective.Type.Equals("DeliverItem", StringComparison.OrdinalIgnoreCase)) return Math.Max(1, objective.Quantity);
        return 1;
    }

    private static string DescribeObjective(ObjectiveDef objective)
    {
        return objective.Type switch
        {
            "TalkToNpc" => $"Talk to {objective.NpcId}",
            "AcquireMoney" => $"Acquire {objective.Amount} gold",
            "AcquireItem" => $"Acquire {objective.ItemId} x{objective.Quantity}",
            "DeliverItem" => $"Deliver {objective.ItemId} x{objective.Quantity} to {objective.NpcId}",
            "ReachLocation" => $"Reach {objective.LocationId}",
            "PerformAction" => $"Perform action: {objective.ActionId}",
            _ => objective.Type
        };
    }

    private static bool IsQuestComplete(QuestDef quest, QuestRuntimeState state)
    {
        for (int i = 0; i < quest.Objectives.Count; i++)
        {
            if (GetObjectiveProgress(state, i) < GetObjectiveTarget(quest.Objectives[i]))
                return false;
        }
        return true;
    }
}

public enum QuestStartResult
{
    Started,
    AlreadyActive,
    AlreadyCompleted,
    NotFound
}

public enum QuestSignalType
{
    Accepted,
    ObjectiveProgress,
    Completed
}

public sealed record QuestSignal(QuestSignalType Type, string QuestId);
public sealed record QuestLogEntry(string Title, List<string> Objectives, bool Completed);

public enum NpcObjectiveState
{
    None,
    ActiveTarget,
    TurnInReady
}
