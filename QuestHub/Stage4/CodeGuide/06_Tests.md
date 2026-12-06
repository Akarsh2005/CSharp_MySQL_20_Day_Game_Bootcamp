# Tests: proving the game still works

Two test projects, both using **xUnit**.

| Project | Count | Needs MySQL? | What it checks |
|---|---|---|---|
| `Tests` (unit tests) | 47 | No | The game rules in `Core` |
| `IntegrationTests` | 21 | Yes | Real HTTP calls to the API and a real MySQL database |

Run both: `dotnet test QuestHub.slnx` (stop the game and the API first).

## Arrange, Act, Assert (AAA)
Every test is written in three steps. You will see these comments in the code.
```
// Arrange   set up the situation
// Act       do the thing being tested
// Assert    check the result
```

## xUnit words
| Word | Meaning |
|---|---|
| `[Fact]` | One test |
| `[Theory]` with `[InlineData(...)]` | The same test run with several sets of values |
| `Assert.Equal(expected, actual)` | Fails if they differ |
| `Assert.Throws<T>(...)` | Passes only if that exception is thrown |
| `IClassFixture<ApiFactory>` | Create one `ApiFactory` and share it with all tests in the class |

---

# Part A: Unit tests (`Tests` folder)

## TestDoubles.cs: stand-ins for random, time and logs
| Class | Replaces | What it does |
|---|---|---|
| `FixedRandom(value)` | `IRandomSource` | Always returns `value` (kept inside the allowed range with `Math.Clamp`). Makes "random" events predictable |
| `FixedClock` | `IClock` | A fixed date: 23 October 2026 |
| `MemoryLog` | `IDiagnosticLog` | Keeps log entries in a list so tests can check them |
| `TempFolder` | the file system | Makes a temporary folder and **deletes it after the test** |

This is why Core uses interfaces for randomness, time and logging.

## PlayerInventoryTests.cs
| Test | What it proves |
|---|---|
| Heal does not exceed maximum health | `Heal` stops at MaxHealth |
| TakeDamage stops at zero | Health never goes negative |
| SpendCoins cannot go negative | Returns false, coins unchanged |
| Constructor rejects blank name | Blank, space-only names are refused (Theory) |
| UseItem fails when not owned | Cannot use what you do not have |
| UseItem reduces quantity | Using Food removes one |
| Healer gets +5 from a potion | Class ability |
| Warrior takes less physical damage | Class ability |
| Ranger earns 10% more exploring | Class ability |
| Equip replaces item in the same slot | One weapon, one armor |
| Item ids are never reused | Slot numbers keep counting up |

## CombatQuestTests.cs
| Test | What it proves |
|---|---|
| Defeating an enemy awards coins and XP | Reward paid |
| Losing a battle records a Lost outcome | Defeat is recorded |
| Quest cannot complete before prerequisites | Q4 before Q1 to Q3 fails |
| Quest reward cannot be claimed twice | Second `TryComplete` returns false |
| Quest fails after the deadline and can restart | Advance the clock past the deadline |
| Experience levels up and raises max health | 100 XP = level 2, MaxHealth +10 |
| `SyncProgress` records each quest and level once | No duplicate history |
| Ruins limit rewards to three per day | The fourth correct answer gives nothing |
| Ruins wrong answer costs health | Trap damage 10 |
| Temple Key opens the gate and is consumed | `TryOpenGate` |
| Shop applies festival price and rejects unaffordable | Price maths and `SpendCoins` |

## AnalyticsTests.cs (the LINQ report)
Filters return the right events, sorting gives the right order, grouping gives the right counts and totals, the join includes incomplete quests, quest-status groups and rewards are correct, the deferred query sees later changes while the list copy does not, and an **empty history** gives zero totals (no crash).

## FileTests.cs (Week 3 file handling)
Exports create the folder and expected content, **export then load keeps commas and quotes**, malformed lines are skipped and logged, a missing file reports failure, invalid paths fail **without throwing**, exporting to a folder fails cleanly, the file is released even if writing fails, the log records the operation, message and stack trace, and the summary contains quest, combat and reward numbers. It uses `TempFolder` and implements `IDisposable` so each test cleans up.

## SessionAndShieldTests.cs (Stage 4)
| Test | What it proves |
|---|---|
| Snapshot then Restore keeps the whole game | Coins, XP, equipped weapon, quest, clock and visited places survive a save/load round trip |
| Claim mode pays only when claimed, and only once | `autoClaim: false`: 10 coins before, 20 after; a second claim throws `GameRuleException` |
| Claiming before the condition is met is rejected | Cannot claim Q1 without solving the riddle |
| A defeated adventurer cannot act | Status becomes Defeated; exploring throws |
| Shield is bought through the shop for 12 coins | The change request: price and inventory |
| Shield stops exactly one attack and is consumed | First attack (physical 20, poison 5) does 0; the next does 20 |
| Shield is honoured by `CombatService` | Tiger attack does 0 damage and the text mentions the shield |

