# C# + MySQL Boot Camp: Weeks 1 to 4

## Week 4 at a glance
| Folder or file | Contents |
|---|---|
| `Week4/Day1` to `Day5` | Lesson PDF and C# program for Days 16 to 20 |
| `QuestHub/Stage4` | The game saved in MySQL, plus a REST API and tests |
| `QuestHub/Stage4/README.md` | Setup, layout, database, chosen rules |
| `QuestHub/Stage4/CAPSTONE.md` | Demonstration script |

Run `./setup.ps1` in `QuestHub/Stage4` once (it needs the MySQL 8.4 service running and asks for the root password). Lessons 1, 2 and 4 need it too.

## Week 3 at a glance
| Folder or file | Contents |
|---|---|
| `Week3/Day1` to `Day5` | Lesson PDF and C# program for each day |
| `QuestHub/Stage3` | Stage 2 plus history, analytics, logging and file export |
| `QuestHub/Stage3.Tests` | xUnit tests |
| `DEBUGGING.md` | Stack trace walkthrough |

```
dotnet run --project QuestHub/Stage3
dotnet test QuestHub/Stage3.Tests
```
The game writes reports to `reports/` and diagnostics to `logs/questhub.log`, both under the folder you run it from.

| Week 3 topic | Where to show it (in `QuestHub/Stage3`) |
|---|---|
| History component | `Models/History.cs`, `Services/AdventureHistory.cs` |
| LINQ, GroupJoin, deferred execution | `Services/AnalyticsService.cs` (menu 9) |
| Exceptions and logging | `Services/Files.cs`, `Game.cs` |
| `using`, `async`/`await`, CSV | `Services/Files.cs` (menu 10) |
| Testable design | `Services/` has no console code; see `Stage3.Tests` |

| Question | Rule used in Week 3 |
|---|---|
| Export option | Analytics menu 5, as listed (the spec's example shows 4) |
| Extra analytics options | 6 to 9, with 0 to return |
| Coins spent or lost | Spent: purchases and entry fees. Lost: penalties |
| Quest ranking | Coins first, then XP |
| Enemy ranking | Your wins against each enemy type |
| Escapes | Recorded as a battle, neither won nor lost; included in average damage |
| Ruins rewards | Limited to 3 per game day in Stage 3 only |
| History after restart | Only in exported files; "read" shows the last 10 records and does not reload the game |

## Setup
Install the .NET 10 SDK, then open a new terminal:

```
winget install --id Microsoft.DotNet.SDK.10 -e --source winget
dotnet --version
```

## Layout
| Folder | Contents |
|---|---|
| `Week1/Day1` to `Day5` | Lesson PDF and a small C# program for each day |
| `Week2/Day1` to `Day5` | The same for Week 2 |
| `QuestHub/Stage1` | Week 1 game: The Treasure Hunt (single console app) |
| `QuestHub/Stage2` | Week 2 game: The Lost Temple (Stage 1 features plus Week 2) |
| `tools` | Rebuilds the PDFs: `python tools/make_pdfs.py` (needs `reportlab`) |

## Run
```
dotnet run --project Week1/Day1
dotnet run --project QuestHub/Stage1
dotnet run --project QuestHub/Stage2
dotnet run --project QuestHub/Stage2 -- --check    # rule checks
dotnet run --project QuestHub/Stage2 -- 7          # repeatable random numbers
```

## Rules chosen where the specification is silent
Confirm these with your trainer.

| Topic | Rule used |
|---|---|
| Injury while exploring | A parity mismatch on a multiple of 3 costs 10 health |
| Penalty with under 5 coins | Coins stop at 0 |
| Bonus number | The normal gain or loss applies, then the bonus pouch |
| Unique locations in Stage 1 | Forest and Cave only, matching the spec's example session |
| 50 coins from Stage 2 on | Shows "STAGE 1 COMPLETE" and the game continues. It is won by defeating the Temple Guardian |
| Starting coins in Stage 2 | 10, as in Week 1 (the Week 2 example shows 15) |
| Player attack | 10, plus 15 for the Warrior Sword or 10 for the Ranger Bow. Any class may use either |
| Armor | Basic blocks 3, Advanced blocks 6. Poison ignores armor and the Warrior ability |
| Shop prices | Basic Armor 12, Advanced Armor 25, Sword 18, Bow 16 |
| Enemy rewards (coins, XP) | Frog 3, 10. Snake 6, 20. Tiger 12, 35. Guardian 30, 60 |
| Snake poison | 30% chance of 5 extra damage |
| Encounters | 40% after exploring the Forest or Cave. Only a Forest Tiger counts for Q3 |
| Escape | 70% success. On failure the enemy attacks |
| Enemy attack | A surviving enemy always attacks |
| Ranger bonus | Parity gains, bonus pouch and Ruins coins, not quest or combat rewards |
| Deadline | Q3 allows 3 days. A late quest is Failed and may be restarted |
| Journal labels | Not Started is shown as Available or Locked, as in the spec's example |
| Temple | Needs the opened gate and quests Q1 to Q3 |

Use "Advance one day" in the quest journal to demonstrate the deadline.

## Why each data structure (Week 1)
| Structure | Use | Reason |
|---|---|---|
| Array | Penalty messages | Fixed set |
| `List<T>` | Inventory | Grows and shrinks |
| `Dictionary<TKey,TValue>` | Shop catalogue | Lookup by key |
| `HashSet<T>` | Visited locations | Ignores duplicates |

## Week 2 topics and where to show them
| Topic | File in `QuestHub/Stage2` |
|---|---|
| Classes, constructors, encapsulation | `Models/Player.cs` |
| Composition | `Models/Player.cs` (inventory, equipment, journal) |
| Interfaces | `Models/Basics.cs`, `Services/Abstractions.cs` |
| Inheritance, polymorphism | `Models/Enemies.cs`, `Models/Items.cs` |
| Enums and records | `Models/Basics.cs` |
| Tuples | `Services/CombatService.cs` |
| Nullable values, dates, validation | `Models/Quests.cs` |
| Responsibility separation, SOLID | `Services/`, `UI/Screens.cs`, `Game.cs`, `Program.cs` |
