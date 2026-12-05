namespace QuestHub.Models;

public class Player : IAttackable
{
    public const int BaseAttack = 10;

    public string Name { get; }
    public CharacterType Type { get; }
    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public decimal Coins { get; private set; }
    public int Xp { get; private set; }
    public int Level => 1 + Xp / 100;

    // Composition: the player HAS these objects
    public Inventory Inventory { get; }
    public Equipment Equipment { get; }
    public QuestJournal Journal { get; }

    public int AttackPower => BaseAttack + (Equipment.Weapon?.AttackBonus ?? 0);

    public Player(string name, CharacterType type, int maxHealth = 100, decimal coins = 10m)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be blank.");
        if (!Enum.IsDefined(type)) throw new ArgumentException("Unknown character type.");
        if (maxHealth <= 0) throw new ArgumentException("Health must be positive.");
        if (coins < 0) throw new ArgumentException("Coins cannot be negative.");

        Name = name.Trim();
        Type = type;
        MaxHealth = maxHealth;
        Health = maxHealth;
        Coins = coins;
        Inventory = new Inventory();
        Equipment = new Equipment(Inventory);
        Journal = new QuestJournal();
    }

    // Used only when a saved player is loaded
    public void Restore(int health, int maxHealth, decimal coins, int xp)
    {
        if (maxHealth <= 0 || health < 0 || health > maxHealth || coins < 0 || xp < 0)
            throw new InvalidDataException("The saved player values are not valid.");
        MaxHealth = maxHealth;
        Health = health;
        Coins = coins;
        Xp = xp;
    }

    public void TakeDamage(int amount) => Health = Math.Max(0, Health - Math.Max(0, amount));

    public void Heal(int amount) => Health = Math.Min(MaxHealth, Health + Math.Max(0, amount));

    // Armor reduces physical hits; so does the Warrior ability. Poison ignores both.
    public int ReceiveAttack(int physical, int poison)
    {
        int reduction = (Equipment.Armor?.Defence ?? 0) + (Type == CharacterType.Warrior ? 5 : 0);
        int total = Math.Max(0, physical - reduction) + Math.Max(0, poison);
        // A Treasure Shield absorbs one whole attack, poison included, and is then gone
        if (total > 0 && Inventory.Remove(ItemCatalogue.TreasureShield)) return 0;
        int before = Health;
        TakeDamage(total);
        return before - Health;
    }

    public void EarnCoins(decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Coins += amount;
    }

    // Used for rewards found while exploring (Ranger gets 10% more)
    public decimal EarnExplorationCoins(decimal amount)
    {
        if (Type == CharacterType.Ranger) amount = Math.Round(amount * 1.10m, 2);
        EarnCoins(amount);
        return amount;
    }

    public bool SpendCoins(decimal amount)
    {
        if (amount < 0 || amount > Coins) return false;
        Coins -= amount;
        return true;
    }

    // Returns how many levels were gained
    public int GainXp(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        int before = Level;
        Xp += amount;
        int gained = Level - before;
        for (int i = 0; i < gained; i++)
        {
            MaxHealth += 10;
            Heal(10);
        }
        return gained;
    }

    public bool UseItem(Item item, out string message)
    {
        if (!Inventory.Owns(item)) { message = "You do not own that item."; return false; }
        if (item is not IUsable usable) { message = $"{item.Name} cannot be consumed."; return false; }
        if (!usable.TryUse(this, out message)) return false;   // called through the interface
        Inventory.Remove(item);
        return true;
    }
}
