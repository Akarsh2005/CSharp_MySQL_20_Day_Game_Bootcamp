// Week 1 Day 5: Dictionary, HashSet and test scenarios
var shop = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
{
    ["Food"] = 2.00m,
    ["Healing Potion"] = 5.00m
};
var visited = new HashSet<string>();

Console.WriteLine("Shop catalogue:");
foreach (var entry in shop)
    Console.WriteLine($"  {entry.Key}: {entry.Value:0.00}");

Console.Write("Item to price: ");
string wanted = (Console.ReadLine() ?? "").Trim();
if (shop.TryGetValue(wanted, out decimal price))
    Console.WriteLine($"{wanted} costs {price:0.00}");
else
    Console.WriteLine("The shop does not sell that.");

Visit("Forest");
Visit("Cave");
Visit("Forest");
Console.WriteLine($"Unique locations visited: {visited.Count}");

Console.WriteLine("\nTest scenarios:");
Check("Healing stops at 100", Heal(95, 10), 100);
Check("Damage stops at 0", Damage(5, 10), 0);
Check("Victory at 50 coins", IsVictory(50m) ? 1 : 0, 1);
Check("No victory at 49.99", IsVictory(49.99m) ? 1 : 0, 0);

void Visit(string place)
{
    bool isNew = visited.Add(place);
    Console.WriteLine($"Visited {place} ({(isNew ? "new" : "already seen")})");
}

int Heal(int health, int amount) => Math.Min(100, health + amount);
int Damage(int health, int amount) => Math.Max(0, health - amount);
bool IsVictory(decimal coins) => coins >= 50m;

void Check(string title, int actual, int expected) =>
    Console.WriteLine($"{(actual == expected ? "PASS" : "FAIL")} - {title}");
