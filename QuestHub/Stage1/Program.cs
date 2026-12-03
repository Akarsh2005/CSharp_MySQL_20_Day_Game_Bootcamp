// QuestHub: The Treasure Hunt (Week 1)
// Run: dotnet run          (random game)
//      dotnet run -- 7     (repeatable game using seed 7, useful for testing)
class Program
{
    const int MaxHealth = 100;
    const decimal VictoryCoins = 50m;
    const decimal VillageFee = 5m;
    const int Forest = 1;
    const int Cave = 2;

    // Array: a fixed set of messages
    static readonly string[] PenaltyMessages =
    {
        "You lost your coin pouch.",
        "You had to pay a security guard.",
        "You had to repair damaged tools."
    };

    // Dictionary: look up price and healing by item name
    static readonly Dictionary<string, (decimal Price, int Healing)> Catalogue = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Food"] = (2.00m, 3),
        ["Healing Potion"] = (5.00m, 10)
    };

    class InventoryItem
    {
        public int Id;
        public string Name = "";
        public int Quantity;
    }

    static Random random = new();
    static string playerName = "";
    static int health = MaxHealth;
    static decimal coins = 10m;
    static int turns = 0;
    static int nextItemId = 1;                              // never reused
    static readonly List<InventoryItem> inventory = new();  // List: grows and shrinks
    static readonly HashSet<string> visited = new();        // HashSet: no duplicates

    static void Main(string[] args)
    {
        if (args.Length > 0 && int.TryParse(args[0], out int seed)) random = new Random(seed);

        Console.WriteLine("================================");
        Console.WriteLine("   QUESTHUB: TREASURE HUNT");
        Console.WriteLine("================================");
        playerName = ReadName();
        ShowHealthAndCoins();

        bool playing = true;
        while (playing)
        {
            Console.WriteLine();
            Console.WriteLine("1. Explore Forest");
            Console.WriteLine("2. Explore Cave");
            Console.WriteLine("3. Visit Village");
            Console.WriteLine("4. View Inventory");
            Console.WriteLine("5. View Player Status");
            Console.WriteLine("6. Exit Game");

            switch (ReadText("Choose an option: "))
            {
                case "1": Explore(Forest, "Forest"); break;
                case "2": Explore(Cave, "Cave"); break;
                case "3": VisitVillage(); break;
                case "4": ManageInventory(); break;
                case "5": ShowStatus(); break;
                case "6": playing = !Confirm("Are you sure you want to exit? (y/n): "); break;
                default: Console.WriteLine("Invalid option. Please choose 1 to 6."); break;
            }

            if (playing && IsGameOver()) playing = false;
        }
        Console.WriteLine("Thanks for playing!");
    }

    // ---------- input helpers ----------
    static string ReadText(string prompt)
    {
        Console.Write(prompt);
        string? text = Console.ReadLine();
        if (text == null) Environment.Exit(0);   // input stream closed
        return text.Trim();
    }

    static string ReadName()
    {
        while (true)
        {
            string name = ReadText("Enter your name: ");
            if (name.Length > 0) return name;
            Console.WriteLine("Name cannot be blank.");
        }
    }

    static int ReadNumber(string prompt, int min, int max)
    {
        while (true)
        {
            if (int.TryParse(ReadText(prompt), out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"Please enter a whole number from {min} to {max}.");
        }
    }

    static bool Confirm(string prompt) => ReadText(prompt).Equals("y", StringComparison.OrdinalIgnoreCase);

    // ---------- exploration ----------
    static void Explore(int location, string locationName)
    {
        turns++;
        visited.Add(locationName);
        int number = random.Next(1, 101);
        Console.WriteLine($"\nYou explored the {locationName}.");
        Console.WriteLine($"Random number: {number}");

        if (number % 2 == location % 2)
        {
            decimal reward = location == Forest ? 5m : 10m;
            coins += reward;
            Console.WriteLine($"The number matches the {locationName}! You gained {reward:0.00} coins.");
        }
        else
        {
            decimal lost = Math.Min(coins, 5m);   // coins never go below zero
            coins -= lost;
            Console.WriteLine($"{PenaltyMessages[random.Next(PenaltyMessages.Length)]} You lost {lost:0.00} coins.");

            // Chosen rule: a mismatch on a multiple of 3 also injures the player
            if (number % 3 == 0)
            {
                health = Math.Max(0, health - 10);
                Console.WriteLine("You were injured! Health -10.");
            }
        }

        if (health > 0 && number % 25 == 0) BonusPouch(number);
        ShowHealthAndCoins();
    }

    static void BonusPouch(int number)
    {
        Console.WriteLine("\n*** Bonus pouch! ***");
        int guess = ReadNumber("Guess a number from 1 to 100: ", 1, 100);
        if (Math.Abs(guess - number) <= 10)
        {
            coins += 20m;
            Console.WriteLine($"Within 10 of {number}. You win 20 bonus coins!");
        }
        else
        {
            Console.WriteLine($"The number was {number}. No bonus this time.");
        }
    }

    // ---------- village ----------
    static void VisitVillage()
    {
        if (coins < VillageFee)
        {
            Console.WriteLine($"You need {VillageFee:0.00} coins to enter the Village.");
            return;
        }
        coins -= VillageFee;
        Console.WriteLine($"\nWelcome to the Village.\nEntry fee paid: {VillageFee:0.00} coins.");

        var (label, multiplier) = PickMarket();   // fixed for this whole visit
        Console.WriteLine(label);

        while (true)
        {
            Console.WriteLine($"\nCoins: {coins:0.00}");
            Console.WriteLine($"1. Food            {AdjustedPrice("Food", multiplier):0.00}");
            Console.WriteLine($"2. Healing Potion  {AdjustedPrice("Healing Potion", multiplier):0.00}");
            Console.WriteLine("3. Return to Main Menu");

            string choice = ReadText("Choose an option: ");
            if (choice == "3") return;
            if (choice != "1" && choice != "2")
            {
                Console.WriteLine("Invalid selection.");
                continue;
            }
            Buy(choice == "1" ? "Food" : "Healing Potion", multiplier);
        }
    }

    static (string Label, decimal Multiplier) PickMarket()
    {
        switch (random.Next(3))
        {
            case 0: return ("Normal prices today.", 1.00m);
            case 1: return ("Festival discount: 10% OFF!", 0.90m);
            default: return ("High-demand season: prices up 10%.", 1.10m);
        }
    }

    static decimal AdjustedPrice(string item, decimal multiplier) =>
        Math.Round(Catalogue[item].Price * multiplier, 2);

    static void Buy(string item, decimal multiplier)
    {
        int quantity = ReadNumber("Enter quantity (1-99): ", 1, 99);
        decimal price = AdjustedPrice(item, multiplier);
        decimal total = price * quantity;

        if (total > coins)
        {
            Console.WriteLine($"You cannot afford that. Total {total:0.00}, you have {coins:0.00}.");
            return;
        }
        coins -= total;
        AddItem(item, quantity);
        Console.WriteLine("----- Receipt -----");
        Console.WriteLine($"{item} x {quantity} @ {price:0.00}");
        Console.WriteLine($"Purchase total: {total:0.00} coins");
        Console.WriteLine($"Remaining coins: {coins:0.00}");
    }

    // ---------- inventory ----------
    static void AddItem(string name, int quantity)
    {
        InventoryItem? item = inventory.Find(i => i.Name == name);
        if (item == null) inventory.Add(new InventoryItem { Id = nextItemId++, Name = name, Quantity = quantity });
        else item.Quantity += quantity;
    }

    static List<InventoryItem> Search(string text)
    {
        if (int.TryParse(text, out int id)) return inventory.FindAll(i => i.Id == id);
        if (text.Length == 0) return new List<InventoryItem>();
        return inventory.FindAll(i => i.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    static void ShowItems(List<InventoryItem> items)
    {
        Console.WriteLine("ID  Item              Quantity");
        foreach (InventoryItem i in items)
            Console.WriteLine($"{i.Id,-4}{i.Name,-18}{i.Quantity}");
    }

    static void ManageInventory()
    {
        while (true)
        {
            Console.WriteLine("\nYour Inventory:");
            if (inventory.Count == 0) Console.WriteLine("It is empty. Visit the Village to buy supplies.");
            else ShowItems(inventory);

            Console.WriteLine("\n1. Search  2. Use item  3. Return to Main Menu");
            switch (ReadText("Choose an option: "))
            {
                case "1":
                    var found = Search(ReadText("Item name or ID: "));
                    if (found.Count == 0) Console.WriteLine("No matching item.");
                    else ShowItems(found);
                    break;
                case "2": UseItem(ReadText("Item name or ID to use: ")); break;
                case "3": return;
                default: Console.WriteLine("Invalid selection."); break;
            }
        }
    }

    static void UseItem(string text)
    {
        var found = Search(text);
        if (found.Count == 0) { Console.WriteLine("You do not own that item."); return; }
        if (found.Count > 1) { Console.WriteLine("More than one item matches. Use the ID."); return; }
        if (health >= MaxHealth) { Console.WriteLine("Your health is already full."); return; }

        InventoryItem item = found[0];
        health = Math.Min(MaxHealth, health + Catalogue[item.Name].Healing);
        item.Quantity--;
        if (item.Quantity == 0) inventory.Remove(item);
        Console.WriteLine($"You used {item.Name}. Health: {health}");
    }

    // ---------- status and end of game ----------
    static int TotalQuantity()
    {
        int total = 0;
        foreach (InventoryItem i in inventory) total += i.Quantity;
        return total;
    }

    static void ShowHealthAndCoins() => Console.WriteLine($"\nHealth: {health}\nCoins: {coins:0.00}");

    static void ShowStatus()
    {
        Console.WriteLine($"\nPlayer: {playerName}");
        Console.WriteLine($"Health: {health}");
        Console.WriteLine($"Coins: {coins:0.00}");
        Console.WriteLine($"Inventory quantity: {TotalQuantity()}");
        Console.WriteLine($"Unique locations visited: {visited.Count}");
        Console.WriteLine($"Exploration turns: {turns}");
    }

    static bool IsGameOver()
    {
        if (health <= 0) Console.WriteLine("\nYou have been defeated.");
        else if (coins >= VictoryCoins) Console.WriteLine("\nVICTORY! The treasure has been unlocked!");
        else return false;

        ShowStatus();
        return true;
    }
}
