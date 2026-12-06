# Core / Models: the game objects

Folder: `Core/Models` (plus `Core/Persistence/GameState.cs`).
These classes are the "things" in the game: player, enemies, items, quests, history.
None of them knows about MySQL, the console or the web.

---

## 1. Basics.cs: names and small shared types

### What it does
Defines the fixed lists of choices (enums), a few tiny data records, and two interfaces.

### Enums (fixed lists)
| Enum | Values | Used for |
|---|---|---|
| `CharacterType` | Warrior, Ranger, Healer | The player's class |
| `ItemCategory` | Consumable, Key, Weapon, Armor, Shield | What kind of item |
| `QuestStatus` | NotStarted, InProgress, Completed, Failed | Quest progress |
| `CombatAction` | Attack, UseItem, Escape | The 3 fight choices |
| `CombatOutcome` | Victory, Defeat, Escaped | How a fight ended |
| `Location` | Forest, Cave, Village, AncientRuins, LockedGate, LostTemple | Places |

In MySQL these are stored as **readable text** (for example `"Warrior"`), not numbers. That is set in `QuestHubDbContext`.

### Records (small read-only data)
| Record | Holds |
|---|---|
| `QuestReward(Coins, Xp)` | A quest's reward |
| `MarketCondition(Label, Multiplier)` | Today's shop prices: 1.00 normal, 0.90 discount, 1.10 expensive |
| `CombatResult(Outcome, EnemyName, Coins, Xp, DamageReceived)` | The result of one fight |

### Interfaces
| Interface | Promise | Who has it |
|---|---|---|
| `IAttackable` | Has `Name`, `Health` and `TakeDamage(amount)` | `Player` and every `Enemy` |
| `IUsable` | Has `TryUse(player, out message)` | `Consumable` (Food, Potion) |

**Why interfaces?** `CombatService` can attack anything that is `IAttackable` without caring whether it is an enemy or a player.

**In one line:** the shared vocabulary of the game.

---

## 2. Enemies.cs: the enemies

### What it does
A parent class `Enemy` holds everything common. Four small child classes set their own numbers.

### Parent class `Enemy` (abstract)
| Part | Meaning |
|---|---|
| `abstract` | You cannot write `new Enemy()`; you create a `Frog`, `Snake` and so on |
| `Name, MaxHealth, AttackDamage, CoinReward, XpReward` | Read-only values set in the constructor |
| `Health { get; private set; }` | Only the enemy itself can change it, through `TakeDamage` |
| `IsDefeated => Health == 0` | A calculated yes/no |
| `TakeDamage(amount)` | Lowers health but never below 0, and ignores negative damage |
| `virtual Attack(random)` | Returns three things: physical damage, poison damage and a message |

### The four enemies
| Enemy | Health | Damage | Coins | XP | Special attack |
|---|---|---|---|---|---|
| Frog | 20 | 5 | 3 | 10 | Normal attack |
| Snake | 40 | 10 | 6 | 20 | 30% chance of 5 extra **poison** damage |
| Tiger | 70 | 20 | 12 | 35 | "Powerful strike" message |
| Temple Guardian | 100 | 15 | 30 | 60 | "Stone fist" message |

The Snake's `Attack` uses the random source: `random.Next(1, 101) <= 30` means 30 out of 100.

### OOP ideas used
- **Abstraction:** `abstract class Enemy`.
- **Inheritance:** `class Frog : Enemy`.
- **Encapsulation:** `private set` on `Health`.
- **Polymorphism:** `virtual` in the parent and `override` in Snake, Tiger and Guardian.

### Why it matters for the database
`QuestHubDbContext.Seed` creates these four classes and copies their numbers into the `Enemies` table. The numbers are written only once, in this file.

**In one line:** one parent holds the shared logic, and each enemy sets its own stats and attack.

---

## 3. History.cs: what happened

### What it does
Defines the shape of one history entry.

| Part | Meaning |
|---|---|
| `EventType` | Exploration, Combat, QuestCompleted, Purchase, ItemUse, LevelUp, Victory, Defeat |
| `BattleResult` | Won, Lost, Escaped |
| `AdventureRecord` | One event: id, time, type, location, enemy name, quest id, **coins change**, damage received, battle result, description |

`CoinsChange` is **positive** for coins gained and **negative** for coins that left your purse. That is how analytics work out "earned" and "spent".

`string?` and `BattleResult?` with a question mark mean "can be empty".

