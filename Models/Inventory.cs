using System.Collections.Generic;
using System.Linq;

namespace CastleBuilder.Models;

public class Inventory
{
    private readonly Dictionary<string, int> _items = new();

    public IReadOnlyDictionary<string, int> Items => _items;

    public int GetCount(string itemId) => _items.TryGetValue(itemId, out var count) ? count : 0;

    public void SetCount(string itemId, int count)
    {
        if (count <= 0)
            _items.Remove(itemId);
        else
            _items[itemId] = count;
    }

    public void Add(string itemId, int amount)
    {
        if (amount <= 0) return;
        SetCount(itemId, GetCount(itemId) + amount);
    }

    public bool Remove(string itemId, int amount)
    {
        if (amount <= 0) return true;
        int have = GetCount(itemId);
        if (have < amount) return false;
        SetCount(itemId, have - amount);
        return true;
    }

    public List<InventoryStackSave> ToSave() =>
        _items.Select(kvp => new InventoryStackSave { ItemId = kvp.Key, Quantity = kvp.Value }).ToList();

    public void Load(List<InventoryStackSave> stacks)
    {
        _items.Clear();
        foreach (var stack in stacks)
            SetCount(stack.ItemId, stack.Quantity);
    }
}
