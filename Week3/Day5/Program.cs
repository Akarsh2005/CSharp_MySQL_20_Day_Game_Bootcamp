// Week 3 Day 5: testable design and Arrange-Act-Assert
// (The real xUnit tests are in QuestHub/Stage3.Tests)
Test("Heal does not exceed maximum health", () =>
{
    // Arrange
    var player = new Player(100);
    player.TakeDamage(10);
    // Act
    player.Heal(50);
    // Assert
    return player.Health == 100;
});

Test("Damage stops at zero", () =>
{
    var player = new Player(100);
    player.TakeDamage(500);
    return player.Health == 0;
});

Test("A fixed dice makes loot predictable", () =>
{
    var loot = new Loot(new FixedDice(6));
    return loot.Coins() == 60;
});

void Test(string name, Func<bool> body) => Console.WriteLine($"{(body() ? "PASS" : "FAIL")} - {name}");

class Player
{
    private readonly int max;
    public int Health { get; private set; }
    public Player(int max) { this.max = max; Health = max; }
    public void TakeDamage(int amount) => Health = Math.Max(0, Health - amount);
    public void Heal(int amount) => Health = Math.Min(max, Health + amount);
}

interface IDice { int Roll(); }

class FixedDice : IDice
{
    private readonly int value;
    public FixedDice(int value) => this.value = value;
    public int Roll() => value;
}

class Loot
{
    private readonly IDice dice;
    public Loot(IDice dice) => this.dice = dice;
    public int Coins() => dice.Roll() * 10;
}
