using Microsoft.Xna.Framework;

namespace CastleBuilder.Entities;

public class Player
{
    public Vector2 TilePosition { get; set; }
    public Vector2 Velocity { get; set; }
    public float InteractionRadius { get; set; } = 1.35f;
    public Vector2 OverworldPosition { get; set; }
}
