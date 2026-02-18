using CastleBuilder.Models;
using Microsoft.Xna.Framework;

namespace CastleBuilder.World;

public class CastlePlotRegion
{
    public Rectangle PlotBounds { get; private set; }
    public Rectangle TownBounds { get; private set; }
    public Point ExcavationMarker { get; private set; }
    public bool IsGranted { get; private set; }
    public bool IsExcavated { get; private set; }
    public bool BuildModeUnlocked { get; private set; }

    public void Configure(LocationDef plot, LocationDef town, LocationDef excavationMarker)
    {
        PlotBounds = new Rectangle(plot.X, plot.Y, plot.Width, plot.Height);
        TownBounds = new Rectangle(town.X, town.Y, town.Width, town.Height);
        ExcavationMarker = new Point(excavationMarker.X, excavationMarker.Y);
    }

    public void Load(WorldSave? save)
    {
        if (save == null) return;
        IsGranted = save.PlotGranted;
        IsExcavated = save.PlotExcavated;
        BuildModeUnlocked = save.BuildModeUnlocked;
    }

    public void GrantPlot() => IsGranted = true;
    public void MarkExcavated() => IsExcavated = true;
    public void UnlockBuildMode() => BuildModeUnlocked = true;

    public bool Contains(Vector2 tilePos) => PlotBounds.Contains((int)tilePos.X, (int)tilePos.Y);
    public bool ContainsTile(int tileX, int tileY) => PlotBounds.Contains(tileX, tileY);
    public bool IsInTown(Vector2 tilePos) => TownBounds.Contains((int)tilePos.X, (int)tilePos.Y);
}
