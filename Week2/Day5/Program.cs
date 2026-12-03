// Week 2 Day 5: responsibility separation and basic SOLID
IDice dice = new FixedDice(4);
var combat = new CombatService(dice);
var quests = new QuestService();

var enemy = new Enemy("Frog", 20);
while (!enemy.IsDefeated)
{
    var result = combat.Attack(enemy, power: 10);
    Console.WriteLine($"Hit {enemy.Name} for {result.Damage}. Health left: {enemy.Health}");
}

Console.WriteLine($"First claim:  {quests.ClaimReward("Q1")} coins");
Console.WriteLine($"Second claim: {quests.ClaimReward("Q1")} coins");

// An interface lets us swap the real dice for a predictable one
interface IDice { int Roll(); }

class FixedDice : IDice
{
    private readonly int value;
    public FixedDice(int value) => this.value = value;
    public int Roll() => value;
}

class Enemy
{
    public string Name { get; }
    public int Health { get; private set; }
    public bool IsDefeated => Health == 0;
    public Enemy(string name, int health) { Name = name; Health = health; }
    public void TakeDamage(int amount) => Health = Math.Max(0, Health - amount);
}

class CombatService            // only combat rules
{
    private readonly IDice dice;
    public CombatService(IDice dice) => this.dice = dice;

    public (int Damage, bool Defeated) Attack(Enemy enemy, int power)
    {
        int damage = power + dice.Roll();
        enemy.TakeDamage(damage);
        return (damage, enemy.IsDefeated);
    }
}

class QuestService             // only quest rules
{
    private readonly HashSet<string> claimed = new();
    public int ClaimReward(string questId) => claimed.Add(questId) ? 10 : 0;
}
