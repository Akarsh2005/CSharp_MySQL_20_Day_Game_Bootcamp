# Data: saving the game in MySQL with EF Core

Folder: `Data`.
This is the only project that knows about MySQL. It uses **EF Core** (Entity Framework Core), which translates C# objects into table rows.

Files:
| File | Job |
|---|---|
| `QuestHub.Data.csproj` | Project file: packages and references |
| `Entities.cs` | One C# class per table |
| `QuestHubDbContext.cs` | Describes the tables, keys, rules and seed data |
| `EfGameStore.cs` | Saves and loads a `GameSnapshot` |
| `Setup.cs` | Finds the connection string and builds options |
| `Migrations/` | Recorded steps that create and change the tables |

---

## 1. QuestHub.Data.csproj

| Line | Meaning |
|---|---|
| `TargetFramework net10.0` | Built for .NET 10 |
| `Nullable enable` | The compiler warns about possible empty values |
| `UserSecretsId` | The name of the secret store where connection strings are kept (outside the project folder) |
| `MySql.EntityFrameworkCore` | Oracle's EF Core provider for MySQL |
| `Microsoft.EntityFrameworkCore.Design` | Needed by the `dotnet ef` tool to create migrations |
| `...UserSecrets`, `...EnvironmentVariables` | Let the code read secrets and environment variables |
| `ProjectReference Core` | `Data` uses the `Core` types, not the other way round |

---

## 2. Entities.cs: one class per table

Entities are **not** the same as the Core models.
`Player` (Core) has behaviour and protects its numbers. `PlayerEntity` (Data) is only a bag of columns. Keeping them apart means the web API never shows database classes.

| Entity | Table | Notes |
|---|---|---|
| `PlayerEntity` | Players | All player columns, the `Version` counter, and `LastPlayedUtc` (added by the 2nd migration) |
| `ItemEntity` | Items | Item definitions |
| `PlayerInventoryEntity` | PlayerInventory | Which items a player owns and how many |
| `QuestEntity` | Quests | Quest definitions |
| `QuestPrerequisiteEntity` | QuestPrerequisites | Which quest needs which |
| `PlayerQuestEntity` | PlayerQuests | A player's progress on each quest |
| `QuestRewardClaimEntity` | QuestRewardClaims | One row per paid reward |
| `PlayerLocationEntity` | PlayerLocations | Places a player visited |
| `AdventureEventEntity` | AdventureEvents | The history |
| `EnemyEntity` | Enemies | Enemy definitions |
| `CombatHistoryEntity` | CombatHistory | One row per battle |

### Navigation properties
Lines such as `public List<PlayerInventoryEntity> Inventory { get; set; }` tell EF "a player has many inventory rows". EF can then load a player together with its rows using `Include`.

### Types
- `int?`, `DateOnly?`: the column can be empty (NULL).
- `long Id` in events: a bigger number, because history grows large.

---

## 3. QuestHubDbContext.cs: the design of the database

`DbContext` is the main EF Core object. Think of it as "one conversation with the database".

### `DbSet<...>` properties
Each one is a table you can query, for example `db.Players`.

### `ConfigureConventions`: rules for every column of a type
| Rule | Why |
|---|---|
| Enums are stored as **text**, max length 20 | Readable data: `Warrior`, not `0` |
| `decimal` columns are `DECIMAL(10,2)` | Money must not be stored as floating point |
| `DateOnly` is stored as a `date` column through `DateOnlyAsDate` | The MySQL provider cannot read a `DATE` straight into `DateOnly`, so the converter does it (a bug we met and fixed) |

### `OnModelCreating`: table by table
| Table | Key | Rules and links |
|---|---|---|
| **Players** | `Id` | `Name` unique, 1 to 50 chars. CHECK: health between 0 and max, coins ≥ 0, xp ≥ 0, level ≥ 1. `Version` is a **concurrency token**. Weapon and armor point to Items (Restrict) |
| **Items** | `Id` | `Name` unique. CHECK: price ≥ 0 |
| **PlayerInventory** | (PlayerId, ItemId) | CHECK: quantity > 0. Delete player: **Cascade**. Delete an item in use: **Restrict** |
| **Quests** | `Id` (text) | `Title` unique. CHECK: rewards ≥ 0 |
| **QuestPrerequisites** | (QuestId, RequiredQuestId) | Both columns point to Quests |
| **PlayerQuests** | (PlayerId, QuestId) | Index on (PlayerId, Status). CHECK: completion date is not before the start date |
| **QuestRewardClaims** | (PlayerId, QuestId) | The primary key makes a **second claim impossible** |
| **PlayerLocations** | (PlayerId, Location) | One row per visited place |
| **AdventureEvents** | `Id` | **Unique** (PlayerId, Sequence). Index on (PlayerId, EventType) for reports |
| **Enemies** | `Id` | `Name` unique. CHECK: health > 0, damage ≥ 0 |
| **CombatHistory** | `Id` | Points to a player, an enemy and an adventure event. Index on (PlayerId, EnemyId) |

### Delete behaviours
| Setting | Meaning | Where |
|---|---|---|
| **Cascade** | Deleting the parent deletes its child rows | Delete a player and all their inventory, quests, events and battles go too |
| **Restrict** | The delete is refused while rows still point to it | You cannot delete an item or quest that is in use |

### Concurrency token (`Version`)
`e.Property(p => p.Version).IsConcurrencyToken()` makes EF add `WHERE Version = <old value>` to every update. If someone else saved first, zero rows are updated and EF throws `DbUpdateConcurrencyException`. The store turns that into `SaveConflictException`, so an out-of-date copy can never overwrite newer progress.

