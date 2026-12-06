namespace QuestHub.Models;

public abstract class Item
{
    public int Id { get; }                 // fixed number for this kind of item
    public string Name { get; }
    public ItemCategory Category { get; }
    public decimal BasePrice { get; }

    protected Item(int id, string name, ItemCategory category, decimal basePrice)
    {
        Id = id;
        Name = name;
        Category = category;
        BasePrice = basePrice;
    }
}

public class Consumable : Item, IUsable
{
    public int Healing { get; }
    public bool IsPotion { get; }

    public Consumable(int id, string name, decimal price, int healing, bool isPotion)
        : base(id, name, ItemCategory.Consumable, price)
    {
        Healing = healing;
        IsPotion = isPotion;
    }

    public bool TryUse(Player player, out string message)
    {
        if (player.Health >= player.MaxHealth)
        {
            message = "Your health is already full.";
            return false;
        }
        int bonus = IsPotion && player.Type == CharacterType.Healer ? 5 : 0;
        player.Heal(Healing + bonus);
        message = $"You used {Name}. Health: {player.Health} / {player.MaxHealth}";
        return true;
    }
}

public class KeyItem : Item
{
    public KeyItem(int id, string name) : base(id, name, ItemCategory.Key, 0m) { }
}

public abstract class EquipmentItem : Item
{
    protected EquipmentItem(int id, string name, ItemCategory category, decimal price)
        : base(id, name, category, price) { }
}

public class Weapon : EquipmentItem
{
    public int AttackBonus { get; }
    public Weapon(int id, string name, decimal price, int attackBonus) : base(id, name, ItemCategory.Weapon, price)
        => AttackBonus = attackBonus;
}

public class Armor : EquipmentItem
{
    public int Defence { get; }
    public Armor(int id, string name, decimal price, int defence) : base(id, name, ItemCategory.Armor, price)
        => Defence = defence;
}

// Change request: stops one enemy attack and is then used up
public class Shield : Item
{
    public Shield(int id, string name, decimal price) : base(id, name, ItemCategory.Shield, price) { }
}

public static class ItemCatalogue
{
    public static readonly Consumable Food = new(1, "Food", 2m, 3, isPotion: false);
    public static readonly Consumable HealingPotion = new(2, "Healing Potion", 5m, 10, isPotion: true);
    public static readonly KeyItem TempleKey = new(3, "Temple Key");
    public static readonly Armor BasicArmor = new(4, "Basic Armor", 12m, 3);
    public static readonly Armor AdvancedArmor = new(5, "Advanced Armor", 25m, 6);
    public static readonly Weapon WarriorSword = new(6, "Warrior Sword", 18m, 15);
    public static readonly Weapon RangerBow = new(7, "Ranger Bow", 16m, 10);
    public static readonly Shield TreasureShield = new(8, "Treasure Shield", 12m);

    // Every item in the game, including those that are not sold
    public static IReadOnlyList<Item> All =>
        [Food, HealingPotion, TempleKey, BasicArmor, AdvancedArmor, WarriorSword, RangerBow, TreasureShield];

    public static Item? Find(string name) =>
        All.FirstOrDefault(i => i.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    public static Item Get(string name) => Find(name) ?? throw new InvalidDataException($"Unknown item '{name}'.");

    // Dictionary: the shop catalogue, looked up by menu number
    public static IReadOnlyDictionary<int, Item> ForSale { get; } = new Dictionary<int, Item>
    {
        [1] = Food,
        [2] = HealingPotion,
        [3] = BasicArmor,
        [4] = AdvancedArmor,
        [5] = WarriorSword,
        [6] = RangerBow,
        [7] = TreasureShield
    };
}
