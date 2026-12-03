// Week 1 Day 4: arrays, List<T>, strings
string[] penalties = { "You lost a coin pouch.", "You paid a security guard.", "You repaired damaged tools." };
var random = new Random();
Console.WriteLine($"Random penalty: {penalties[random.Next(penalties.Length)]}");

var inventory = new List<string> { "Food", "Healing Potion" };
inventory.Add("Food");
Print("Start");

inventory.Remove("Food");              // removes only the first match
Print("After using one Food");

Console.Write("Search for an item: ");
string search = (Console.ReadLine() ?? "").Trim();

List<string> matches = new();
foreach (string item in inventory)
{
    if (search.Length > 0 && item.Contains(search, StringComparison.OrdinalIgnoreCase))
        matches.Add(item);
}

Console.WriteLine(matches.Count > 0 ? $"Found: {string.Join(", ", matches)}" : "Item not found.");
Console.WriteLine($"Upper case: {search.ToUpper()}, length: {search.Length}");

void Print(string heading)
{
    Console.WriteLine($"\n{heading} ({inventory.Count} items)");
    for (int i = 0; i < inventory.Count; i++)
        Console.WriteLine($"{i + 1}. {inventory[i]}");
}
