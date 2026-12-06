-- Day 16: transactions. Run 01 and 02 first.
-- A purchase must do every step or none of them.

SET @arya = (SELECT Id FROM Players WHERE Name = 'Arya');
SET @potion = (SELECT Id FROM Items WHERE Name = 'Healing Potion');
UPDATE Players SET Coins = 20 WHERE Id = @arya;

-- 1. A successful purchase: all steps are committed together
START TRANSACTION;
SELECT Coins INTO @coins FROM Players WHERE Id = @arya FOR UPDATE;   -- check and lock the balance
UPDATE Players SET Coins = Coins - 5 WHERE Id = @arya AND Coins >= 5;
INSERT INTO PlayerInventory (PlayerId, ItemId, Quantity) VALUES (@arya, @potion, 1)
    ON DUPLICATE KEY UPDATE Quantity = Quantity + 1;
INSERT INTO AdventureEvents (PlayerId, EventType, Location, CoinsChange, Description)
    VALUES (@arya, 'Purchase', 'Village', -5, '1 x Healing Potion');
COMMIT;
SELECT 'after commit' AS Step, Coins FROM Players WHERE Id = @arya;       -- 15.00

-- 2. A failure part way through: ROLLBACK removes the earlier steps as well
START TRANSACTION;
UPDATE Players SET Coins = Coins - 5 WHERE Id = @arya;
SELECT 'inside the transaction' AS Step, Coins FROM Players WHERE Id = @arya;   -- 10.00
-- Imagine the program fails here, before the item is added
ROLLBACK;
SELECT 'after rollback' AS Step, Coins FROM Players WHERE Id = @arya;     -- 15.00 again

-- 3. A procedure that rolls back by itself when any statement raises an error
DROP PROCEDURE IF EXISTS BuyItem;
DELIMITER //
CREATE PROCEDURE BuyItem(IN pPlayer INT, IN pItem INT, IN pQuantity INT)
BEGIN
    DECLARE total DECIMAL(10,2);
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SELECT 'Purchase failed and was rolled back' AS Result;
    END;

    START TRANSACTION;
    SELECT BasePrice * pQuantity INTO total FROM Items WHERE Id = pItem;
    -- The CHECK constraint on Coins raises an error if the balance would go below zero
    UPDATE Players SET Coins = Coins - total WHERE Id = pPlayer;
    INSERT INTO PlayerInventory (PlayerId, ItemId, Quantity) VALUES (pPlayer, pItem, pQuantity)
        ON DUPLICATE KEY UPDATE Quantity = Quantity + pQuantity;
    INSERT INTO AdventureEvents (PlayerId, EventType, Location, CoinsChange, Description)
        SELECT pPlayer, 'Purchase', 'Village', -total, CONCAT(pQuantity, ' x ', Name) FROM Items WHERE Id = pItem;
    COMMIT;
    SELECT 'Purchase committed' AS Result;
END //
DELIMITER ;

CALL BuyItem(@arya, @potion, 1);      -- committed
CALL BuyItem(@arya, @potion, 99);     -- rolled back: not enough coins
SELECT Coins FROM Players WHERE Id = @arya;                                -- 10.00
-- Only the successful purchases left an event behind
SELECT EventType, CoinsChange, Description FROM AdventureEvents WHERE PlayerId = @arya AND EventType = 'Purchase';
