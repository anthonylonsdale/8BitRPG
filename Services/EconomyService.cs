using CastleBuilder.Models;

namespace CastleBuilder.Services;

public class EconomyService
{
    public Resources Resources { get; set; } = new(200, 150, 100, 500);

    public int PopulationCapacity { get; private set; }
    public int WorkersAssigned { get; private set; }
    public int WorkersFree => PopulationCapacity - WorkersAssigned;

    // Production per tick
    public int FoodPerTick { get; private set; }
    public int WoodPerTick { get; private set; }
    public int StonePerTick { get; private set; }
    public int GoldPerTick { get; private set; }

    public void Tick()
    {
        Resources.Food += FoodPerTick;
        Resources.Wood += WoodPerTick;
        Resources.Stone += StonePerTick;
        Resources.Gold += GoldPerTick;

        // Population consumes food
        int foodConsumed = PopulationCapacity / 10; // 1 food per 10 pop per tick
        Resources.Food -= foodConsumed;
        if (Resources.Food < 0) Resources.Food = 0;
    }

    public void RecalculateFromBuildings(BuildingManager manager)
    {
        PopulationCapacity = 0;
        WorkersAssigned = 0;
        FoodPerTick = 0;
        WoodPerTick = 0;
        StonePerTick = 0;
        GoldPerTick = 0;

        foreach (var building in manager.Buildings)
        {
            if (building.Definition == null) continue;
            var effects = building.Definition.Effects;

            PopulationCapacity += effects.PopulationCapacity;
            WorkersAssigned += building.Definition.WorkersRequired;
            FoodPerTick += effects.FoodProduction;
            WoodPerTick += effects.WoodProduction;
            StonePerTick += effects.StoneProduction;
            GoldPerTick += effects.GoldProduction;
        }
    }
}
