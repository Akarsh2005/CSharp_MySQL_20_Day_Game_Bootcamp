# Console: the game you play

Folder: `Console`.
This is the menu game. It only handles **typing and printing**. The rules are in `Core`, and saving is in `Data`.

Run it: `dotnet run --project Console`

| File | Job |
|---|---|
| `QuestHub.Console.csproj` | Project file |
| `Program.cs` | Starting point |
| `Game.cs` | The main menu loop and the load/save flow |
| `UI/Screens.cs` | Input helpers, fight screen, inventory, shop and journal screens |
| `UI/AnalyticsScreen.cs` | Analytics menu and report export screen |

---

## 1. QuestHub.Console.csproj
- `OutputType Exe`: it is a program you can run (the API is a web project; Core and Data are libraries).
- `RootNamespace QuestHub`: all classes share the `QuestHub` name root.
- `UserSecretsId`: the same secret store as the API, so the console and the API see the same database.
- References `Core` and `Data`.

---

## 2. Program.cs: the starting point

| Step | Code idea | Meaning |
|---|---|---|
| 1 | `args[0]` is a number? | `dotnet run --project Console -- 7` uses seed 7, so the random numbers repeat. Used to make the guides repeatable |
| 2 | `QuestHubSettings.ConnectionString()` | Reads the secret. If it is missing, prints the message and returns 1 (an error exit code) |
| 3 | `await using var db = new QuestHubDbContext(...)` | Opens the database connection object; `await using` closes it when the program ends |
| 4 | `new Game(new EfGameStore(db, new NoCheckpoint()), seed).RunAsync()` | Builds the game with the real MySQL store and runs it |

This is also where the **real** `EfGameStore` is chosen. `Game` itself only knows `IGameStore`.

---

## 3. Game.cs: the main loop

### Fields
| Field | Meaning |
|---|---|
| `store` | The `IGameStore` (MySQL) |
| `random` | The random source (seeded or not) |
| `log` | `FileDiagnosticLog("logs/questhub.log")` |
| `combat` | The fight screen |
| `session` | The current `GameSession` |
| `location` | Where the last action happened (needed for history and reports) |
| `playing` | The loop runs while this is `true` |

### `RunAsync`: what happens
1. Prints the title.
2. `LoadOrCreateAsync()`. If the database cannot be reached, it logs the details, prints "Cannot reach the database. Is MySQL running?" and returns `1`.
3. `ShowStatus()`.
4. Loop while `playing`:
   - Print the 11-option menu and read a choice.
   - `HandleAsync(choice)` then `AfterActionAsync()`.
   - `catch GameRuleException`: print the message (a normal rule refusal).
   - `catch Exception`: **last line of defence**. Log it, print a short message, and `ReloadAsync()` to go back to the last saved game.
5. On exit prints "Your progress is saved."

### `LoadOrCreateAsync`: the persistence step
1. Ask the name. It must be 1 to 50 characters.
2. `store.FindIdAsync(name)`:
   - **Found:** `GameSession.Restore(await store.LoadAsync(id))` → "Welcome back, Arya! (player id N)". If the adventure is finished it says so.
   - **Not found:** choose Warrior, Ranger or Healer → `GameSession.CreateNew` → `store.CreateAsync(snapshot)` → `MarkSaved(newId, 1)` → "Saved as player id N."

This is the "load existing player state when the game starts" requirement.

### `SaveAsync`
`store.SaveAsync(session.Snapshot())` then `session.MarkSaved(id, newVersion)`. Everything changed since the last save goes into **one transaction**.

### `ReloadAsync`
After an unexpected error it loads the last saved snapshot again, so a half-finished action cannot corrupt the game. If even that fails, it says the database is not available and stops.

### `HandleAsync`: the menu switch
| Choice | What it calls |
|---|---|
| 1, 2 | `Explore(Location.Forest / Cave)` |
| 3 | `ShopScreen.ShowAsync` |
| 4 | `InventoryScreen.ShowAsync` |
| 5 | `ShowStatus()` |
| 6 | `JournalScreen.ShowAsync` |
| 7 | `ExploreRuins()` |
| 8 | `EnterGate()` |
| 9 | Analytics screen |
| 10 | Export screen |
| 11 | Asks "Are you sure?" and ends the loop on `y` |

### `ReportsAsync`
Loads the **whole history from MySQL** (`store.HistoryAsync`) and builds the analytics and export screens from it. Reports therefore include earlier play sessions.

