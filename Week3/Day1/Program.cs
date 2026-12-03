// Week 3 Day 1: LINQ Where, Select, OrderBy, Take
var battles = new List<Battle>
{
    new(1, "Frog", "Forest", true, 3),
    new(2, "Tiger", "Forest", false, 0),
    new(3, "Snake", "Cave", true, 6),
    new(4, "Frog", "Cave", true, 3),
    new(5, "Tiger", "Forest", true, 12)
};

Console.WriteLine("Battles won:");
foreach (var b in battles.Where(b => b.Won))
    Console.WriteLine($"  {b.Id} {b.Enemy}");

Console.WriteLine("Short summary:");
foreach (var s in battles.Select(b => new { b.Enemy, b.Location }).Take(3))
    Console.WriteLine($"  {s.Enemy} in the {s.Location}");

Console.WriteLine("Ranked by coins:");
foreach (var b in battles.OrderByDescending(b => b.Coins).ThenBy(b => b.Id).Take(3))
    Console.WriteLine($"  {b.Enemy} {b.Coins}");

Console.WriteLine("Two most recent:");
foreach (var b in battles.OrderByDescending(b => b.Id).Take(2))
    Console.WriteLine($"  {b.Id} {b.Enemy}");

record Battle(int Id, string Enemy, string Location, bool Won, int Coins);
