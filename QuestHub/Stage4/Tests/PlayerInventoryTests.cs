using QuestHub.Models;

namespace QuestHub.Tests;

public class PlayerInventoryTests
{
    private static Player NewPlayer(CharacterType type = CharacterType.Ranger) => new("Arya", type);

    [Fact]
    public void Heal_DoesNotExceedMaximumHealth()
    {
        // Arrange
        var player = NewPlayer();
        player.TakeDamage(10);
        // Act
        player.Heal(50);
        // Assert
        Assert.Equal(100, player.Health);
    }

    [Fact]
    public void TakeDamage_StopsAtZero()
    {
        // Arrange
        var player = NewPlayer();

        // Act
        player.TakeDamage(500);

        // Assert
        Assert.Equal(0, player.Health);
    }

    [Fact]
    public void SpendCoins_CannotMakeBalanceNegative()
    {
        // Arrange
        var player = NewPlayer();
        // Act
        bool spent = player.SpendCoins(11m);
        // Assert
        Assert.False(spent);
        Assert.Equal(10m, player.Coins);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string name)
    {
        // Arrange
        Action create = () => new Player(name, CharacterType.Healer);
        // Act and Assert
        Assert.Throws<ArgumentException>(create);
    }

    [Fact]
    public void UseItem_FailsWhenNotOwned()
    {
        // Arrange
        var player = NewPlayer();
        player.TakeDamage(20);
        // Act
        bool used = player.UseItem(ItemCatalogue.Food, out _);
        // Assert
        Assert.False(used);
        Assert.Equal(80, player.Health);
    }

    [Fact]
    public void UseItem_ReducesQuantity()
    {
        // Arrange
        var player = NewPlayer();
        player.Inventory.Add(ItemCatalogue.Food, 2);
        player.TakeDamage(20);
        // Act
        player.UseItem(ItemCatalogue.Food, out _);
        // Assert
        Assert.Equal(1, player.Inventory.TotalQuantity);
        Assert.Equal(83, player.Health);
    }

    [Fact]
    public void Healer_GetsExtraFiveFromPotion()
    {
        // Arrange
        var healer = NewPlayer(CharacterType.Healer);
        healer.Inventory.Add(ItemCatalogue.HealingPotion);
        healer.TakeDamage(50);

        // Act
        healer.UseItem(ItemCatalogue.HealingPotion, out _);

        // Assert
        Assert.Equal(65, healer.Health);
    }

    [Fact]
    public void Warrior_TakesLessPhysicalDamage()
    {
        // Arrange
        var warrior = NewPlayer(CharacterType.Warrior);

        // Act
        int taken = warrior.ReceiveAttack(20, 0);

        // Assert
        Assert.Equal(15, taken);
    }

    [Fact]
    public void Ranger_EarnsTenPercentMoreWhenExploring()
    {
        // Arrange
        var ranger = NewPlayer();

        // Act
        decimal gained = ranger.EarnExplorationCoins(10m);

        // Assert
        Assert.Equal(11m, gained);
    }

    [Fact]
    public void Equip_ReplacesItemInSameSlot()
    {
        // Arrange
        var player = NewPlayer();
        player.Inventory.Add(ItemCatalogue.BasicArmor);
        player.Inventory.Add(ItemCatalogue.AdvancedArmor);
        player.Equipment.Equip(ItemCatalogue.BasicArmor);

        // Act
        player.Equipment.Equip(ItemCatalogue.AdvancedArmor);

        // Assert
        Assert.Same(ItemCatalogue.AdvancedArmor, player.Equipment.Armor);
    }

    [Fact]
    public void ItemIds_AreNeverReused()
    {
        // Arrange
        var inventory = NewPlayer().Inventory;
        inventory.Add(ItemCatalogue.Food);
        inventory.Remove(ItemCatalogue.Food);

        // Act
        inventory.Add(ItemCatalogue.Food);

        // Assert
        Assert.Equal(2, inventory.Entries[0].Id);
    }
}