### `Explore(place)` (Forest and Cave)
1. `BeginExploration` rolls the number and prints the messages.
2. If the number is a multiple of 25, asks for a bonus guess.
3. `CompleteExploration` records history and may return an enemy.
4. If there is an enemy, `combat.Fight(...)` then `session.FinishBattle(...)`.
5. Prints health and coins.

### `ExploreRuins`
Asks the riddle (`A x B`) and shows the result and any quest messages.

### `EnterGate`
Uses `session.OpenGate()`:
- `Locked`: explains how to get the key.
- `Sealed`: says to finish Q1 to Q3.
- `GuardianWaiting`: fight the Temple Guardian. On victory, "Press Enter to claim the treasure" and `DefeatGuardian()` wins the game.

### `AfterActionAsync`: runs after every menu choice
1. `session.AfterAction(location)`: defeat check, quest updates, progress records, stage-complete message.
2. `SaveAsync()`: saves to MySQL.
3. If you just **died or won**, offers to export a report and ends the game loop.

### `ShowStatus`
Prints the status block: name, class, level, XP out of 100, health, coins, weapon, armor, inventory quantity, unlocked and visited locations, turns.

**In one line:** `Game.cs` coordinates the menu, calls Core for rules and Data for saving.

---

## 4. UI/Screens.cs

### `Input` (static helpers)
| Method | What it does |
|---|---|
| `Text(prompt)` | Reads a line. If input ends (`null`), exits the program quietly |
| `Number(prompt, min, max)` | Keeps asking until it gets a whole number in range |
| `Confirm(prompt)` | True only for `y` |
| `Show(messages)` | Prints a list of lines |

### `CombatScreen.Fight(session, enemy, location)`
Turn-based fight loop while the player is alive:
- **1 Attack:** `PlayerAttack`, prints damage and the enemy's health. If defeated, `Finish` pays the reward, prints "+coins, +XP", and "Level up!" if it happened.
- **2 Use Item:** shows usable items and uses the chosen one. If nothing is used, **no turn is lost**.
- **3 Escape:** `TryEscape()` (70%). On failure "You could not escape!".
- Then the enemy attacks back, and the damage taken is added up.

### `InventoryScreen`
| Option | What it does |
|---|---|
| 1 Search | By name or slot id |
| 2 Use item | `session.UseItem`, then saves |
| 3 Equip | `session.Equip`, then saves |
| 4 / 5 Unequip | Empties a slot, then saves |
| 6 Return | Leaves |

`Pick` finds exactly one matching item or explains why not. The table print shows `(equipped)`.
**Every change calls `save()`**, which is the `SaveAsync` method passed in, so it is stored in MySQL straight away.

### `ShopScreen`
1. `EnterVillage()` takes the 5 coin entry fee. Not enough coins → message and return. Otherwise **save**.
2. `PickMarket()` once per visit: the price multiplier is fixed for the visit.
3. Prints the items with their prices (menu 1 to 7 and "8. Return").
4. You choose an item and quantity (1 to 99). `session.Buy(...)`:
   - success: **save** (coins, items and the history record go in one transaction), then prints the receipt;
   - failure: "You cannot afford that."

### `JournalScreen`
Each time through the loop (if the game is not finished): `quests.Update(player)`, `Recorder.SyncProgress`, then **save**.
Then prints every quest: status, description, reward, start, completion and deadline dates, and what was earned.
Options: **1** start or restart "Defeat the Tiger"; **2** "Advance one day (demo)" for showing deadlines; **3** return.
A finished adventure shows a read-only journal.

---

## 5. UI/AnalyticsScreen.cs

### `AnalyticsScreen.ShowAsync` (menu 9)
| Option | Shows |
|---|---|
| 1 | Recent events |
| 2 | Enemy statistics (wins, losses, escapes, average damage, totals) |
| 3 | Quest rewards (ranked) and the total |
| 4 | Locations ranked by coins earned |
| 5 | Exports the reports to CSV |
| 6 | Filters: completed quests, battles won, lost, a location, big earnings, short summary |
| 7 | Group summaries by event type, location, enemy and quest status |
| 8 | Quest history report (the `GroupJoin`) |
| 9 | The deferred execution demo |
| 0 | Return |

These all call `AnalyticsService` methods and only format the output.

### `ExportScreen` (menu 10)
- `ShowAsync`: 1 export history and report, 2 read a history file, 3 read a report file, 4 return.
- `ExportAllAsync(player, folder)` writes `adventure-history.csv` and `adventure-report.csv` using `ReportFormatter` and `FileService`.
- Failures print a friendly message; details go to `logs/questhub.log`.

**In one line:** the screens only show data and collect input; the maths is in `AnalyticsService`.
