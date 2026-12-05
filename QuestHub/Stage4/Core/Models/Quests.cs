namespace QuestHub.Models;

public class Quest
{
    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public QuestReward Reward { get; }
    public IReadOnlyList<string> Prerequisites { get; }
    public int? DaysAllowed { get; }               // null = no deadline

    public QuestStatus Status { get; private set; } = QuestStatus.NotStarted;
    public DateOnly? StartDate { get; private set; }
    public DateOnly? CompletionDate { get; private set; }
    public DateOnly? Deadline { get; private set; }
    public QuestReward? RewardEarned { get; private set; }

    public Quest(string id, string title, string description, QuestReward reward,
                 int? daysAllowed = null, params string[] prerequisites)
    {
        Id = id;
        Title = title;
        Description = description;
        Reward = reward;
        DaysAllowed = daysAllowed;
        Prerequisites = prerequisites;
    }

    // Used only when a saved quest is loaded
    public void Restore(QuestStatus status, DateOnly? started, DateOnly? completed, DateOnly? deadline)
    {
        Status = status;
        StartDate = started;
        CompletionDate = completed;
        Deadline = deadline;
        RewardEarned = status == QuestStatus.Completed ? Reward : null;
    }

    // A Failed quest may be started again, so the game can never get stuck
    public bool Start(DateOnly today)
    {
        if (Status != QuestStatus.NotStarted && Status != QuestStatus.Failed) return false;
        StartDate = today;
        CompletionDate = null;
        Deadline = DaysAllowed.HasValue ? today.AddDays(DaysAllowed.Value) : null;
        Status = QuestStatus.InProgress;
        return true;
    }

    // Expiry rule: past the deadline and not completed means Failed
    public bool CheckExpiry(DateOnly today)
    {
        if (Status != QuestStatus.InProgress || Deadline == null || today <= Deadline.Value) return false;
        Status = QuestStatus.Failed;
        return true;
    }

    public bool Complete(DateOnly today)
    {
        CheckExpiry(today);
        if (Status != QuestStatus.InProgress || StartDate == null || today < StartDate.Value) return false;
        CompletionDate = today;
        Status = QuestStatus.Completed;
        RewardEarned = Reward;
        return true;
    }
}

public class QuestJournal
{
    public const string FindClue = "Q1";
    public const string ObtainKey = "Q2";
    public const string DefeatTiger = "Q3";
    public const string EnterTemple = "Q4";

    private readonly List<Quest> quests = new()
    {
        new Quest(FindClue, "Find the Clue", "Explore the Ancient Ruins and find the Temple Clue.",
                  new QuestReward(10, 20)),
        new Quest(ObtainKey, "Obtain Temple Key", "Find the key in the Cave or the Ruins.",
                  new QuestReward(15, 30), null, FindClue),
        new Quest(DefeatTiger, "Defeat the Tiger", "Defeat a Tiger in the Forest within 3 days.",
                  new QuestReward(20, 40), 3, FindClue),
        new Quest(EnterTemple, "Enter the Lost Temple", "Open the Locked Gate and defeat the Temple Guardian.",
                  new QuestReward(50, 0), null, FindClue, ObtainKey, DefeatTiger)
    };

    public IReadOnlyList<Quest> Quests => quests;

    // What the player has achieved. A quest can be claimed when its condition is met.
    public bool ClueFound { get; set; }
    public DateOnly? TigerDefeatedOn { get; set; }
    public bool GuardianDefeated { get; set; }

    public Quest Get(string id) => quests.First(q => q.Id == id);

    public bool IsCompleted(string id) => Get(id).Status == QuestStatus.Completed;

    public bool PrerequisitesMet(Quest quest) => quest.Prerequisites.All(IsCompleted);

    // What the journal shows to the player
    public string Describe(Quest quest) => quest.Status switch
    {
        QuestStatus.NotStarted => PrerequisitesMet(quest) ? "Available" : "Locked",
        QuestStatus.InProgress => "In Progress",
        QuestStatus.Completed => "Completed",
        _ => "Failed"
    };
}
