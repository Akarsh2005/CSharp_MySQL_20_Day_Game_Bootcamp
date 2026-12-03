// Week 1 Day 3: loops, methods, parameters, return values, debugging
bool running = true;
while (running)
{
    ShowMenu();
    int choice = ReadNumber("Choose: ", 1, 3);

    switch (choice)
    {
        case 1:
            int quantity = ReadNumber("How many Food (1-99)? ", 1, 99);
            decimal total = CalculateTotal(2.00m, quantity, 0.90m);
            Console.WriteLine($"Total with 10% discount: {total:0.00} coins");
            break;
        case 2:
            for (int i = 1; i <= 5; i++)
                Console.WriteLine($"Price of {i} potion(s): {CalculateTotal(5.00m, i, 1.00m):0.00}");
            break;
        case 3:
            running = false;
            break;
    }
}
Console.WriteLine("Goodbye!");

void ShowMenu()
{
    Console.WriteLine();
    Console.WriteLine("1. Buy Food");
    Console.WriteLine("2. Potion price list");
    Console.WriteLine("3. Exit");
}

int ReadNumber(string prompt, int min, int max)
{
    int value;
    do
    {
        Console.Write(prompt);
        string? text = Console.ReadLine();
        if (text == null) Environment.Exit(0);
        if (int.TryParse(text, out value) && value >= min && value <= max) return value;
        Console.WriteLine($"Enter a number from {min} to {max}.");
    } while (true);
}

decimal CalculateTotal(decimal price, int quantity, decimal multiplier)
{
    decimal unitPrice = Math.Round(price * multiplier, 2);
    return unitPrice * quantity;
}
