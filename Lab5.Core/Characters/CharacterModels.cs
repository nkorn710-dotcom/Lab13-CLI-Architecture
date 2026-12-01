namespace Lab5.Core.Characters;

public class ItemModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int HpBoost { get; set; }
    public int PowerBoost { get; set; }
    public double ResBoost { get; set; }
}

public class AbilityModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int DamageMultiplier { get; set; }
}

public class CharacterModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Health { get; set; }
    public int Power { get; set; }
    public double Resistance { get; set; }
    public List<int> ItemIds { get; set; } = [];
    public List<int> AbilityIds { get; set; } = [];
}

public class GameSnapshot
{
    public List<CharacterModel> Characters { get; set; } = [];
    public List<ItemModel> Items { get; set; } = [];
    public List<AbilityModel> Abilities { get; set; } = [];
}
