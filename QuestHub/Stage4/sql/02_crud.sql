-- Day 16: Create, Read, Update, Delete. Run 01_schema.sql first.

-- CREATE a player and add inventory items
INSERT INTO Players (Name) VALUES ('Arya'), ('Bran');
SET @arya = (SELECT Id FROM Players WHERE Name = 'Arya');

INSERT INTO PlayerInventory (PlayerId, ItemId, Quantity)
SELECT @arya, Id, 2 FROM Items WHERE Name = 'Food';

-- Adding the same item again must increase the quantity, not add a second row
INSERT INTO PlayerInventory (PlayerId, ItemId, Quantity)
SELECT @arya, Id, 1 FROM Items WHERE Name = 'Food'
ON DUPLICATE KEY UPDATE Quantity = Quantity + 1;

INSERT INTO PlayerQuests (PlayerId, QuestId, Status, StartDate)
VALUES (@arya, 'Q1', 'InProgress', CURDATE());

INSERT INTO AdventureEvents (PlayerId, EventType, Location, CoinsChange, Description) VALUES
    (@arya, 'Exploration', 'Forest', 5, 'Rolled 41'),
    (@arya, 'Exploration', 'Cave', 10, 'Rolled 42'),
    (@arya, 'Purchase', 'Village', -4, '2 x Food');

-- READ a profile, inventory and quest journal
SELECT Name, Health, MaxHealth, Coins, Level, Xp FROM Players WHERE Id = @arya;

SELECT i.Name, v.Quantity
FROM PlayerInventory v JOIN Items i ON i.Id = v.ItemId
WHERE v.PlayerId = @arya;

SELECT q.Id, q.Title, COALESCE(pq.Status, 'NotStarted') AS Status
FROM Quests q
LEFT JOIN PlayerQuests pq ON pq.QuestId = q.Id AND pq.PlayerId = @arya
ORDER BY q.Id;

-- UPDATE health, coins, equipment and quest status
UPDATE Players SET Health = 90, Coins = Coins + 10 WHERE Id = @arya;
UPDATE Players SET EquippedWeaponId = (SELECT Id FROM Items WHERE Name = 'Warrior Sword') WHERE Id = @arya;
UPDATE PlayerQuests SET Status = 'Completed', CompletionDate = CURDATE(), RewardClaimed = TRUE
WHERE PlayerId = @arya AND QuestId = 'Q1' AND RewardClaimed = FALSE;
SELECT ROW_COUNT() AS RewardsPaidNow;      -- 1
UPDATE PlayerQuests SET RewardClaimed = TRUE
WHERE PlayerId = @arya AND QuestId = 'Q1' AND RewardClaimed = FALSE;
SELECT ROW_COUNT() AS RewardsPaidAgain;    -- 0: already claimed

-- DEACTIVATE (keep history) or DELETE (cascade removes the player's rows)
UPDATE Players SET IsActive = FALSE WHERE Name = 'Bran';
DELETE FROM Players WHERE Name = 'Bran' AND IsActive = FALSE;
SELECT Name, IsActive FROM Players;
