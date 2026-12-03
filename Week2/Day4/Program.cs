// Week 2 Day 4: enums, records, tuples, nullable values, dates
var today = new DateOnly(2026, 10, 23);   // fixed date, so output is repeatable

var quest = new Quest("Q3", "Defeat the Tiger", new QuestReward(20, 40));
Print(quest);

quest.Start(today, deadline: today.AddDays(3));
Print(quest);

var earned = quest.Complete(today.AddDays(1));
Console.WriteLine($"Earned {earned.Coins} coins and {earned.Xp} XP");
Print(quest);

var again = quest.Complete(today.AddDays(2));
Console.WriteLine($"Claim again: {again.Coins} coins, {again.Xp} XP");

var late = new Quest("Q9", "Late Quest", new QuestReward(5, 5));
late.Start(today, deadline: today.AddDays(1));
late.CheckExpiry(today.AddDays(2));
Print(late);

void Print(Quest q)
{
    string started = q.StartDate?.ToString("yyyy-MM-dd") ?? "-";
    string completed = q.CompletionDate?.ToString("yyyy-MM-dd") ?? "-";
    Console.WriteLine($"{q.Id} {q.Title}: {q.Status} | started {started} | completed {completed}");
}

enum QuestStatus { NotStarted, InProgress, Completed, Failed }

record QuestReward(int Coins, int Xp);

class Quest
{
    public string Id { get; }
    public string Title { get; }
    public QuestReward Reward { get; }
    public QuestStatus Status { get; private set; } = QuestStatus.NotStarted;
    public DateOnly? StartDate { get; private set; }
    public DateOnly? CompletionDate { get; private set; }   // null until completed
    public DateOnly? Deadline { get; private set; }

    public Quest(string id, string title, QuestReward reward)
    {
        Id = id;
        Title = title;
        Reward = reward;
    }

    public void Start(DateOnly date, DateOnly? deadline = null)
    {
        if (Status != QuestStatus.NotStarted) return;
        if (deadline < date) throw new ArgumentException("Deadline is before the start date.");
        StartDate = date;
        Deadline = deadline;
        Status = QuestStatus.InProgress;
    }

    public void CheckExpiry(DateOnly today)
    {
        if (Status == QuestStatus.InProgress && Deadline.HasValue && today > Deadline.Value)
            Status = QuestStatus.Failed;
    }

    public (int Coins, int Xp) Complete(DateOnly date)
    {
        CheckExpiry(date);
        if (Status != QuestStatus.InProgress || date < StartDate) return (0, 0);
        CompletionDate = date;
        Status = QuestStatus.Completed;
        return (Reward.Coins, Reward.Xp);
    }
}
