using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub;

// Simple rule checks (xUnit comes in Week 3)
public static class SelfCheck
{
    private class FixedRandom : IRandomSource
    {
        private readonly int value;
        public FixedRandom(int value) => this.value = value;
        public int Next(int minInclusive, int maxExclusive) => Math.Clamp(value, minInclusive, maxExclusive - 1);
    }

    private static int failures;

    private static void Check(string title, bool passed)
    {
        if (!passed) failures++;
        Console.WriteLine($"{(passed ? "PASS" : "FAIL")} - {title}");
    }

    private static bool Throws(Action action)
    {
        try { action(); return false; }
        catch (ArgumentException) { return true; }
    }

    public static int Run()
    {
        failures = 0;
        CheckPlayer();
        CheckCombat();
        CheckQuests();
        CheckWorldAndShop();
        Console.WriteLine(failures == 0 ? "\nAll checks passed." : $"\n{failures} check(s) failed.");
        return failures == 0 ? 0 : 1;
    }

    private static void CheckPlayer()
    {
        Check("Blank name is rejected", Throws(() => new Player(" ", CharacterType.Warrior)));
        Check("Negative coins are rejected", Throws(() => new Player("A", CharacterType.Warrior, 100, -1)));

        var warrior = new Player("W", CharacterType.Warrior);
        Check("Warrior takes 5 less physical damage", warrior.ReceiveAttack(20, 0) == 15);

        var ranger = new Player("R", CharacterType.Ranger);
        Check("Ranger gets 10% more exploration coins", ranger.EarnExplorationCoins(10m) == 11m);

        var healer = new Player("H", CharacterType.Healer);
        healer.TakeDamage(50);
        healer.Inventory.Add(ItemCatalogue.HealingPotion);
        healer.UseItem(ItemCatalogue.HealingPotion, out _);
        Check("Healer potion restores 15", healer.Health == 65);
        Check("Used consumable is removed", !healer.Inventory.Owns(ItemCatalogue.HealingPotion));
        Check("Cannot use an unowned item", !healer.UseItem(ItemCatalogue.Food, out _));
        Check("Cannot equip an unowned item", !healer.Equipment.Equip(ItemCatalogue.BasicArmor));

        healer.Heal(500);
        Check("Health never exceeds maximum", healer.Health == healer.MaxHealth);
        healer.TakeDamage(500);
        Check("Health never falls below zero", healer.Health == 0);

        healer.Inventory.Add(ItemCatalogue.BasicArmor);
        healer.Inventory.Add(ItemCatalogue.AdvancedArmor);
        healer.Equipment.Equip(ItemCatalogue.BasicArmor);
        healer.Equipment.Equip(ItemCatalogue.AdvancedArmor);
        Check("New armor replaces old armor", healer.Equipment.Armor == ItemCatalogue.AdvancedArmor);
        healer.Equipment.UnequipArmor();
        Check("Armor can be unequipped", healer.Equipment.Armor == null);

        var student = new Player("L", CharacterType.Healer);
        student.GainXp(100);
        Check("100 XP gives level 2 and +10 max health", student.Level == 2 && student.MaxHealth == 110);
    }

    private static void CheckCombat()
    {
        var combat = new CombatService(new FixedRandom(1));
        var enemies = new List<Enemy> { new Frog(), new Snake(), new Tiger(), new TempleGuardian() };
        int different = enemies.Select(e => e.Attack(new FixedRandom(1)).Text).Distinct().Count();
        Check("Enemy types behave differently through the base type", different == 4);
        Check("Snake poison adds damage", new Snake().Attack(new FixedRandom(1)).Poison == 5);

        var hero = new Player("Arya", CharacterType.Ranger);
        var frog = new Frog();
        Check("Living enemy gives no reward", combat.AwardVictory(hero, frog).Coins == 0);
        combat.PlayerAttack(hero, frog);
        Check("Two attacks defeat a Frog", combat.PlayerAttack(hero, frog).Defeated);
        Check("Victory awards coins and XP", combat.AwardVictory(hero, frog) is { Coins: 3, Xp: 10 });
        Check("Same victory is not rewarded twice", combat.AwardVictory(hero, frog).Xp == 0);

        var weak = new Player("Weak", CharacterType.Ranger, maxHealth: 10);
        combat.EnemyAttack(new Tiger(), weak);
        Check("A lost fight leaves health at zero", weak.Health == 0);
    }

