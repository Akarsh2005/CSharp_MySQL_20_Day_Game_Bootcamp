// Week 1 Day 2: conditions, switch, operators, Random, validation
var random = new Random();
int coins = 10;

Console.WriteLine("1. Forest (odd wins 5)");
Console.WriteLine("2. Cave (even wins 10)");
Console.Write("Choose a location: ");

if (!int.TryParse(Console.ReadLine(), out int choice) || choice < 1 || choice > 2)
{
    Console.WriteLine("Invalid choice. Please enter 1 or 2.");
    return;
}

int number = random.Next(1, 101);   // 1 to 100
bool isOdd = number % 2 != 0;
Console.WriteLine($"Random number: {number}");

switch (choice)
{
    case 1 when isOdd:
        coins += 5;
        Console.WriteLine("Forest match! You gain 5 coins.");
        break;
    case 2 when !isOdd:
        coins += 10;
        Console.WriteLine("Cave match! You gain 10 coins.");
        break;
    default:
        coins = Math.Max(0, coins - 5);
        Console.WriteLine("No match. You lose 5 coins.");
        break;
}

if (number == 25 || number == 50 || number == 75 || number == 100)
    Console.WriteLine("Bonus pouch event!");
else
    Console.WriteLine("No bonus pouch this time.");

Console.WriteLine($"Coins: {coins}");
