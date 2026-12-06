# Stage 4 Code Guide: Start Here

This guide explains every file in `QuestHub/Stage4` in simple English.
Open this file in VS Code and press `Ctrl+Shift+V` to see it nicely formatted.

## What is Stage 4?
Stage 1 to 3 were a console game that forgot everything when you closed it.
Stage 4 adds three big things:

| New thing | What it means | Where it lives |
|---|---|---|
| **MySQL saving** | The game keeps players, items, quests and history in a database | `Data` folder |
| **REST API** | Other programs can use the game through web addresses (URLs) | `Api` folder |
| **Tests** | Automatic checks that the game and API still work | `Tests`, `IntegrationTests` |

The game rules from Stage 3 are the same. They now live in `Core`, and both the console game and the API share them.

## The 6 projects (folders) and who uses whom

```
Console  ----->  Core  <-----  Data  <-----  Console, Api
Api      ----->  Core
Tests    ----->  Core
IntegrationTests -> Api
```

| Folder | In one line | Knows about the database? |
|---|---|---|
| `Core` | All game rules: player, items, quests, combat, shop | No |
| `Data` | Saves and loads a game in MySQL using EF Core | Yes |
| `Console` | The menu game you play in the terminal | Through `Data` |
| `Api` | The web API (Swagger page) | Through `Data` |
| `Tests` | Unit tests of the rules (no database) | No |
| `IntegrationTests` | Tests that call the real API and a real MySQL | Yes |

**Why is Core separate?** The same rules must work in the console and in the API. If the rules lived in the console project, the API would need its own copy, and the two could disagree. Because `Core` knows nothing about databases or screens, you can also test it quickly.

## The most important idea: the snapshot
The rules (Core) work on C# objects such as `Player`. The database works on tables. They never talk directly.
In between is a plain data class called **`GameSnapshot`** (a "photo" of the whole game).

```
SAVE:   GameSession --Snapshot()--> GameSnapshot --EfGameStore--> MySQL tables
LOAD:   MySQL tables --EfGameStore--> GameSnapshot --GameSession.Restore()--> GameSession
```

Because of this, `Core` has no database code, and `Data` has no game rules.

## What happens when you buy Food in the console game
1. You type `3` in the menu. `Game.cs` calls `ShopScreen.ShowAsync`.
2. `GameSession.EnterVillage()` takes the 5 coin entry fee and writes a history record **in memory**.
3. The shop saves: `Game.SaveAsync()` calls `session.Snapshot()` and then `EfGameStore.SaveAsync()`.
4. `EfGameStore` opens **one transaction**, copies the snapshot values into table rows, saves, adds the new history rows, saves again, and commits.
5. You pick Food and quantity 2. `GameSession.Buy()` checks `ShopService.TryBuy` (can you afford it?), changes coins and inventory, and records a "Purchase" event.
6. The shop saves again the same way.
7. In MySQL you can now see the new coins in `Players`, `PlayerInventory` rows, and `AdventureEvents` rows.

## Suggested reading order
1. `01_Core_Models.md` the game objects
2. `02_Core_Services.md` the game rules and `GameSession`
3. `03_Data_MySQL.md` the database layer
4. `04_Api.md` the web API
5. `05_Console.md` the menu game
6. `06_Tests.md` the tests
7. `07_SQL_and_Config.md` SQL scripts, setup and settings files

## Words used in this guide
| Word | Simple meaning |
|---|---|
| Class | A blueprint for an object, such as `Player` |
| Interface | A list of methods a class promises to have, such as `IUsable` |
| Abstract class | A parent class you cannot create directly, such as `Enemy` |
| Record | A small read-only data class, compared by value |
| Enum | A fixed list of named choices, such as `Location` |
| LINQ | C# code for filtering, grouping and totalling lists |
| async / await | Wait for slow work (database, files) without freezing |
| Entity | A class that matches one database table |
| DbContext | The EF Core object that talks to the database |
| Migration | A recorded step that creates or changes tables |
| Transaction | Several database changes that all happen or none happen |
| DTO | A class that holds exactly the data sent to or from the API |
| Dependency injection (DI) | ASP.NET creates the objects a class needs and hands them over |
| Primary key (PK) | The column(s) that identify a row uniquely |
| Foreign key (FK) | A column that points to a row in another table |
