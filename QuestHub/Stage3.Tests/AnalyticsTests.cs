using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub.Tests;

public class AnalyticsTests
{
    private readonly FixedClock clock = new();
    private readonly AdventureHistory history;
    private readonly AnalyticsService analytics;

    public AnalyticsTests()
    {
        history = new AdventureHistory(clock);
        analytics = new AnalyticsService(history);

        Add(EventType.Exploration, Location.Forest, coins: 5m);
        Add(EventType.Combat, Location.Forest, coins: 3m, damage: 4, enemy: "Frog", battle: BattleResult.Won);
        Add(EventType.Combat, Location.Forest, coins: 3m, damage: 6, enemy: "Frog", battle: BattleResult.Won);
        Add(EventType.Combat, Location.Cave, damage: 20, enemy: "Tiger", battle: BattleResult.Lost);
        Add(EventType.Purchase, Location.Village, coins: -5m);
        Add(EventType.Exploration, Location.Cave, coins: -5m, damage: 10);
        Add(EventType.QuestCompleted, Location.Cave, coins: 15m, questId: QuestJournal.ObtainKey);
    }

    private void Add(EventType type, Location location, decimal coins = 0m, int damage = 0,
                     string? enemy = null, string? questId = null, BattleResult? battle = null)
    {
        clock.Now = clock.Now.AddMinutes(1);
        history.Add(type, location, type.ToString(), coins, damage, enemy, questId, battle);
    }

    [Fact]
    public void Filters_ReturnExpectedEvents()
    {
        // Arrange is done in the constructor
        // Act
        var won = analytics.Battles(BattleResult.Won);
        var lost = analytics.Battles(BattleResult.Lost);
        var cave = analytics.EventsAt(Location.Cave);
        var big = analytics.EarningsOver(10m);
        // Assert
        Assert.Equal(2, won.Count);
        Assert.Equal("Tiger", Assert.Single(lost).EnemyName);
        Assert.Equal(3, cave.Count);
        Assert.Equal(15m, Assert.Single(big).CoinsChange);
        Assert.Equal(7, analytics.Summaries().Count);
    }

    [Fact]
    public void Sorting_ProducesExpectedOrder()
    {
        // Act
        var recent = analytics.Recent();
        var enemies = analytics.EnemiesByVictories();
        var locations = analytics.LocationsByCoinsEarned();

        // Assert
        Assert.Equal(new[] { 7, 6, 5, 4, 3 }, recent.Select(r => r.Id));
        Assert.Equal(new[] { "Frog", "Tiger" }, enemies.Select(e => e.Enemy));
        Assert.Equal(Location.Cave, locations[0].Location);
        Assert.Equal(15m, locations[0].Earned);
    }

    [Fact]
    public void Grouping_ProducesCorrectCountsAndTotals()
    {
        // Act
        var byType = analytics.ByEventType();
        var all = analytics.Overall();
        var frog = analytics.EnemiesByVictories()[0];

        // Assert
        Assert.Equal(3, byType.Single(g => g.Group == "Combat").Events);
        Assert.Equal(26m, all.Earned);
        Assert.Equal(5m, all.Spent);
        Assert.Equal(5m, all.Lost);
        Assert.Equal(40, all.Damage);
        Assert.Equal(2, all.Wins);
        Assert.Equal(1, all.Losses);
        Assert.Equal(10.0, all.AverageDamagePerBattle);
        Assert.Equal(5.0, frog.AverageDamage);
    }

    [Fact]
    public void Join_IncludesIncompleteQuests()
    {
        // Arrange
        var journal = new QuestJournal();

        // Act
        var report = analytics.QuestReport(journal);

        // Assert
        Assert.Equal(4, report.Count);
        Assert.True(report.Single(r => r.Id == QuestJournal.ObtainKey).Completed);
        Assert.Equal(15m, report.Single(r => r.Id == QuestJournal.ObtainKey).Reward);
        Assert.False(report.Single(r => r.Id == QuestJournal.FindClue).Completed);
        Assert.Null(report.Single(r => r.Id == QuestJournal.FindClue).CompletedAt);
    }

    [Fact]
    public void QuestStatusGroups_AndRewards_AreCorrect()
    {
        // Arrange
        var quests = new QuestService(clock);
        var player = new Player("Arya", CharacterType.Ranger);
        quests.Start(player, QuestJournal.FindClue);
        quests.TryComplete(player, QuestJournal.FindClue, new List<string>());

        // Act
        var groups = analytics.ByQuestStatus(player.Journal);

        // Assert
        Assert.Equal(1, groups.Single(g => g.Status == QuestStatus.Completed).Quests);
        Assert.Equal(3, groups.Single(g => g.Status == QuestStatus.NotStarted).Quests);
        Assert.Equal((10, 20), analytics.TotalQuestRewards(player.Journal));
        Assert.Equal(QuestJournal.FindClue, analytics.QuestsByReward(player.Journal)[0].Id);
    }

    [Fact]
    public void DeferredQuery_SeesLaterChanges_ButListDoesNot()
    {
        // Act
        var (deferred, materialised) = AnalyticsService.DeferredDemo();

        // Assert
        Assert.Equal(2, deferred);
        Assert.Equal(1, materialised);
    }

    [Fact]
    public void EmptyHistory_GivesZeroTotals()
    {
        // Arrange
        var empty = new AnalyticsService(new AdventureHistory(clock));

        // Act
        var all = empty.Overall();

        // Assert
        Assert.Equal(0, all.Events);
        Assert.Equal(0.0, all.AverageDamagePerBattle);
        Assert.Empty(empty.EnemiesByVictories());
    }
}
