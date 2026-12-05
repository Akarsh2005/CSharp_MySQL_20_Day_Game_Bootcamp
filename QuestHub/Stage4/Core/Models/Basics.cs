namespace QuestHub.Models;

// Enums: a fixed set of named choices
public enum CharacterType { Warrior, Ranger, Healer }
public enum ItemCategory { Consumable, Key, Weapon, Armor, Shield }
public enum QuestStatus { NotStarted, InProgress, Completed, Failed }
public enum CombatAction { Attack, UseItem, Escape }
public enum CombatOutcome { Victory, Defeat, Escaped }
public enum Location { Forest, Cave, Village, AncientRuins, LockedGate, LostTemple }

// Records: small immutable data
public record QuestReward(int Coins, int Xp);
public record MarketCondition(string Label, decimal Multiplier);
public record CombatResult(CombatOutcome Outcome, string EnemyName, int Coins, int Xp, int DamageReceived = 0);

// Interfaces
public interface IAttackable
{
    string Name { get; }
    int Health { get; }
    void TakeDamage(int amount);
}

public interface IUsable
{
    // Returns false (and changes nothing) when the item cannot be used now
    bool TryUse(Player player, out string message);
}
