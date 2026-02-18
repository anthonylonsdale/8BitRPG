using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class WorldMapService
{
    private readonly Dictionary<string, CityDef> _cities = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, CityDef> Cities => _cities;
    public string CurrentCityId { get; private set; } = "";
    public CityDef? CurrentCity => GetCity(CurrentCityId);

    public void Load(string jsonPath)
    {
        string json = File.ReadAllText(jsonPath);
        var defs = JsonSerializer.Deserialize<List<CityDef>>(json) ?? new List<CityDef>();
        _cities.Clear();
        foreach (var def in defs)
        {
            if (string.IsNullOrWhiteSpace(def.Id)) continue;
            def.Id = def.Id.Trim();
            def.Name = string.IsNullOrWhiteSpace(def.Name) ? def.Id : def.Name.Trim();
            def.TravelCost = Math.Max(0, def.TravelCost);
            def.BuyMultiplier = Math.Clamp(def.BuyMultiplier, 0.7f, 2.4f);
            def.SellMultiplier = Math.Clamp(def.SellMultiplier, 0.4f, 1.6f);
            _cities[def.Id] = def;
        }

        if (_cities.Count > 0 && string.IsNullOrWhiteSpace(CurrentCityId))
            CurrentCityId = _cities.Values.First().Id;
    }

    public void StartNewGame()
    {
        if (_cities.Count > 0)
            CurrentCityId = _cities.Values.First().Id;
    }

    public void LoadState(string? cityId)
    {
        if (!string.IsNullOrWhiteSpace(cityId) && _cities.ContainsKey(cityId))
            CurrentCityId = cityId;
        else
            StartNewGame();
    }

    public CityDef? GetCity(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        _cities.TryGetValue(id, out var city);
        return city;
    }

    public IEnumerable<CityDef> GetCitiesOrdered() => _cities.Values.OrderBy(c => c.Name);

    public bool CanTravelTo(string cityId, InventoryService inventory)
    {
        if (inventory == null) return false;
        var city = GetCity(cityId);
        if (city == null) return false;
        if (string.Equals(city.Id, CurrentCityId, StringComparison.OrdinalIgnoreCase)) return false;
        return inventory.Money >= city.TravelCost;
    }

    public bool TryTravel(string cityId, InventoryService inventory, PlayerService player)
    {
        var city = GetCity(cityId);
        if (city == null) return false;
        if (string.Equals(city.Id, CurrentCityId, StringComparison.OrdinalIgnoreCase)) return false;
        if (!inventory.SpendMoney(city.TravelCost)) return false;

        CurrentCityId = city.Id;
        player.SpawnAt(city.SpawnTileX + 0.5f, city.SpawnTileY + 0.5f);
        return true;
    }

    public void ApplyCityPriceModifiers(InventoryService inventory, float baseBuy, float baseSell)
    {
        var city = CurrentCity;
        inventory.ItemPriceOverrides.Clear();
        if (city == null)
        {
            inventory.BuyMultiplier = baseBuy;
            inventory.SellMultiplier = baseSell;
            return;
        }

        inventory.BuyMultiplier = Math.Clamp(baseBuy * city.BuyMultiplier, 0.5f, 3f);
        inventory.SellMultiplier = Math.Clamp(baseSell * city.SellMultiplier, 0.2f, 2f);
        foreach (var kvp in city.ItemPriceModifiers)
            inventory.ItemPriceOverrides[kvp.Key] = Math.Clamp(kvp.Value, 0.35f, 2.5f);
    }

    public List<BarterOfferDef> GetCurrentBarterOffers()
    {
        var city = CurrentCity;
        if (city == null) return new List<BarterOfferDef>();
        return city.BarterOffers;
    }

    public BarterResult TryExecuteBarter(int offerIndex, InventoryService inventory)
    {
        var offers = GetCurrentBarterOffers();
        if (offerIndex < 0 || offerIndex >= offers.Count) return BarterResult.InvalidOffer;
        var offer = offers[offerIndex];

        if (string.IsNullOrWhiteSpace(offer.GiveItemId) || string.IsNullOrWhiteSpace(offer.ReceiveItemId))
            return BarterResult.InvalidOffer;

        if (!inventory.HasItem(offer.GiveItemId, Math.Max(1, offer.GiveQuantity)))
            return BarterResult.NotEnoughItems;

        if (!inventory.RemoveItem(offer.GiveItemId, Math.Max(1, offer.GiveQuantity)))
            return BarterResult.NotEnoughItems;

        if (!inventory.AddItem(offer.ReceiveItemId, Math.Max(1, offer.ReceiveQuantity)))
        {
            // rollback
            inventory.AddItem(offer.GiveItemId, Math.Max(1, offer.GiveQuantity));
            return BarterResult.InventoryFull;
        }

        return BarterResult.Success;
    }
}

public enum BarterResult
{
    Success,
    InvalidOffer,
    NotEnoughItems,
    InventoryFull
}
