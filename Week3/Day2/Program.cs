// Week 3 Day 2: GroupBy, aggregation, Join and deferred execution
var battles = new List<Battle>
{
    new("Frog", true, 4),
    new("Tiger", false, 20),
    new("Frog", true, 6),
    new("Tiger", true, 40)
};

Console.WriteLine("Per enemy:");
foreach (var group in battles.GroupBy(b => b.Enemy))
{
    Console.WriteLine($"  {group.Key}: fights {group.Count()}, wins {group.Count(b => b.Won)}, " +
                      $"damage {group.Sum(b => b.Damage)}, average {group.Average(b => b.Damage)}");
}

var quests = new[] { new Quest("Q1", "Find the Clue"), new Quest("Q2", "Obtain Key") };
var completions = new[] { new Completion("Q1", 10) };

Console.WriteLine("Quest report (keeps unfinished quests):");
var report = quests.GroupJoin(completions, q => q.Id, c => c.QuestId,
    (q, matches) => new { q.Title, Reward = matches.Sum(m => m.Coins), Done = matches.Any() });
foreach (var row in report)
    Console.WriteLine($"  {row.Title}: {(row.Done ? $"{row.Reward} coins" : "incomplete")}");

var strong = battles.Where(b => b.Damage >= 20);   // deferred: nothing has run yet
var snapshot = strong.ToList();                    // runs now
battles.Add(new Battle("Snake", true, 25));
Console.WriteLine($"Deferred query: {strong.Count()}");
Console.WriteLine($"Snapshot list : {snapshot.Count}");

record Battle(string Enemy, bool Won, int Damage);
record Quest(string Id, string Title);
record Completion(string QuestId, int Coins);
