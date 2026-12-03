using QuestHub.Services;

namespace QuestHub.Models;

public abstract class Enemy : IAttackable
{
    public string Name { get; }
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public int AttackDamage { get; }
    public int CoinReward { get; }
    public int XpReward { get; }
    public bool IsDefeated => Health == 0;

    protected Enemy(string name, int health, int attackDamage, int coinReward, int xpReward)
    {
        Name = name;
        MaxHealth = health;
        Health = health;
        AttackDamage = attackDamage;
        CoinReward = coinReward;
        XpReward = xpReward;
    }

    public void TakeDamage(int amount) => Health = Math.Max(0, Health - Math.Max(0, amount));

    // Each enemy type may override this
    public virtual (int Physical, int Poison, string Text) Attack(IRandomSource random) =>
        (AttackDamage, 0, $"The {Name} attacks!");
}

public class Frog : Enemy
{
    public Frog() : base("Frog", 20, 5, 3, 10) { }
}

public class Snake : Enemy
{
    public Snake() : base("Snake", 40, 10, 6, 20) { }

    public override (int Physical, int Poison, string Text) Attack(IRandomSource random) =>
        random.Next(1, 101) <= 30
            ? (AttackDamage, 5, "The Snake bites and poisons you!")
            : (AttackDamage, 0, "The Snake bites!");
}

public class Tiger : Enemy
{
    public Tiger() : base("Tiger", 70, 20, 12, 35) { }

    public override (int Physical, int Poison, string Text) Attack(IRandomSource random) =>
        (AttackDamage, 0, "The Tiger pounces with a powerful strike!");
}

public class TempleGuardian : Enemy
{
    public TempleGuardian() : base("Temple Guardian", 100, 15, 30, 60) { }

    public override (int Physical, int Poison, string Text) Attack(IRandomSource random) =>
        (AttackDamage, 0, "The Temple Guardian swings its stone fist!");
}
