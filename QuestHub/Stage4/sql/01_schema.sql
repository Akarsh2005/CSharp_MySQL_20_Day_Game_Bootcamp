-- Day 16: the relational design, written by hand.
-- Runs in its own practice database (questhub_sql). The game itself uses EF Core migrations.
-- Safe to run again: it drops and recreates the practice tables.

DROP TABLE IF EXISTS CombatHistory, AdventureEvents, PlayerQuests, PlayerInventory, QuestPrerequisites,
                     Players, Quests, Items, Enemies;

CREATE TABLE Items (
    Id          INT AUTO_INCREMENT PRIMARY KEY,
    Name        VARCHAR(50)   NOT NULL UNIQUE,
    Category    VARCHAR(20)   NOT NULL,
    BasePrice   DECIMAL(10,2) NOT NULL CHECK (BasePrice >= 0)
);

CREATE TABLE Players (
    Id                INT AUTO_INCREMENT PRIMARY KEY,
    Name              VARCHAR(50)   NOT NULL UNIQUE,
    Health            INT           NOT NULL DEFAULT 100,
    MaxHealth         INT           NOT NULL DEFAULT 100,
    Coins             DECIMAL(10,2) NOT NULL DEFAULT 10.00,
    Level             INT           NOT NULL DEFAULT 1,
    Xp                INT           NOT NULL DEFAULT 0,
    EquippedWeaponId  INT           NULL,
    IsActive          BOOLEAN       NOT NULL DEFAULT TRUE,
    CONSTRAINT CK_Players_Health CHECK (Health BETWEEN 0 AND MaxHealth),
    CONSTRAINT CK_Players_Coins  CHECK (Coins >= 0),
    FOREIGN KEY (EquippedWeaponId) REFERENCES Items(Id) ON DELETE RESTRICT
);

CREATE TABLE PlayerInventory (
    PlayerId  INT NOT NULL,
    ItemId    INT NOT NULL,
    Quantity  INT NOT NULL CHECK (Quantity > 0),
    PRIMARY KEY (PlayerId, ItemId),                      -- one row per player and item
    FOREIGN KEY (PlayerId) REFERENCES Players(Id) ON DELETE CASCADE,
    FOREIGN KEY (ItemId)   REFERENCES Items(Id)   ON DELETE RESTRICT
);

CREATE TABLE Quests (
    Id           VARCHAR(5)   PRIMARY KEY,
    Title        VARCHAR(100) NOT NULL UNIQUE,
    Description  VARCHAR(300) NOT NULL,
    RewardCoins  INT          NOT NULL CHECK (RewardCoins >= 0),
    RewardXp     INT          NOT NULL CHECK (RewardXp >= 0)
);

CREATE TABLE QuestPrerequisites (
    QuestId          VARCHAR(5) NOT NULL,
    RequiredQuestId  VARCHAR(5) NOT NULL,
    PRIMARY KEY (QuestId, RequiredQuestId),
    FOREIGN KEY (QuestId)         REFERENCES Quests(Id) ON DELETE CASCADE,
    FOREIGN KEY (RequiredQuestId) REFERENCES Quests(Id) ON DELETE RESTRICT
);

CREATE TABLE PlayerQuests (
    PlayerId        INT         NOT NULL,
    QuestId         VARCHAR(5)  NOT NULL,
    Status          VARCHAR(20) NOT NULL DEFAULT 'NotStarted',
    StartDate       DATE        NULL,
    CompletionDate  DATE        NULL,
    RewardClaimed   BOOLEAN     NOT NULL DEFAULT FALSE,
    PRIMARY KEY (PlayerId, QuestId),                     -- one journal line per quest
    CHECK (CompletionDate IS NULL OR CompletionDate >= StartDate),
    FOREIGN KEY (PlayerId) REFERENCES Players(Id) ON DELETE CASCADE,
    FOREIGN KEY (QuestId)  REFERENCES Quests(Id)  ON DELETE RESTRICT,
    INDEX IX_PlayerQuests_Status (PlayerId, Status)
);

CREATE TABLE AdventureEvents (
    Id             BIGINT AUTO_INCREMENT PRIMARY KEY,
    PlayerId       INT           NOT NULL,
    OccurredAt     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    EventType      VARCHAR(20)   NOT NULL,
    Location       VARCHAR(20)   NOT NULL,
    CoinsChange    DECIMAL(10,2) NOT NULL DEFAULT 0,
    Description    VARCHAR(300)  NOT NULL,
    FOREIGN KEY (PlayerId) REFERENCES Players(Id) ON DELETE CASCADE,
    INDEX IX_Events_PlayerType (PlayerId, EventType)
);

CREATE TABLE Enemies (
    Id            INT AUTO_INCREMENT PRIMARY KEY,
    Name          VARCHAR(50) NOT NULL UNIQUE,
    MaxHealth     INT         NOT NULL CHECK (MaxHealth > 0),
    AttackDamage  INT         NOT NULL CHECK (AttackDamage >= 0)
);

CREATE TABLE CombatHistory (
    Id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    PlayerId        INT         NOT NULL,
    EnemyId         INT         NOT NULL,
    Outcome         VARCHAR(20) NOT NULL,
    DamageReceived  INT         NOT NULL DEFAULT 0,
    CoinsReward     INT         NOT NULL DEFAULT 0,
    FOREIGN KEY (PlayerId) REFERENCES Players(Id) ON DELETE CASCADE,
    FOREIGN KEY (EnemyId)  REFERENCES Enemies(Id) ON DELETE RESTRICT,
    INDEX IX_Combat_PlayerEnemy (PlayerId, EnemyId)
);

-- Reference data
INSERT INTO Items (Name, Category, BasePrice) VALUES
    ('Food', 'Consumable', 2), ('Healing Potion', 'Consumable', 5), ('Temple Key', 'Key', 0),
    ('Basic Armor', 'Armor', 12), ('Advanced Armor', 'Armor', 25), ('Warrior Sword', 'Weapon', 18),
    ('Ranger Bow', 'Weapon', 16);

INSERT INTO Quests VALUES
    ('Q1', 'Find the Clue', 'Find the Temple Clue.', 10, 20),
    ('Q2', 'Obtain Temple Key', 'Find the key.', 15, 30),
    ('Q3', 'Defeat the Tiger', 'Defeat a Tiger in the Forest.', 20, 40),
    ('Q4', 'Enter the Lost Temple', 'Defeat the Temple Guardian.', 50, 0);

INSERT INTO QuestPrerequisites VALUES ('Q2','Q1'), ('Q3','Q1'), ('Q4','Q1'), ('Q4','Q2'), ('Q4','Q3');

INSERT INTO Enemies (Name, MaxHealth, AttackDamage) VALUES
    ('Frog', 20, 5), ('Snake', 40, 10), ('Tiger', 70, 20), ('Temple Guardian', 100, 15);

SELECT 'Schema created' AS Result;
SHOW TABLES;
