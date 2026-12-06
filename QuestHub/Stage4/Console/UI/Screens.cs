using QuestHub.Models;
using QuestHub.Persistence;
using QuestHub.Services;

namespace QuestHub.UI;

public static class Input
{
    public static string Text(string prompt)
    {
        Console.Write(prompt);
        string? text = Console.ReadLine();
        if (text == null) Environment.Exit(0);
        return text.Trim();
    }

    public static int Number(string prompt, int min, int max)
    {
        while (true)
        {
            if (int.TryParse(Text(prompt), out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"Please enter a whole number from {min} to {max}.");
        }
    }

    public static bool Confirm(string prompt) => Text(prompt).Equals("y", StringComparison.OrdinalIgnoreCase);

    public static void Show(IEnumerable<string> messages)
    {
        foreach (string message in messages) Console.WriteLine(message);
    }
}

public class CombatScreen
{
    public CombatResult Fight(GameSession session, Enemy enemy, Location location)
    {
        Player player = session.Player;
        ICombatService combat = session.Combat;
        int damageTaken = 0;
        Console.WriteLine($"\nA {enemy.Name} appears! (Health {enemy.Health})");

        while (player.Health > 0)
        {
            Console.WriteLine($"\nYour health: {player.Health} / {player.MaxHealth}");
            Console.WriteLine("1. Attack  2. Use Item  3. Escape");
            var action = (CombatAction)(Input.Number("Choose an option: ", 1, 3) - 1);

            if (action == CombatAction.Attack)
            {
                var (damage, defeated) = combat.PlayerAttack(player, enemy);
                string weapon = player.Equipment.Weapon?.Name ?? "bare hands";
                Console.WriteLine($"{player.Name} attacks with {weapon} for {damage}.");
                Console.WriteLine($"{enemy.Name} health: {enemy.Health} / {enemy.MaxHealth}");

                if (defeated)
                {
                    int level = player.Level;
                    CombatResult won = combat.Finish(player, enemy, damageTaken);
                    Console.WriteLine($"You defeated the {enemy.Name}! +{won.Coins} coins, +{won.Xp} XP.");
                    if (player.Level > level) Console.WriteLine($"Level up! You are now level {player.Level}.");
                    return won;
                }
            }
            else if (action == CombatAction.UseItem)
            {
                if (!UseHealingItem(session, location)) continue;   // no turn is lost
            }
            else if (combat.TryEscape())
            {
                Console.WriteLine("You escaped. No rewards.");
                return combat.Finish(player, enemy, damageTaken);
            }
            else
            {
                Console.WriteLine("You could not escape!");
            }

            var (taken, text) = combat.EnemyAttack(enemy, player);
            damageTaken += taken;
            Console.WriteLine($"{text} You take {taken} damage.");
        }

        return combat.Finish(player, enemy, damageTaken);
    }

    private static bool UseHealingItem(GameSession session, Location location)
    {
        var usable = session.Player.Inventory.Entries.Where(e => e.Item is IUsable).ToList();
        if (usable.Count == 0) { Console.WriteLine("You have no healing items."); return false; }

        foreach (var entry in usable) Console.WriteLine($"{entry.Id}. {entry.Item.Name} x {entry.Quantity}");
        string choice = Input.Text("Item ID (Enter to cancel): ");
        var picked = usable.FirstOrDefault(e => e.Id.ToString() == choice);
        if (picked == null) { Console.WriteLine("No item used."); return false; }

        bool used = session.UseItem(picked.Item, location, out string message);
        Console.WriteLine(message);
        return used;
    }
}

public static class InventoryScreen
{
    public static async Task ShowAsync(GameSession session, Location location, Func<Task> save)
    {
        Player player = session.Player;
        while (true)
        {
            Console.WriteLine("\nYour Inventory:");
            if (player.Inventory.Entries.Count == 0)
                Console.WriteLine("It is empty. Visit the Village to buy supplies.");
            else
                Print(player, player.Inventory.Entries);

            Console.WriteLine("\n1. Search  2. Use item  3. Equip  4. Unequip weapon  5. Unequip armor  6. Return");
            switch (Input.Text("Choose an option: "))
            {
                case "1":
                    var found = player.Inventory.Search(Input.Text("Item name or ID: "));
                    if (found.Count == 0) Console.WriteLine("No matching item.");
                    else Print(player, found);
                    break;
                case "2":
                    Item? toUse = Pick(player, "Item name or ID to use: ");
                    if (toUse != null)
                    {
                        bool used = session.UseItem(toUse, location, out string message);
                        Console.WriteLine(message);
                        if (used) await save();
                    }
                    break;
                case "3":
                    Item? toEquip = Pick(player, "Item name or ID to equip: ");
                    if (toEquip != null)
                    {
                        session.Equip(toEquip);
                        Console.WriteLine($"Equipped {toEquip.Name}.");
                        await save();
                    }
                    break;
                case "4": session.EnsureActive(); player.Equipment.UnequipWeapon(); Console.WriteLine("Weapon slot is empty."); await save(); break;
                case "5": session.EnsureActive(); player.Equipment.UnequipArmor(); Console.WriteLine("Armor slot is empty."); await save(); break;
                case "6": return;
                default: Console.WriteLine("Invalid selection."); break;
            }
        }
    }

