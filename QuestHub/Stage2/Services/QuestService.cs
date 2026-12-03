using QuestHub.Models;

namespace QuestHub.Services;

public class QuestService
{
    private readonly IClock clock;
    public QuestService(IClock clock) => this.clock = clock;

    public bool Start(Player player, string questId)
    {
        Quest quest = player.Journal.Get(questId);
        return player.Journal.PrerequisitesMet(quest) && quest.Start(clock.Today);
    }

    // Completes a quest once and pays its reward once
    public bool TryComplete(Player player, string questId, List<string> messages)
    {
        Quest quest = player.Journal.Get(questId);
        if (!player.Journal.PrerequisitesMet(quest) || !quest.Complete(clock.Today)) return false;

        player.EarnCoins(quest.Reward.Coins);
        int levels = player.GainXp(quest.Reward.Xp);
        messages.Add($"Quest completed: {quest.Title}. Reward: {quest.Reward.Coins} coins, {quest.Reward.Xp} XP.");
        if (levels > 0) messages.Add($"Level up! You are now level {player.Level}.");
        return true;
    }

    // Apply expiry and any progress the player has already made
    public List<string> Update(Player player)
    {
        var messages = new List<string>();
        foreach (Quest quest in player.Journal.Quests)
        {
            if (quest.CheckExpiry(clock.Today))
                messages.Add($"Quest failed (deadline passed): {quest.Title}. Restart it from the journal.");
        }

        Quest keyQuest = player.Journal.Get(QuestJournal.ObtainKey);
        if (keyQuest.Status == QuestStatus.NotStarted && Start(player, QuestJournal.ObtainKey))
            messages.Add("New quest started: Obtain Temple Key.");

        if (player.Inventory.Owns(ItemCatalogue.TempleKey))
            TryComplete(player, QuestJournal.ObtainKey, messages);

        return messages;
    }

    public List<string> EnemyDefeated(Player player, Enemy enemy, Location location)
    {
        var messages = new List<string>();
        if (enemy is Tiger && location == Location.Forest)
        {
            Quest quest = player.Journal.Get(QuestJournal.DefeatTiger);
            if (quest.Status == QuestStatus.NotStarted) Start(player, quest.Id);
            TryComplete(player, quest.Id, messages);
        }
        return messages;
    }
}