### `Seed`
`HasData(...)` inserts the fixed reference rows. They are built **from the Core classes**:
- Items from `ItemCatalogue.All`
- Quests and prerequisites from `QuestJournal`
- Enemies from `new Frog()`, `new Snake()`, `new Tiger()`, `new TempleGuardian()`

So a price or reward is written in one place only.

**In one line:** this file is the database design written in C#.

---

## 4. EfGameStore.cs: saving and loading

It implements `IGameStore` from Core.

### Two small helpers
- `ISaveCheckpoint.AfterFirstWriteAsync()`: a "hook" between two database writes. In the real game it does nothing (`NoCheckpoint`). The integration tests plug in a version that throws an error, to prove that a save which fails halfway is rolled back.
- `IsDuplicateKey`: checks for MySQL error number **1062** (duplicate entry).

### `FindIdAsync(name)`
`db.Players.Where(Name == name).Select(Id)`: asks for just the id, not the whole row.

### `LoadAsync(id)`
- `AsNoTracking()`: read-only, so EF does not watch the objects (faster).
- `AsSplitQuery()` and `Include(...)`: loads the player with weapon, armor, inventory (and each item), quests and locations in several simple queries.
- `CountAsync` counts history rows without loading them.
- Builds and returns a `GameSnapshot`. **History is not loaded here**, to avoid loading unnecessary data.

### `CreateAsync(snapshot)`
1. Begin a **transaction**.
2. Create the player row and save (MySQL gives it an `Id`).
3. Add inventory, quests, reward claims, locations and save.
4. Run the checkpoint hook.
5. Add history rows and save.
6. **Commit**. A duplicate name becomes `DuplicatePlayerException`.

### `SaveAsync(snapshot)`: the important one
1. Begin a transaction.
2. Load the player and children. If the player is missing, or `player.Version != snapshot.Version`, throw `SaveConflictException`.
3. `CopyValues`: copy every field from the snapshot onto the row. Set `Version = old + 1`.
4. `SynchroniseAsync`: make the child rows match the game (see below).
5. `SaveChanges` (**step 1**: coins, items, quests).
6. Checkpoint hook.
7. `AddEventsAsync` then `SaveChanges` (**step 2**: history).
8. **Commit**: both steps happen, or neither.
If anything throws before the commit, the open transaction is disposed and MySQL **rolls everything back**.

### `SynchroniseAsync`
| Part | What it does |
|---|---|
| Inventory | Removes rows for items no longer owned, adds new rows, updates quantity and slot |
| Quests | Creates or updates one row per quest, and sets `RewardClaimed` for completed quests |
| Reward claims | For each completed quest that has no claim yet, inserts one `QuestRewardClaims` row. Loaded claims prevent duplicates |
| Locations | Adds newly visited places |

### `AddEventsAsync`
Writes each new `AdventureRecord` as an `AdventureEvents` row. For **combat** events it also writes a `CombatHistory` row linked to the enemy and the event, with the XP reward when the battle was won.

### History reads
- `HistoryAsync`: everything, ordered by sequence.
- `RecentHistoryAsync(take)`: the newest rows only; it reverses them so they are oldest-first.
- Both use `Select(...)` to build `AdventureRecord` directly. That is a **projection**: only the needed columns leave the database.

### `finally { db.ChangeTracker.Clear(); }`
Forgets the loaded objects after each operation so the next one starts clean.

**In one line:** the one class that turns a snapshot into table rows, safely, in a transaction.

---

## 5. Setup.cs: where the connection string comes from

### `QuestHubSettings.ConnectionString(name)`
Reads `ConnectionStrings:<name>` from **user secrets** (on your computer) or **environment variables**. It is never written in a source file. If it is missing, it throws a clear message that points to the README.

### `Options(connectionString)`
Builds `DbContextOptions` with `UseMySQL(...)`.

### `DesignTimeFactory`
Used only by the `dotnet ef` command. It uses the **owner** connection (`QuestHubOwner`), because creating tables needs more rights than the game account has. Without a secret, it falls back to a harmless `server=127.0.0.1;port=3306;database=questhub` (no password).

### The four secrets
| Key | Account | Used by |
|---|---|---|
| `QuestHub` | `questhub_app` (read and change rows only) | Console and API |
| `QuestHubOwner` | `questhub_owner` (may change tables) | `dotnet ef`, migrations |
| `QuestHubTest` | `questhub_owner` | Integration tests (creates throw-away databases) |
| `QuestHubLessons` | `questhub_owner` | Week 4 lesson programs |

This is **least privilege**: the running game cannot drop a table.

---

## 6. Migrations

A migration is a C# file with two methods: `Up` (apply the change) and `Down` (undo it). EF records which ones have run in a table called `__EFMigrationsHistory`.

| File | What it does |
|---|---|
| `20261204033801_InitialCreate.cs` | `Up` creates all 11 tables with their keys, indexes and CHECK rules, then inserts the seed rows (7 items, 4 quests, prerequisites, 4 enemies). `Down` drops them |
| `20261204034046_AddTreasureShield.cs` | `Up` adds the column `LastPlayedUtc` to Players and inserts item 8, the Treasure Shield. `Down` removes both |
| `*.Designer.cs` | Auto-generated description of the model at that moment. **Do not edit** |
| `QuestHubDbContextModelSnapshot.cs` | Auto-generated picture of the *current* model. EF compares your code against it to work out the next migration. **Do not edit** |

### Why two migrations?
The boot camp PDF asks for an **initial migration** and then **a schema change with a second migration**. The second one is the Treasure Shield change request.

### Commands
```
dotnet ef migrations add SomeName --project Data     # make a new migration from code changes
dotnet ef database update --project Data             # apply pending migrations to MySQL
```

**How migrations keep code and database aligned:** you change the C# model, EF compares it with the snapshot, writes a migration, and `database update` runs it on MySQL, so the tables always match the code.
