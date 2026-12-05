using QuestHub.Models;

namespace QuestHub.Services;

public record RuinsChallenge(int A, int B)
{
    public int Answer => A * B;
}

public record RuinsResult(bool Correct, int Damage, string Message, List<string> QuestMessages);

// The Ruins rules, moved out of the menu code so they can be tested
public class RuinsService
{
    public const int RewardsPerDay = 3;

    private readonly IRandomSource random;
    private readonly IClock clock;
    private readonly QuestService quests;
    private readonly ExplorationService exploration;
    private DateOnly rewardDay;
    private int rewardsToday;

    public DateOnly? RewardDay => rewardDay == default ? null : rewardDay;
    public int RewardsToday => rewardsToday;

    public void Restore(DateOnly? day, int count)
    {
        rewardDay = day ?? default;
        rewardsToday = count;
    }

    public RuinsService(IRandomSource random, IClock clock, QuestService quests, ExplorationService exploration)
    {
        this.random = random;
        this.clock = clock;
        this.quests = quests;
        this.exploration = exploration;
    }

    public RuinsChallenge NewChallenge() => new(random.Next(2, 10), random.Next(2, 10));

    public RuinsResult Solve(Player player, RuinsChallenge challenge, int answer)
    {
        exploration.MarkVisited(Location.AncientRuins);
        var questMessages = new List<string>();

        if (answer != challenge.Answer)
        {
            int before = player.Health;
            player.TakeDamage(10);
            return new RuinsResult(false, before - player.Health, "Wrong! A trap hits you.", questMessages);
        }

        if (!player.Journal.IsCompleted(QuestJournal.FindClue))
        {
            player.Journal.ClueFound = true;
            if (quests.AutoClaim) quests.TryComplete(player, QuestJournal.FindClue, questMessages);
            return new RuinsResult(true, 0, "You discover an inscription: the Temple Clue!", questMessages);
        }

        if (rewardDay != clock.Today)
        {
            rewardDay = clock.Today;
            rewardsToday = 0;
        }
        if (rewardsToday >= RewardsPerDay)
            return new RuinsResult(true, 0, "The Ruins hold nothing more today.", questMessages);

        rewardsToday++;
        return new RuinsResult(true, 0, exploration.RuinsLoot(player), questMessages);
    }
}
