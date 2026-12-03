// Week 2 Day 3: interfaces and composition
var player = new Player("Arya");
player.Inventory.Add(new Potion());
player.Inventory.Add(new Food());

player.TakeDamage(40);
Console.WriteLine($"Health after damage: {player.Health}");

Console.WriteLine(player.Use("Healing Potion"));
Console.WriteLine(player.Use("Food"));
Console.WriteLine(player.Use("Food"));
Console.WriteLine($"Items left: {player.Inventory.Count}");

interface IUsable
{
    string Name { get; }
    void Use(Player player);
}

class Potion : IUsable
{
    public string Name => "Healing Potion";
    public void Use(Player player) => player.Heal(10);
}

class Food : IUsable
{
    public string Name => "Food";
    public void Use(Player player) => player.Heal(3);
}

class Inventory
{
    private readonly List<IUsable> items = new();
    public int Count => items.Count;
    public void Add(IUsable item) => items.Add(item);
    public IUsable? Find(string name) => items.Find(i => i.Name == name);
    public void Remove(IUsable item) => items.Remove(item);
}

class Player
{
    public string Name { get; }
    public int Health { get; private set; } = 100;
    public Inventory Inventory { get; } = new();    // composition: Player HAS an Inventory

    public Player(string name) => Name = name;

    public void TakeDamage(int amount) => Health = Math.Max(0, Health - amount);
    public void Heal(int amount) => Health = Math.Min(100, Health + amount);

    public string Use(string itemName)
    {
        IUsable? item = Inventory.Find(itemName);
        if (item == null) return $"You do not own {itemName}.";
        item.Use(this);                             // called through the interface
        Inventory.Remove(item);
        return $"Used {itemName}. Health: {Health}";
    }
}
