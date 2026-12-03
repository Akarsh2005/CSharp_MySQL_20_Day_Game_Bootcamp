// Week 2 Day 2: inheritance and polymorphism
var enemies = new List<Enemy> { new Frog(), new Snake(), new Tiger(), new TempleGuardian() };

foreach (Enemy enemy in enemies)
{
    Console.WriteLine($"{enemy.Name} (health {enemy.Health})");
    Console.WriteLine($"  {enemy.Describe()}");
    Console.WriteLine($"  attacks for {enemy.Attack()} damage");
}

abstract class Enemy
{
    public string Name { get; }
    public int Health { get; }
    protected int Damage { get; }

    protected Enemy(string name, int health, int damage)
    {
        Name = name;
        Health = health;
        Damage = damage;
    }

    public virtual int Attack() => Damage;          // may be overridden
    public abstract string Describe();              // must be overridden
}

class Frog : Enemy
{
    public Frog() : base("Frog", 20, 5) { }
    public override string Describe() => "A basic enemy.";
}

class Snake : Enemy
{
    public Snake() : base("Snake", 40, 10) { }
    public override int Attack() => Damage + 5;     // poison (always, to keep output predictable)
    public override string Describe() => "Its poison adds damage.";
}

class Tiger : Enemy
{
    public Tiger() : base("Tiger", 70, 20) { }
    public override string Describe() => "A strong physical attacker.";
}

class TempleGuardian : Enemy
{
    public TempleGuardian() : base("Temple Guardian", 100, 15) { }
    public override string Describe() => "The final boss guarding the treasure.";
}
