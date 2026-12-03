// Week 2 Day 1: classes, objects, constructors, properties, encapsulation
var player = new Player("Arya", maxHealth: 100, coins: 10);

player.TakeDamage(30);
player.Heal(50);
player.EarnCoins(5);
Console.WriteLine($"{player.Name}: health {player.Health}/{player.MaxHealth}, coins {player.Coins}");
Console.WriteLine($"Spend 100 coins? {player.SpendCoins(100)}");
Console.WriteLine($"Spend 5 coins?   {player.SpendCoins(5)}");

try
{
    var bad = new Player("   ", 100, 10);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Rejected: {ex.Message}");
}

class Player
{
    public string Name { get; }
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public decimal Coins { get; private set; }

    public Player(string name, int maxHealth, decimal coins)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be blank.");
        if (maxHealth <= 0) throw new ArgumentException("Health must be positive.");
        if (coins < 0) throw new ArgumentException("Coins cannot be negative.");
        Name = name.Trim();
        MaxHealth = maxHealth;
        Health = maxHealth;
        Coins = coins;
    }

    public void TakeDamage(int amount) => Health = Math.Max(0, Health - Math.Max(0, amount));
    public void Heal(int amount) => Health = Math.Min(MaxHealth, Health + Math.Max(0, amount));
    public void EarnCoins(decimal amount) => Coins += Math.Max(0, amount);

    public bool SpendCoins(decimal amount)
    {
        if (amount < 0 || amount > Coins) return false;
        Coins -= amount;
        return true;
    }
}
