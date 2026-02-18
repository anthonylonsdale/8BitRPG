using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class DialogueService
{
    private readonly Dictionary<string, DialogueNodeDef> _nodes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<DialogueChoiceDef> _availableChoices = new();
    private DialogueSession? _session;
    private DialogueNodeDef? _currentNode;
    private readonly List<DialogueLine> _transcript = new();

    public bool IsOpen => _session != null && _currentNode != null;
    public DialogueNodeDef? CurrentNode => _currentNode;
    public IReadOnlyList<DialogueChoiceDef> AvailableChoices => _availableChoices;
    public IReadOnlyList<DialogueLine> Transcript => _transcript;

    public void Load(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var nodes = JsonSerializer.Deserialize<List<DialogueNodeDef>>(json) ?? new List<DialogueNodeDef>();
        _nodes.Clear();
        foreach (var node in nodes)
            _nodes[node.Id] = node;
    }

    public void StartDialogue(string npcId, string startNodeId, QuestService quests, InventoryService inventory, ReputationService reputation)
    {
        if (!_nodes.TryGetValue(startNodeId, out var node))
            return;

        _session = new DialogueSession { NpcId = npcId, CurrentNodeId = startNodeId };
        _currentNode = node;
        _transcript.Clear();
        _transcript.Add(new DialogueLine(node.Speaker, node.Text, false));
        RefreshChoices(quests, inventory, reputation);
    }

    public List<DialogueEventDef> Choose(int choiceIndex, QuestService quests, InventoryService inventory, ReputationService reputation)
    {
        if (_session == null || _currentNode == null) return new List<DialogueEventDef>();
        if (choiceIndex < 0 || choiceIndex >= _availableChoices.Count) return new List<DialogueEventDef>();

        var choice = _availableChoices[choiceIndex];
        var events = choice.Events.ToList();
        _transcript.Add(new DialogueLine("You", choice.Text, true));

        if (string.IsNullOrWhiteSpace(choice.NextId))
        {
            Close();
            return events;
        }

        if (!_nodes.TryGetValue(choice.NextId!, out var next))
        {
            Close();
            return events;
        }

        _session.CurrentNodeId = next.Id;
        _currentNode = next;
        _transcript.Add(new DialogueLine(next.Speaker, next.Text, false));
        if (_transcript.Count > 10)
            _transcript.RemoveRange(0, _transcript.Count - 10);
        RefreshChoices(quests, inventory, reputation);
        return events;
    }

    public void Close()
    {
        _session = null;
        _currentNode = null;
        _availableChoices.Clear();
        _transcript.Clear();
    }

    private void RefreshChoices(QuestService quests, InventoryService inventory, ReputationService reputation)
    {
        _availableChoices.Clear();
        if (_currentNode == null) return;
        foreach (var choice in _currentNode.Choices)
        {
            if (IsChoiceAvailable(choice, quests, inventory, reputation))
                _availableChoices.Add(choice);
        }
    }

    private static bool IsChoiceAvailable(DialogueChoiceDef choice, QuestService quests, InventoryService inventory, ReputationService reputation)
    {
        foreach (var condition in choice.Conditions)
        {
            switch (condition.Type)
            {
                case "HasFlag":
                    if (condition.Flag == null || !quests.HasFlag(condition.Flag)) return false;
                    break;
                case "MissingFlag":
                    if (condition.Flag != null && quests.HasFlag(condition.Flag)) return false;
                    break;
                case "QuestCompleted":
                    if (condition.QuestId == null || !quests.IsQuestCompleted(condition.QuestId)) return false;
                    break;
                case "HasItem":
                    if (condition.ItemId == null || !inventory.HasItem(condition.ItemId, condition.Quantity)) return false;
                    break;
                case "HasMoney":
                    if (inventory.Money < condition.Money) return false;
                    break;
                case "ReputationAtLeast":
                    if (condition.NpcId == null || reputation.Get(condition.NpcId) < condition.Reputation) return false;
                    break;
                case "ReputationBelow":
                    if (condition.NpcId != null && reputation.Get(condition.NpcId) >= condition.Reputation) return false;
                    break;
            }
        }
        return true;
    }
}

public sealed record DialogueLine(string Speaker, string Text, bool IsPlayer);
