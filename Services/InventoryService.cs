using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class InventoryService
{
    public const int MaxMoney = 9_999_999;
    public const int MaxItemQuantity = 999_999;

    private readonly Dictionary<string, ItemDef> _itemDefs = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, ItemDef> ItemDefs => _itemDefs;
    public Inventory Inventory { get; } = new();
    public int Money { get; private set; }
    public float BuyMultiplier { get; set; } = 1.35f;
    public float SellMultiplier { get; set; } = 0.75f;
    public Dictionary<string, float> ItemPriceOverrides { get; } = new(StringComparer.OrdinalIgnoreCase);
    public event Action? Changed;

    public void LoadDefinitions(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var defs = JsonSerializer.Deserialize<List<ItemDef>>(json) ?? new List<ItemDef>();
        _itemDefs.Clear();
        foreach (var def in defs)
        {
            if (string.IsNullOrWhiteSpace(def.Id)) continue;
            string id = def.Id.Trim();
            def.Id = id;
            def.Name = string.IsNullOrWhiteSpace(def.Name) ? id : def.Name.Trim();
            def.BaseValue = Math.Clamp(def.BaseValue, 1, MaxMoney);
            def.StackSize = Math.Clamp(def.StackSize, 1, MaxItemQuantity);
            _itemDefs[id] = def;
        }
    }

    public void SetStartingState(int money)
    {
        Money = Math.Clamp(money, 0, MaxMoney);
        Inventory.Load(new List<InventoryStackSave>());
        Changed?.Invoke();
    }

    public void LoadState(PlayerSave? save)
    {
        if (save == null)
        {
            SetStartingState(120);
            return;
        }
        Money = Math.Clamp(save.Money, 0, MaxMoney);
        Inventory.Load(new List<InventoryStackSave>());
        if (save.Inventory != null)
        {
            foreach (var stack in save.Inventory)
            {
                if (stack == null || string.IsNullOrWhiteSpace(stack.ItemId)) continue;
                string id = stack.ItemId.Trim();
                if (!_itemDefs.ContainsKey(id)) continue;
                int clamped = Math.Clamp(stack.Quantity, 0, MaxItemQuantity);
                if (clamped > 0)
                    Inventory.SetCount(id, clamped);
            }
        }
        Changed?.Invoke();
    }

    public bool HasItem(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
        return Inventory.GetCount(itemId.Trim()) >= quantity;
    }

    public bool AddItem(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
        if (!_itemDefs.TryGetValue(itemId.Trim(), out var def)) return false;

        int current = Inventory.GetCount(def.Id);
        if (current >= MaxItemQuantity) return false;
        int add = Math.Min(quantity, MaxItemQuantity - current);
        if (add <= 0) return false;

        Inventory.Add(def.Id, add);
        Changed?.Invoke();
        return true;
    }

    public bool RemoveItem(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
        bool ok = Inventory.Remove(itemId.Trim(), quantity);
        if (ok) Changed?.Invoke();
        return ok;
    }

    public bool SpendMoney(int amount)
    {
        if (amount < 0) return false;
        if (Money < amount) return false;
        Money -= amount;
        Changed?.Invoke();
        return true;
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0) return;
        Money = Math.Min(MaxMoney, Money + amount);
        Changed?.Invoke();
    }

    public int GetBuyPrice(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return int.MaxValue;
        if (!_itemDefs.TryGetValue(itemId, out var def)) return int.MaxValue;
        float itemMul = ItemPriceOverrides.TryGetValue(itemId, out var mul) ? mul : 1f;
        return (int)Math.Clamp(Math.Ceiling(def.BaseValue * BuyMultiplier * itemMul), 1d, MaxMoney);
    }

    public int GetSellPrice(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return 0;
        if (!_itemDefs.TryGetValue(itemId, out var def)) return 0;
        float itemMul = ItemPriceOverrides.TryGetValue(itemId, out var mul) ? mul : 1f;
        return (int)Math.Clamp(Math.Ceiling(def.BaseValue * SellMultiplier * itemMul), 0d, MaxMoney);
    }

    public bool Buy(string itemId, int quantity)
    {
        return TryBuy(itemId, quantity) == ShopTransactionResult.Success;
    }

    public bool Sell(string itemId, int quantity)
    {
        return TrySell(itemId, quantity) == ShopTransactionResult.Success;
    }

    public bool CanBuy(string itemId, int quantity = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return false;
        itemId = itemId.Trim();
        if (quantity <= 0) return false;
        int buyPrice = GetBuyPrice(itemId);
        if (buyPrice == int.MaxValue) return false;
        long total = (long)buyPrice * quantity;
        if (total > int.MaxValue) return false;
        if (Money < (int)total) return false;
        return Inventory.GetCount(itemId) < MaxItemQuantity;
    }

    public bool CanSell(string itemId, int quantity = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return false;
        itemId = itemId.Trim();
        if (quantity <= 0) return false;
        if (GetSellPrice(itemId) <= 0) return false;
        return HasItem(itemId, quantity);
    }

    public ShopTransactionResult TryBuy(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            return ShopTransactionResult.InvalidRequest;
        itemId = itemId.Trim();
        if (!_itemDefs.ContainsKey(itemId))
            return ShopTransactionResult.UnknownItem;

        int unitPrice = GetBuyPrice(itemId);
        if (unitPrice == int.MaxValue)
            return ShopTransactionResult.UnknownItem;

        long totalLong = (long)unitPrice * quantity;
        if (totalLong > int.MaxValue)
            return ShopTransactionResult.InvalidRequest;

        int total = (int)totalLong;
        if (Money < total)
            return ShopTransactionResult.NotEnoughMoney;

        int current = Inventory.GetCount(itemId);
        if (current >= MaxItemQuantity)
            return ShopTransactionResult.InventoryFull;
        if (current + quantity > MaxItemQuantity)
            return ShopTransactionResult.InventoryFull;

        if (!SpendMoney(total))
            return ShopTransactionResult.NotEnoughMoney;

        if (!AddItem(itemId, quantity))
        {
            AddMoney(total);
            return ShopTransactionResult.InventoryFull;
        }

        return ShopTransactionResult.Success;
    }

    public ShopTransactionResult TrySell(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            return ShopTransactionResult.InvalidRequest;
        itemId = itemId.Trim();
        if (!_itemDefs.ContainsKey(itemId))
            return ShopTransactionResult.UnknownItem;
        if (!HasItem(itemId, quantity))
            return ShopTransactionResult.NotEnoughItems;

        int unitPrice = GetSellPrice(itemId);
        if (unitPrice <= 0)
            return ShopTransactionResult.InvalidRequest;

        if (!RemoveItem(itemId, quantity))
            return ShopTransactionResult.NotEnoughItems;

        long totalLong = (long)unitPrice * quantity;
        AddMoney((int)Math.Clamp(totalLong, 0, MaxMoney));
        return ShopTransactionResult.Success;
    }

    public IEnumerable<(ItemDef Def, int Quantity)> EnumerateStacks()
    {
        foreach (var kvp in Inventory.Items.OrderBy(k => k.Key))
        {
            if (_itemDefs.TryGetValue(kvp.Key, out var def))
                yield return (def, kvp.Value);
        }
    }
}

public enum ShopTransactionResult
{
    Success,
    InvalidRequest,
    UnknownItem,
    NotEnoughMoney,
    NotEnoughItems,
    InventoryFull
}