**In one line:** the diary entry that is saved to `AdventureEvents`.

---

## 4. Inventory.cs: the bag and the equipment slots

### `InventoryEntry`
One row in the bag: an `Id` (slot number), the `Item` and the `Quantity`.
`internal set` means only code inside the Core project can change the quantity.

### `Inventory`
| Member | What it does |
|---|---|
| `entries` | The private list of rows |
| `nextId` | The next slot number. Numbers are **never reused**, even after an item is used up |
| `Entries`, `TotalQuantity` | Read-only views |
| `Add(item, quantity)` | If you already have the item, it adds to the same row. Otherwise it makes a new row. Quantity must be above 0 |
| `Owns(item)` | Do you have it? |
| `Remove(item)` | Takes one. When the quantity reaches 0 the row disappears |
| `Search(text)` | If the text is a number, finds by slot id; otherwise finds names containing the text |
| `Restore(saved, savedNextId)` | Used when loading a game from MySQL |

This matches the database rule: **one row per player and item** (`PlayerInventory` primary key is `PlayerId + ItemId`).

### `Equipment`
Two slots: one `Weapon`, one `Armor`.
- `Equip(item)` works only if you **own** the item. A new item replaces the old one in the same slot.
- Equipping does not use up the item; it stays in your bag.
- `UnequipWeapon()` and `UnequipArmor()` empty a slot.

**In one line:** the bag keeps one row per item, and equipment picks which weapon and armor you use.

---

## 5. Items.cs: all the things you can own

### Class tree
```
Item (abstract)
 ├─ Consumable : IUsable      Food, Healing Potion
 ├─ KeyItem                   Temple Key
 ├─ EquipmentItem (abstract)
 │    ├─ Weapon               Warrior Sword, Ranger Bow
 │    └─ Armor                Basic Armor, Advanced Armor
 └─ Shield                    Treasure Shield
```

### `Item`
Every item has an `Id` (fixed number), `Name`, `Category` and `BasePrice`.

### `Consumable.TryUse`
1. If health is already full, it refuses ("Your health is already full") and **changes nothing**.
2. A **Healer** gets +5 extra from a potion (`IsPotion`).
3. Calls `player.Heal(...)`.

### The catalogue
| Id | Item | Price | Effect | Sold in the Village? |
|---|---|---|---|---|
| 1 | Food | 2 | Heals 3 | Yes (menu 1) |
| 2 | Healing Potion | 5 | Heals 10 | Yes (2) |
| 3 | Temple Key | 0 | Opens the Locked Gate | No |
| 4 | Basic Armor | 12 | Defence 3 | Yes (3) |
| 5 | Advanced Armor | 25 | Defence 6 | Yes (4) |
| 6 | Warrior Sword | 18 | Attack +15 | Yes (5) |
| 7 | Ranger Bow | 16 | Attack +10 | Yes (6) |
| 8 | Treasure Shield | 12 | Blocks one whole attack, then is used up | Yes (7) |

`ItemCatalogue` also has:
- `All`: every item (used to seed the database).
- `Find(name)`: finds an item ignoring upper/lower case; returns `null` if unknown.
- `Get(name)`: like `Find` but throws an error if unknown (used when loading saved games).
- `ForSale`: a **dictionary** from menu number to item, so the shop menu and the shop rules use the same list.

The **Treasure Shield** (Id 8) is the "unseen change request" from the boot camp PDF. It is a `Shield` class, one catalogue line, and one rule in `Player.ReceiveAttack`.

**In one line:** one place that defines every item, its price and what it does.

---

## 6. Player.cs: the hero

### What it holds
| Property | Meaning |
|---|---|
| `Name`, `Type` | Fixed after creation |
| `Health`, `MaxHealth`, `Coins`, `Xp` | Can only be changed through methods (`private set`) |
| `Level => 1 + Xp / 100` | Calculated: every 100 XP is a new level |
| `Inventory`, `Equipment`, `Journal` | **Composition**: the player *has* these objects |
| `AttackPower` | 10 + weapon bonus |

### The constructor
Rejects a blank name, an unknown character type, non-positive health and negative coins. Start values: 100 health, 10 coins.