    private static Item? Pick(Player player, string prompt)
    {
        var found = player.Inventory.Search(Input.Text(prompt));
        if (found.Count == 1) return found[0].Item;
        Console.WriteLine(found.Count == 0 ? "You do not own that item." : "More than one item matches. Use the ID.");
        return null;
    }

    private static void Print(Player player, IEnumerable<InventoryEntry> entries)
    {
        Console.WriteLine("ID  Item              Quantity  Type");
        foreach (InventoryEntry e in entries)
        {
            bool equipped = e.Item == player.Equipment.Weapon || e.Item == player.Equipment.Armor;
            string mark = equipped ? " (equipped)" : "";
            Console.WriteLine($"{e.Id,-4}{e.Item.Name,-18}{e.Quantity,-10}{e.Item.Category}{mark}");
        }
    }
}

public static class ShopScreen
{
    public static async Task ShowAsync(GameSession session, Func<Task> save)
    {
        Player player = session.Player;
        ShopService shop = session.Shop;
        if (!session.EnterVillage())
        {
            Console.WriteLine($"You need {ShopService.EntryFee:0.00} coins to enter the Village.");
            return;
        }
        await save();
        Console.WriteLine($"\nWelcome to the Village.\nEntry fee paid: {ShopService.EntryFee:0.00} coins.");

        MarketCondition market = shop.PickMarket();   // fixed for this visit
        Console.WriteLine(market.Label);
        var items = ItemCatalogue.ForSale;
        int back = items.Count + 1;

        while (true)
        {
            Console.WriteLine($"\nCoins: {player.Coins:0.00}");
            foreach (var (number, forSale) in items)
                Console.WriteLine($"{number}. {forSale.Name,-18}{shop.Price(forSale, market):0.00}");
            Console.WriteLine($"{back}. Return to Main Menu");

            int choice = Input.Number("Choose an option: ", 1, back);
            if (choice == back) return;

            Item item = items[choice];
            int quantity = Input.Number("Enter quantity (1-99): ", 1, 99);
            if (session.Buy(item, quantity, market, out decimal total))
            {
                await save();   // coins, items and the history record are stored together
                Console.WriteLine("----- Receipt -----");
                Console.WriteLine($"{item.Name} x {quantity} @ {shop.Price(item, market):0.00}");
                Console.WriteLine($"Purchase total: {total:0.00} coins");
                Console.WriteLine($"Remaining coins: {player.Coins:0.00}");
            }
            else
            {
                Console.WriteLine($"You cannot afford that. Total {total:0.00}, you have {player.Coins:0.00}.");
            }
        }
    }
}

public static class JournalScreen
{
    public static async Task ShowAsync(GameSession session, Func<Task> save)
    {
        Player player = session.Player;
        QuestService quests = session.Quests;
        GameClock clock = session.Clock;
        bool finished = session.Status != GameStatus.Active;
        while (true)
        {
            if (!finished)
            {
                Input.Show(quests.Update(player));
                session.Recorder.SyncProgress(player, Location.Village);
                await save();
            }
            Console.WriteLine($"\nQUEST JOURNAL   (today: {clock.Today:yyyy-MM-dd})");
            Console.WriteLine(new string('-', 60));
            foreach (Quest q in player.Journal.Quests)
            {
                string extra = q.Id == QuestJournal.EnterTemple ? " and the final treasure" : "";
                string earned = q.RewardEarned == null ? "-" : $"{q.RewardEarned.Coins} coins, {q.RewardEarned.Xp} XP";
                Console.WriteLine($"{q.Id}  {q.Title,-24}{player.Journal.Describe(q)}");
                Console.WriteLine($"    {q.Description}");
                Console.WriteLine($"    Reward: {q.Reward.Coins} coins, {q.Reward.Xp} XP{extra}");
                Console.WriteLine($"    Started: {Format(q.StartDate)} | Completed: {Format(q.CompletionDate)} | Deadline: {Format(q.Deadline)}");
                Console.WriteLine($"    Earned: {earned}");
            }
            Console.WriteLine(new string('-', 60));
            if (finished)
            {
                Console.WriteLine("This adventure is finished, so the journal is read-only.");
                return;
            }

            Console.WriteLine("1. Start or restart 'Defeat the Tiger'  2. Advance one day (demo)  3. Return");
            switch (Input.Text("Choose an option: "))
            {
                case "1":
                    Console.WriteLine(quests.Start(player, QuestJournal.DefeatTiger)
                        ? "Quest started."
                        : "That quest cannot be started now.");
                    break;
                case "2": clock.AdvanceDay(); break;
                case "3": return;
                default: Console.WriteLine("Invalid selection."); break;
            }
        }
    }

    private static string Format(DateOnly? date) => date?.ToString("yyyy-MM-dd") ?? "-";
}
