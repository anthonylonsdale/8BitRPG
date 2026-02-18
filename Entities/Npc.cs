using Microsoft.Xna.Framework;

namespace CastleBuilder.Entities;

public class Npc
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DialogueId { get; set; } = "";
    public string Role { get; set; } = "";
    public string CityId { get; set; } = "";
    public Vector2 TilePosition { get; set; }
    public bool CanShop { get; set; }
    public bool IsWanderer { get; set; }
    public Vector2 WanderTarget { get; set; }
    public float WanderIdleTimer { get; set; }
    public float WanderSpeed { get; set; } = 0.85f;
    public Vector2 HomePosition { get; set; }
    public bool IsMoving { get; set; }
}
