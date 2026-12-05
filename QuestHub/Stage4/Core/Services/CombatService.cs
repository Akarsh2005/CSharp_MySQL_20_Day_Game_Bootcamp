using QuestHub.Models;

namespace QuestHub.Services;

// One combat engine for every enemy type. No console code here.
public class CombatService : ICombatService
{
    private readonly IRandomSource random;
    private readonly HashSet<Enemy> rewarded = new();   // no duplicate rewards

    public CombatService(IRandomSource random) => this.random = random;

    public (int Damage, bool Defeated) PlayerAttack(Player player, Enemy enemy)
    {
        int before = enemy.Health;
        IAttackable target = enemy;                       // used through the interface
        target.TakeDamage(player.AttackPower);
        return (before - enemy.Health, enemy.IsDefeated); // named tuple
    }

    public (int Damage, string Text) EnemyAttack(Enemy enemy, Player player)
    {
        if (enemy.IsDefeated || player.Health == 0) return (0, "");
        var (physical, poison, text) = enemy.Attack(random);
        bool hadShield = player.Inventory.Owns(ItemCatalogue.TreasureShield);
        int taken = player.ReceiveAttack(physical, poison);
        if (hadShield && taken == 0) text += " Your Treasure Shield absorbs the blow.";
        return (taken, text);
    }

    public bool TryEscape() => random.Next(1, 101) <= 70;

    // Decides how a battle ended and pays the reward for a victory
    public CombatResult Finish(Player player, Enemy enemy, int damageReceived)
    {
        if (enemy.IsDefeated)
        {
            var (coins, xp, _) = AwardVictory(player, enemy);
            return new CombatResult(CombatOutcome.Victory, enemy.Name, coins, xp, damageReceived);
        }
        CombatOutcome outcome = player.Health == 0 ? CombatOutcome.Defeat : CombatOutcome.Escaped;
        return new CombatResult(outcome, enemy.Name, 0, 0, damageReceived);
    }

    public (int Coins, int Xp, int Levels) AwardVictory(Player player, Enemy enemy)
    {
        if (!enemy.IsDefeated || !rewarded.Add(enemy)) return (0, 0, 0);
        player.EarnCoins(enemy.CoinReward);
        int levels = player.GainXp(enemy.XpReward);
        return (enemy.CoinReward, enemy.XpReward, levels);
    }
}
