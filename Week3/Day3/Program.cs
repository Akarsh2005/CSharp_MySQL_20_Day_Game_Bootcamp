// Week 3 Day 3: exceptions, finally, logging, stack traces and debugging
var shop = new Dictionary<string, int> { ["Food"] = 2 };

// 1. A deliberate bug: reading a key that does not exist
try
{
    Console.WriteLine(PriceBroken("Map"));
}
catch (KeyNotFoundException ex)
{
    Console.WriteLine("Player sees : That item is not sold here.");
    Console.WriteLine($"Log records : {ex.GetType().Name}");
    Console.WriteLine("Stack trace (first line):");
    Console.WriteLine((ex.StackTrace ?? "").Split('\n')[0].Trim());
}
finally
{
    Console.WriteLine("finally always runs");
}

// 2. The correction: check instead of letting it throw
Console.WriteLine(PriceFixed("Map"));
Console.WriteLine(PriceFixed("Food"));

// 3. Throw when a rule is broken, and let the caller decide
try
{
    Spend(coins: 5, cost: 8);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Operation 'buy' failed: {ex.Message}");
}

int PriceBroken(string item) => shop[item];

string PriceFixed(string item) =>
    shop.TryGetValue(item, out int price) ? $"{item} costs {price}" : $"{item} is not sold here";

int Spend(int coins, int cost)
{
    if (cost > coins) throw new InvalidOperationException("Not enough coins.");
    return coins - cost;
}