---

# Part B: Integration tests (`IntegrationTests` folder)

These start the **real API in memory** and a **real MySQL database**, then send real HTTP requests. Nothing important is faked, so they test actual persistence.

## ApiFactory.cs: the test setup

| Piece | What it does |
|---|---|
| `ChosenRandom` | A random source whose value the test sets (for example 41 = odd, 42 = even, 7 = a Tiger appears) |
| `SwitchableCheckpoint` | The `ISaveCheckpoint` hook. When `Fail = true` it throws an error **between the two database writes** |
| `ApiFactory : WebApplicationFactory<Program>` | Starts the API inside the test process |
| Constructor | Reads the `QuestHubTest` secret and changes the database name to `questhub_test_<random>`, so it is **never your real database** |
| `InitializeAsync` | `MigrateAsync()` builds the tables in the new database. This also proves the migrations work on an empty database |
| `DisposeAsync` | `EnsureDeletedAsync()` drops the temporary database |
| `ConfigureWebHost` | Sets the environment to "Testing", gives the API the test connection string, and swaps in `ChosenRandom` and `SwitchableCheckpoint` |

The PDF says: "Use an isolated test database... Do not run destructive tests against the developer's normal database." This does that.

## ApiTests.cs
Helper methods build requests (create a player, explore, solve the riddle, claim a quest). Then:

| Test | What it proves |
|---|---|
| Create player, then retrieve | 201 with a `Location` header; the database row has 100 health, 10 coins and 4 quest rows |
| Buying the same item twice keeps one row | Quantities add up (3 Food), only one `PlayerInventory` row, item name is case-insensitive |
| Exploring persists coins, location and history | Odd number in the Forest: +5 coins, a `PlayerLocations` row, one history event |
| History with `take` returns only the newest, in order | `take=2` gives events 2 and 3 |
| Completing a quest pays once, second claim is 409 | Coins stay 20; only one `QuestRewardClaims` row |
| Invalid requests return 400 (7 cases) | Blank name, unknown character, **extra field `coins`**, quantity 0, missing quantity, Village, unknown location |
| Missing resources return 404 | Unknown player, history of an unknown player, unknown quest Q9, unknown item |
| Rule conflicts return 409 and change nothing | Ineligible quest, too expensive, not for sale, locked gate, duplicate name. Coins still 10 and history empty (the entry fee was **not** kept) |
| **Purchase failing halfway is rolled back** | With `Fail = true` the API returns 500, the error text does **not** contain "secret-internal-detail", and the database has no coins change, no inventory, no event |
| **Quest completion failing halfway is rolled back, then can be retried** | No reward claim saved; trying again succeeds with 200 |
| Database constraints reject negative coins and a second claim | A raw `UPDATE ... Coins = -1` fails; a duplicate `QuestRewardClaims` row throws `DbUpdateException` |
| An out-of-date copy cannot overwrite newer progress | Saving an old snapshot throws `SaveConflictException` |
| A console-style session survives a restart | Plays through `GameSession` and `EfGameStore`, builds a **new** context (like restarting), and checks coins 9, XP 20, 3 Food, Q1 done, Q2 in progress, 1 day passed, Ruins visited |
| Treasure Shield is bought, stored and consumed by one attack | Buy via the API, see 1 in the bag, a Tiger attacks, the message says the shield absorbed it, the bag is empty |
| Full journey wins the treasure | Q1, Q2, buy and equip gear, Tiger, Q3, Locked Gate victory, Q4. All 4 quests Completed, 2 battles won, 2 `CombatHistory` rows, and exploring afterwards gives 409 |

### How a "failing halfway" test works
1. The API saves in two steps: step 1 writes coins, items and quests; step 2 writes history.
2. `SwitchableCheckpoint` throws an exception **between** them.
3. Because both steps are in **one transaction**, MySQL rolls step 1 back too.
4. The test then reads the database directly and checks nothing was kept.

This is the PDF requirement: "demonstrate what happens when a transaction fails partway through."

---

## Running only some tests
```
dotnet test Tests                                      # unit tests only
dotnet test IntegrationTests                           # integration tests only
dotnet test IntegrationTests --filter RolledBack       # tests with that name part
```
