using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub.Tests;

public class CombatQuestTests
{
    private readonly FixedClock clock = new();

    [Fact]
    public void DefeatingEnemy_AwardsCoinsAndXp()
    {
        // Arrange
        var combat = new CombatService(new FixedRandom(1));
        var player = new Player("Arya", CharacterType.Ranger);
        var frog = new Frog();
        combat.PlayerAttack(player, frog);
        combat.PlayerAttack(player, frog);
        // Act
        CombatResult result = combat.Finish(player, frog, 0);
        // Assert
        Assert.Equal(CombatOutcome.Victory, result.Outcome);
        Assert.Equal(13m, player.Coins);
        Assert.Equal(10, player.Xp);
    }

    [Fact]
    public void LosingBattle_RecordsLostOutcome()
    {
        // Arrange
        var combat = new CombatService(new FixedRandom(1));
        var history = new AdventureHistory(clock);
        var recorder = new AdventureRecorder(history);
        var player = new Player("Arya", CharacterType.Ranger, maxHealth: 10);
        var tiger = new Tiger();
        int damage = combat.EnemyAttack(tiger, player).Damage;
        // Act
        recorder.Battle(Location.Forest, combat.Finish(player, tiger, damage));
        // Assert
        AdventureRecord record = Assert.Single(history.Records);
        Assert.Equal(BattleResult.Lost, record.Battle);
        Assert.Equal(10, record.DamageReceived);
        Assert.Equal(0m, record.CoinsChange);
    }

    [Fact]
    public void Quest_CannotCompleteBeforePrerequisites()
    {
        // Arrange
        var quests = new QuestService(clock);
        var player = new Player("Arya", CharacterType.Ranger);
        // Act
        bool completed = quests.TryComplete(player, QuestJournal.ObtainKey, new List<string>());
        // Assert
        Assert.False(completed);
    }

    [Fact]
    public void QuestReward_CannotBeClaimedTwice()
    {
        // Arrange
        var quests = new QuestService(clock);
        var player = new Player("Arya", CharacterType.Ranger);
        quests.Start(player, QuestJournal.FindClue);
        quests.TryComplete(player, QuestJournal.FindClue, new List<string>());

        // Act
        bool again = quests.TryComplete(player, QuestJournal.FindClue, new List<string>());

        // Assert
        Assert.False(again);
        Assert.Equal(20m, player.Coins);
        Assert.Equal(20, player.Xp);
    }

    [Fact]
    public void Quest_FailsAfterDeadlineAndCanRestart()
    {
        // Arrange
        var quests = new QuestService(clock);
        var player = new Player("Arya", CharacterType.Ranger);
        quests.Start(player, QuestJournal.FindClue);
        quests.TryComplete(player, QuestJournal.FindClue, new List<string>());
        quests.Start(player, QuestJournal.DefeatTiger);
        clock.Now = clock.Now.AddDays(4);

        // Act
        quests.Update(player);

        // Assert
        Assert.Equal(QuestStatus.Failed, player.Journal.Get(QuestJournal.DefeatTiger).Status);
        Assert.True(quests.Start(player, QuestJournal.DefeatTiger));
    }

    [Fact]
    public void Experience_LevelsUpAndRaisesMaximumHealth()
    {
        // Arrange
        var player = new Player("Arya", CharacterType.Healer);

        // Act
        int levels = player.GainXp(210);

        // Assert
        Assert.Equal(2, levels);
        Assert.Equal(3, player.Level);
        Assert.Equal(120, player.MaxHealth);
    }

    [Fact]
    public void SyncProgress_RecordsEachQuestAndLevelOnce()
    {
        // Arrange
        var history = new AdventureHistory(clock);
        var recorder = new AdventureRecorder(history);
        var quests = new QuestService(clock);
        var player = new Player("Arya", CharacterType.Ranger);
        quests.Start(player, QuestJournal.FindClue);
        quests.TryComplete(player, QuestJournal.FindClue, new List<string>());
        player.GainXp(100);

        // Act
        recorder.SyncProgress(player, Location.AncientRuins);
        recorder.SyncProgress(player, Location.AncientRuins);

        // Assert
        Assert.Single(history.Records, r => r.Type == EventType.QuestCompleted);
        Assert.Single(history.Records, r => r.Type == EventType.LevelUp);
    }

    [Fact]
    public void Ruins_LimitsRewardsToThreePerDay()
    {
        // Arrange
        var quests = new QuestService(clock);
        var exploration = new ExplorationService(new FixedRandom(0));
        var ruins = new RuinsService(new FixedRandom(0), clock, quests, exploration);
        var player = new Player("Arya", CharacterType.Warrior);
        quests.Start(player, QuestJournal.FindClue);
        var challenge = new RuinsChallenge(3, 4);
        ruins.Solve(player, challenge, 12);                 // the clue is not a daily reward
        for (int i = 0; i < 3; i++) ruins.Solve(player, challenge, 12);
        decimal coins = player.Coins;

        // Act
        RuinsResult fourth = ruins.Solve(player, challenge, 12);

        // Assert
        Assert.Equal(coins, player.Coins);
        Assert.Equal("The Ruins hold nothing more today.", fourth.Message);
        clock.Now = clock.Now.AddDays(1);
        ruins.Solve(player, challenge, 12);
        Assert.Equal(coins + 5m, player.Coins);
    }

    [Fact]
    public void Ruins_WrongAnswerCostsHealth()
    {
        // Arrange
        var exploration = new ExplorationService(new FixedRandom(0));
        var ruins = new RuinsService(new FixedRandom(0), clock, new QuestService(clock), exploration);
        var player = new Player("Arya", CharacterType.Warrior);

        // Act
        RuinsResult result = ruins.Solve(player, new RuinsChallenge(2, 2), 5);

        // Assert
        Assert.False(result.Correct);
        Assert.Equal(90, player.Health);
    }

    [Fact]
    public void TempleKey_OpensGateAndIsConsumed()
    {
        // Arrange
        var exploration = new ExplorationService(new FixedRandom(0));
        var player = new Player("Arya", CharacterType.Ranger);
        player.Inventory.Add(ItemCatalogue.TempleKey);

        // Act
        bool opened = exploration.TryOpenGate(player);

        // Assert
        Assert.True(opened);
        Assert.False(player.Inventory.Owns(ItemCatalogue.TempleKey));
        Assert.False(exploration.CanEnterTemple(player));
    }

    [Fact]
    public void Shop_AppliesFestivalPriceAndRejectsUnaffordable()
    {
        // Arrange
        var shop = new ShopService(new FixedRandom(1));
        var player = new Player("Arya", CharacterType.Warrior);
        MarketCondition market = shop.PickMarket();

        // Act
        bool armor = shop.TryBuy(player, ItemCatalogue.AdvancedArmor, 1, market, out _);
        bool food = shop.TryBuy(player, ItemCatalogue.Food, 2, market, out decimal total);

        // Assert
        Assert.False(armor);
        Assert.True(food);
        Assert.Equal(3.60m, total);
        Assert.Equal(6.40m, player.Coins);
    }
}
