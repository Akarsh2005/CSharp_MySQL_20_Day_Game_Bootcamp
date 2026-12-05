using QuestHub.Models;
using QuestHub.Persistence;
using QuestHub.Services;

namespace QuestHub.Tests;

public class SessionAndShieldTests
{
    private static readonly MarketCondition Normal = new("Normal", 1.00m);
    private static readonly DateOnly Day = new(2026, 11, 2);

    private static GameSession NewSession(bool autoClaim = true, int random = 41) =>
        GameSession.CreateNew("Arya", CharacterType.Warrior, new FixedRandom(random), Day, autoClaim);

    [Fact]
    public void Snapshot_ThenRestore_KeepsTheWholeGame()
    {
        // Arrange
        GameSession game = NewSession();
        game.NewRiddle();
        game.AnswerRiddle(81);
        game.Player.EarnCoins(100);
        game.EnterVillage();
        game.Buy(ItemCatalogue.WarriorSword, 1, Normal, out _);
        game.Equip(ItemCatalogue.WarriorSword);
        game.Clock.AdvanceDay();
        game.AfterAction(Location.Village);

        // Act
        GameSession loaded = GameSession.Restore(game.Snapshot(), new FixedRandom(41));

        // Assert
        Assert.Equal(game.Player.Coins, loaded.Player.Coins);
        Assert.Equal(game.Player.Xp, loaded.Player.Xp);
        Assert.Equal("Warrior Sword", loaded.Player.Equipment.Weapon!.Name);
        Assert.True(loaded.Player.Journal.IsCompleted(QuestJournal.FindClue));
        Assert.Equal(Day.AddDays(1), loaded.Clock.Today);
        Assert.Equal(game.Exploration.Visited.Order(), loaded.Exploration.Visited.Order());
    }

    [Fact]
    public void ClaimMode_PaysOnlyWhenTheQuestIsClaimed_AndOnlyOnce()
    {
        GameSession game = NewSession(autoClaim: false);
        game.NewRiddle();
        game.AnswerRiddle(81);
        Assert.Equal(10m, game.Player.Coins);

        game.CompleteQuest(QuestJournal.FindClue);

        Assert.Equal(20m, game.Player.Coins);
        Assert.Throws<GameRuleException>(() => game.CompleteQuest(QuestJournal.FindClue));
    }

    [Fact]
    public void ClaimingBeforeTheConditionIsMet_IsRejected()
    {
        GameSession game = NewSession(autoClaim: false);

        Assert.Throws<GameRuleException>(() => game.CompleteQuest(QuestJournal.FindClue));
    }

    [Fact]
    public void ADefeatedAdventurer_CannotAct()
    {
        GameSession game = NewSession();
        game.Player.TakeDamage(100);
        game.AfterAction(Location.Forest);

        Assert.Equal(GameStatus.Defeated, game.Status);
        Assert.Throws<GameRuleException>(() => game.BeginExploration(Location.Forest));
    }

    // ---------- Treasure Shield (change request) ----------
    [Fact]
    public void Shield_IsBoughtThroughTheShop_For12Coins()
    {
        GameSession game = NewSession();
        game.Player.EarnCoins(10);

        bool bought = game.Buy(ItemCatalogue.TreasureShield, 1, Normal, out decimal total);

        Assert.True(bought);
        Assert.Equal(12m, total);
        Assert.Equal(8m, game.Player.Coins);
        Assert.Contains(game.Snapshot().Inventory, i => i.Item == "Treasure Shield" && i.Quantity == 1);
    }

    [Fact]
    public void Shield_StopsExactlyOneAttack_AndIsConsumed()
    {
        var player = new Player("Arya", CharacterType.Ranger);
        player.Inventory.Add(ItemCatalogue.TreasureShield);

        int first = player.ReceiveAttack(physical: 20, poison: 5);
        int second = player.ReceiveAttack(physical: 20, poison: 0);

        Assert.Equal(0, first);
        Assert.Equal(20, second);
        Assert.False(player.Inventory.Owns(ItemCatalogue.TreasureShield));
    }

    [Fact]
    public void Shield_IsHonouredByTheCombatService()
    {
        var player = new Player("Arya", CharacterType.Ranger);
        player.Inventory.Add(ItemCatalogue.TreasureShield);

        var (damage, text) = new CombatService(new FixedRandom(50)).EnemyAttack(new Tiger(), player);

        Assert.Equal(0, damage);
        Assert.Contains("Treasure Shield", text);
        Assert.Equal(100, player.Health);
    }
}
