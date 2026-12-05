using QuestHub.Models;

namespace QuestHub.Services;

// Interfaces so that randomness and dates can be controlled in tests
public interface IRandomSource
{
    int Next(int minInclusive, int maxExclusive);
}

public class RandomSource : IRandomSource
{
    private readonly Random random;
    public RandomSource(int? seed = null) => random = seed.HasValue ? new Random(seed.Value) : new Random();
    public int Next(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);
}

public interface IClock
{
    DateOnly Today { get; }
    DateTime Now { get; }
}

public class GameClock : IClock
{
    private readonly DateOnly start;
    private int extraDays;
    public GameClock(DateOnly? startDate = null, int daysPassed = 0)
    {
        start = startDate ?? DateOnly.FromDateTime(DateTime.Now);
        extraDays = daysPassed;
    }
    public DateOnly StartDate => start;
    public int DaysPassed => extraDays;
    public DateOnly Today => start.AddDays(extraDays);
    public DateTime Now => Today.ToDateTime(TimeOnly.FromDateTime(DateTime.Now));
    public void AdvanceDay() => extraDays++;   // lets you demonstrate deadlines
}

public interface ICombatService
{
    (int Damage, bool Defeated) PlayerAttack(Player player, Enemy enemy);
    (int Damage, string Text) EnemyAttack(Enemy enemy, Player player);
    bool TryEscape();
    CombatResult Finish(Player player, Enemy enemy, int damageReceived);
    (int Coins, int Xp, int Levels) AwardVictory(Player player, Enemy enemy);
}
