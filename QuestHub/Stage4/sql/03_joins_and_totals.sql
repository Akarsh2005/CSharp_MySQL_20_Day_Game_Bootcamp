-- Day 16: joins and aggregation. Run 01 and 02 first.

-- Players joined to inventory and items
SELECT p.Name AS Player, i.Name AS Item, v.Quantity, i.BasePrice * v.Quantity AS Value
FROM Players p
JOIN PlayerInventory v ON v.PlayerId = p.Id
JOIN Items i ON i.Id = v.ItemId;

-- Players joined to quests and adventure history
SELECT p.Name, q.Title, pq.Status, pq.CompletionDate
FROM Players p
JOIN PlayerQuests pq ON pq.PlayerId = p.Id
JOIN Quests q ON q.Id = pq.QuestId;

SELECT p.Name, e.EventType, e.Location, e.CoinsChange
FROM Players p JOIN AdventureEvents e ON e.PlayerId = p.Id
ORDER BY e.Id;

-- Total coins earned and spent for each player
SELECT p.Name,
       SUM(CASE WHEN e.CoinsChange > 0 THEN e.CoinsChange ELSE 0 END) AS Earned,
       SUM(CASE WHEN e.CoinsChange < 0 THEN -e.CoinsChange ELSE 0 END) AS Spent
FROM Players p JOIN AdventureEvents e ON e.PlayerId = p.Id
GROUP BY p.Id, p.Name;

-- Completed quests for each player, including players with none
SELECT p.Name, COUNT(pq.QuestId) AS CompletedQuests
FROM Players p
LEFT JOIN PlayerQuests pq ON pq.PlayerId = p.Id AND pq.Status = 'Completed'
GROUP BY p.Id, p.Name;

-- Locations ranked by number of events, only those with at least one
SELECT Location, COUNT(*) AS Events
FROM AdventureEvents
GROUP BY Location
HAVING COUNT(*) >= 1
ORDER BY Events DESC, Location;

-- Is the index used? Look at the "key" column.
EXPLAIN SELECT * FROM AdventureEvents WHERE PlayerId = 1 AND EventType = 'Purchase';