    private static void CheckQuests()
    {
        var clock = new GameClock(new DateOnly(2026, 10, 23));
        var quests = new QuestService(clock);
        var hero = new Player("Arya", CharacterType.Ranger);
        var messages = new List<string>();

        Check("Dependent quest cannot start early", !quests.Start(hero, QuestJournal.ObtainKey));
        quests.Start(hero, QuestJournal.FindClue);
        Check("Unfinished quest has no completion date",
              hero.Journal.Get(QuestJournal.FindClue).CompletionDate == null);
        Check("Quest completes", quests.TryComplete(hero, QuestJournal.FindClue, messages));
        decimal coins = hero.Coins;
        Check("Reward cannot be claimed twice",
              !quests.TryComplete(hero, QuestJournal.FindClue, messages) && hero.Coins == coins);

        quests.Start(hero, QuestJournal.DefeatTiger);
        for (int i = 0; i < 4; i++) clock.AdvanceDay();
        quests.Update(hero);
        Check("Missed deadline fails the quest",
              hero.Journal.Get(QuestJournal.DefeatTiger).Status == QuestStatus.Failed);
        Check("Failed quest can be restarted", quests.Start(hero, QuestJournal.DefeatTiger));

        var quest = new Quest("X", "Dates", "Date check", new QuestReward(1, 1));
        quest.Start(clock.Today);
        Check("Completion before start date is rejected", !quest.Complete(clock.Today.AddDays(-1)));
    }

    private static void CheckWorldAndShop()
    {
        var hero = new Player("Arya", CharacterType.Ranger);
        var world = new ExplorationService(new FixedRandom(0));
        Check("Gate stays locked without a key", !world.TryOpenGate(hero));
        hero.Inventory.Add(ItemCatalogue.TempleKey);
        Check("Key opens the gate and is consumed",
              world.TryOpenGate(hero) && !hero.Inventory.Owns(ItemCatalogue.TempleKey));
        Check("Temple needs the earlier quests", !world.CanEnterTemple(hero));

        var walker = new Player("W", CharacterType.Warrior);
        world.Explore(walker, Location.Forest, 37);
        world.Explore(walker, Location.Forest, 37);
        Check("Odd Forest number gains 5 coins each time", walker.Coins == 20m);
        Check("Revisits do not add unique locations", world.Visited.Count == 1 && world.Turns == 2);
        Check("Guess within 10 wins the bonus", world.ResolveBonus(walker, 50, 60) == 20m);
        Check("Guess outside 10 wins nothing", world.ResolveBonus(walker, 50, 61) == 0m);

        var shop = new ShopService(new FixedRandom(1));
        var buyer = new Player("B", CharacterType.Warrior);
        var market = shop.PickMarket();
        Check("Festival price of Food is 1.80", shop.Price(ItemCatalogue.Food, market) == 1.80m);
        Check("Unaffordable purchase is rejected",
              !shop.TryBuy(buyer, ItemCatalogue.AdvancedArmor, 1, market, out _));
        bool bought = shop.TryBuy(buyer, ItemCatalogue.Food, 2, market, out decimal total);
        Check("Affordable purchase succeeds", bought && total == 3.60m && buyer.Coins == 6.40m);

        buyer.Inventory.Remove(ItemCatalogue.Food);
        buyer.Inventory.Remove(ItemCatalogue.Food);
        buyer.Inventory.Add(ItemCatalogue.Food);
        Check("Item IDs are never reused", buyer.Inventory.Entries[0].Id == 2);
    }
}