### Methods
| Method | What it does |
|---|---|
| `Restore(...)` | Sets saved values; throws if the saved data is impossible |
| `TakeDamage`, `Heal` | Health stays between 0 and MaxHealth |
| `ReceiveAttack(physical, poison)` | See below |
| `EarnCoins`, `SpendCoins` | `SpendCoins` returns `false` and changes nothing if you cannot afford it |
| `EarnExplorationCoins` | Ranger gets 10% more |
| `GainXp` | Adds XP. For each new level: MaxHealth +10 and heal 10. Returns how many levels you gained |
| `UseItem(item)` | Checks you own it, that it is `IUsable`, calls `TryUse`, then removes one |

### `ReceiveAttack` step by step
1. Reduction = armor defence + 5 if you are a Warrior. It applies to **physical** damage only.
2. Total = (physical − reduction, at least 0) + poison (poison ignores armor).
3. If total is above 0 and you own a **Treasure Shield**: remove the shield and take **0** damage.
4. Otherwise lower your health and return the damage actually taken.

**In one line:** the player protects its own numbers, and all changes go through checked methods.

---

## 7. Quests.cs: quests and the journal

### `Quest`
| Part | Meaning |
|---|---|
| `Id`, `Title`, `Description`, `Reward` | Definition |
| `Prerequisites` | Quest ids that must be completed first |
| `DaysAllowed` | Days to finish, or `null` for no deadline |
| `Status`, `StartDate`, `CompletionDate`, `Deadline`, `RewardEarned` | Progress (private set) |

| Method | What it does |
|---|---|
| `Start(today)` | Allowed from NotStarted or Failed (so a failed quest can restart). Sets the deadline |
| `CheckExpiry(today)` | If InProgress and today is after the deadline, becomes Failed |
| `Complete(today)` | Checks expiry first, then marks Completed and stores the reward. Returns `false` if it cannot |
| `Restore(...)` | Used when loading |

### `QuestJournal`: the four quests
| Id | Title | Reward | Needs first | Deadline |
|---|---|---|---|---|
| Q1 | Find the Clue | 10 coins, 20 XP | nothing | none |
| Q2 | Obtain Temple Key | 15 coins, 30 XP | Q1 | none |
| Q3 | Defeat the Tiger | 20 coins, 40 XP | Q1 | 3 days |
| Q4 | Enter the Lost Temple | 50 coins, 0 XP | Q1, Q2, Q3 | none |

### The three "facts"
`ClueFound`, `TigerDefeatedOn`, `GuardianDefeated` record what the player has **done**. A quest can be claimed when its fact is true. This is what lets the API show a "can complete" flag and lets the player claim later.

### `Describe(quest)`
Text for the journal: Locked / Available / In Progress / Completed / Failed.

**In one line:** the quest rules (prerequisites, deadlines, one reward) live here.

---

## 8. Persistence/GameState.cs: the snapshot and the store contract

Folder: `Core/Persistence`.

### `GameSnapshot`
A plain data record holding **everything needed to continue a game**: stats, level, status, clock (`GameStartDate`, `DaysPassed`), turns, riddle numbers, gate state, equipped weapon and armor names, the inventory list, the quest list, visited locations, and history.
- `required` means it must be set when you create one.
- `init` means set once, then read-only.
- `EventCount` = history rows already in MySQL. `NewEvents` = history rows made since the last save. Only the new ones are written, so history is never duplicated.
- `Version` = a counter that goes up on every save (see "concurrency" in `03_Data_MySQL.md`).

### Small records
`ItemState(Slot, Item, Quantity)` and `QuestState(QuestId, Status, StartDate, CompletionDate, Deadline)`.

### `GameStatus`
Active, Won, Defeated.

### `IGameStore`: the contract with the database
| Method | Purpose |
|---|---|
| `FindIdAsync(name)` | Find a player id by name |
| `LoadAsync(id)` | Load a snapshot |
| `CreateAsync(snapshot)` | Insert a new player, returns the id |
| `SaveAsync(snapshot)` | Save all changes together, returns the new version |
| `HistoryAsync(id)` | Whole history (for analytics and export) |
| `RecentHistoryAsync(id, take)` | Only the newest rows |

`Core` only knows this interface. `Data/EfGameStore.cs` is the real MySQL version. That is why the unit tests do not need a database.

### Two exceptions
- `DuplicatePlayerException`: that name is already taken. The API answers **409**.
- `SaveConflictException`: someone else saved newer progress. The API answers **409**.

**In one line:** the snapshot is the photo of a game, and `IGameStore` is how the game asks for it to be saved or loaded.
