namespace CastleBuilder.Models;

public class Resources
{
    public int Wood { get; set; }
    public int Stone { get; set; }
    public int Food { get; set; }
    public int Gold { get; set; }

    public Resources() { }

    public Resources(int wood, int stone, int food, int gold)
    {
        Wood = wood;
        Stone = stone;
        Food = food;
        Gold = gold;
    }

    public bool CanAfford(Resources cost)
    {
        return Wood >= cost.Wood
            && Stone >= cost.Stone
            && Food >= cost.Food
            && Gold >= cost.Gold;
    }

    public void Subtract(Resources cost)
    {
        Wood -= cost.Wood;
        Stone -= cost.Stone;
        Food -= cost.Food;
        Gold -= cost.Gold;
    }

    public void Add(Resources other)
    {
        Wood += other.Wood;
        Stone += other.Stone;
        Food += other.Food;
        Gold += other.Gold;
    }

    public Resources Clone() => new(Wood, Stone, Food, Gold);
}
