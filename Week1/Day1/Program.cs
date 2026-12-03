// Week 1 Day 1: variables, types, input and output
Console.WriteLine("=== Player Profile Card ===");

Console.Write("Enter your name: ");
string name = Console.ReadLine()?.Trim() ?? "";
if (name.Length == 0) name = "Adventurer";

Console.Write("Enter your age: ");
bool isNumber = int.TryParse(Console.ReadLine(), out int age);

int health = 100;          // whole number
decimal coins = 10m;       // money: use decimal
bool isAlive = true;       // true or false
char rank = 'C';           // one character
var title = "Explorer";    // the compiler infers string

Console.WriteLine();
Console.WriteLine($"Name  : {name} the {title}");
Console.WriteLine(isNumber ? $"Age   : {age}" : "Age   : not a valid number");
Console.WriteLine($"Health: {health}");
Console.WriteLine($"Coins : {coins:0.00}");
Console.WriteLine($"Alive : {isAlive}");
Console.WriteLine($"Rank  : {rank}");

coins += 5m;
Console.WriteLine($"Coins after a reward: {coins:0.00}");
Console.WriteLine($"decimal 0.1 + 0.2 = {0.1m + 0.2m}");
Console.WriteLine($"double  0.1 + 0.2 = {0.1 + 0.2}");
