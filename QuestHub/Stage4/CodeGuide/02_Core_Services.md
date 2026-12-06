# Core / Services: the game rules

Folder: `Core/Services`.
Models are the *things*. Services are the *actions and rules*: exploring, fighting, shopping, completing quests.
They never print to the screen and never touch the database.

---

## 1. Abstractions.cs: random numbers, time and combat contract

### Why it exists
Random numbers and the date make tests hard ("it passed today but failed tomorrow"). So the game asks for them through interfaces, and tests can replace them with fixed values.

| Type | What it does |
|---|---|
| `IRandomSource` / `RandomSource` | `Next(min, max)` gives a random number. `RandomSource(seed)` repeats the same numbers for the same seed (that is why `dotnet run --project Console -- 7` is repeatable) |
| `IClock` / `GameClock` | The game's own calendar |
| `ICombatService` | The list of fight actions (implemented by `CombatService`) |

### `GameClock`
- `Today = start date + extra days`.
- `AdvanceDay()` adds one day. The quest journal has a demo option for this, so you can show a quest **deadline** failing without waiting 3 real days.
- It is saved as `GameStartDate` and `DaysPassed`, so a restart keeps the same game date.

**In one line:** the doors through which the game gets randomness and time, so tests can control both.

---

## 2. AdventureHistory.cs: the diary

### `AdventureHistory`
Keeps the list of `AdventureRecord` objects made in this session.
- `Add(...)` creates a record numbered `Count + 1` and adds it.
- `Count` = records already saved earlier (`alreadySaved`) + records in memory. This keeps numbering continuous after a restart.
- `After(sequence)` returns the records newer than the last saved one. These are the `NewEvents` that get written to MySQL.
- A second constructor takes a list of saved records, to build a read-only view for analytics.

### `AdventureRecorder`
Turns game results into history records. One method per kind of event:
`Exploration`, `Battle`, `Purchase`, `ItemUse`, `End`.

`SyncProgress(player, location)` is the clever one. It checks whether any quest has become Completed or the level has gone up **and has not been recorded yet**. It then adds one `QuestCompleted` or `LevelUp` record each, once. It uses a `HashSet` of recorded quest ids and a `recordedLevel` number to avoid duplicates. When a game is loaded, the second constructor tells it which quests and level are already recorded.

**In one line:** the one place that writes the adventure diary.

---

## 3. AnalyticsService.cs: the reports (Week 3 LINQ)

### What it does
Only LINQ queries over the history. No printing.

| Group | Methods | LINQ used |
|---|---|---|
| Filter and project | `CompletedQuests`, `Battles(result)`, `EventsAt(location)`, `EarningsOver(amount)`, `Summaries` | `Where`, `Select` |
| Sort and rank | `Recent`, `QuestsByReward`, `LocationsByCoinsEarned` | `OrderByDescending`, `ThenBy`, `Take` |
| Group and total | `EnemiesByVictories`, `ByEventType`, `ByLocation`, `Overall`, `ByQuestStatus`, `TotalQuestRewards` | `GroupBy`, `Count`, `Sum`, `Average` |
| Join | `QuestReport` | `GroupJoin`, so quests with no completion record still appear |
| Deferred execution | `DeferredDemo` | Shows `IEnumerable` against `ToList()` |

### How the totals are worked out (`Totals`)
| Number | Rule |
|---|---|
| Earned | Sum of positive `CoinsChange` |
| Spent | Sum of negative `CoinsChange` on **Purchase** events (shown positive) |
| Lost | Sum of negative `CoinsChange` on other events (for example the Forest penalty) |
| Damage | Sum of `DamageReceived` |
| Wins, Losses | Count of battles with that result |
| Average damage per battle | `Average` of `DamageReceived`, or 0 if there were no battles |

### `DeferredDemo`
```
damage = [5, 20]
deferred = damage.Where(d => d >= 10)   // only a recipe, not run yet
materialised = deferred.ToList()        // runs NOW: [20]
damage.Add(30)
deferred.Count() -> 2    (it runs again and sees 20 and 30)
materialised.Count -> 1  (an old copy)
```

The small records at the top (`EnemyStats`, `GroupStats`, ...) are just the result shapes.
In Stage 4 the same service also feeds the **API** `analytics` endpoint, using history loaded from MySQL.

**In one line:** all report maths in one testable class.

---

## 4. CombatService.cs: one fight engine

| Method | What it does |
|---|---|
| `PlayerAttack(player, enemy)` | Hits the enemy for `player.AttackPower`. Returns damage dealt and whether the enemy is defeated |
| `EnemyAttack(enemy, player)` | The enemy attacks. Calls `player.ReceiveAttack`. If the player had a Treasure Shield and took 0, it adds "Your Treasure Shield absorbs the blow." |
| `TryEscape()` | 70% chance (`random.Next(1,101) <= 70`) |
| `Finish(player, enemy, damage)` | Decides the outcome: Victory (enemy defeated, reward paid), Defeat (player at 0 health), otherwise Escaped |
| `AwardVictory` | Pays coins and XP **once**. A `HashSet<Enemy> rewarded` stops a second payment for the same enemy |

`IAttackable target = enemy;` shows that the enemy is used through the interface.

**In one line:** the same fight rules for every enemy, with no screen code.

---

## 5. ExplorationService.cs: exploring the world

### State
- `visited` and `unlocked`: two `HashSet<Location>` (a place can only be in the set once). At the start Forest, Cave, Village and AncientRuins are unlocked.
- `Turns`: how many Forest/Cave explorations you did.
- `GateOpen`: true once `LostTemple` is unlocked.

### `Explore(player, location, number)`: Forest and Cave only
| Place | You win when the number is | Reward |
|---|---|---|
| Forest | odd | 5 coins |
| Cave | even | 10 coins |

- **Win:** coins are added (Ranger gets 10% more). In the Cave, if the key quest is in progress, you may also find the Temple Key.
- **Lose:** you lose up to 5 coins plus a random penalty message. If the number is a multiple of 3 you also take 10 damage.

### Other methods
| Method | What it does |
|---|---|
| `Roll()` | Random 1 to 100 |
| `IsBonusNumber(n)` | True for 25, 50, 75, 100 |
| `ResolveBonus(player, number, guess)` | If your guess is within 10 of the number: +20 coins |
| `RollEncounter()` | 40% chance of an enemy: Frog, Snake or Tiger |
| `RuinsLoot` | A prize for solving a riddle: key, Healing Potion or 5 coins |
| `GiveKey` | Gives the Temple Key unless you already have it or the gate is open |
| `TryOpenGate` | Uses up the key and unlocks `LockedGate` and `LostTemple` for good |
| `CanEnterTemple` | Gate open **and** Q1, Q2 and Q3 completed |
| `Restore(...)` | Reloads visited places, gate state and turns |

**In one line:** the world map rules for the Forest, Cave, riddle loot and the gate.

---

## 6. RuinsService.cs: the Ancient Ruins riddle

- `RuinsChallenge(A, B)`: two numbers from 2 to 9. The answer is `A * B`.
- `Solve(player, challenge, answer)`:
  1. **Wrong answer:** a trap hits you for 10 damage.
  2. **First correct answer ever** (clue quest not done): sets `ClueFound = true`. In the console (auto-claim) it also completes quest Q1. In the API you claim it yourself.
  3. **Later correct answers:** a loot reward, but only **3 per game day**. It remembers the day (`rewardDay`) and the count (`rewardsToday`), and these are saved to MySQL.

**In one line:** the riddle plus the daily reward limit.

---

## 7. ShopService.cs: the Village shop

| Part | Meaning |
|---|---|
| `EntryFee = 5` | You pay 5 coins to enter |
| `TryEnter` | Spends the entry fee, or returns `false` |
| `PickMarket` | Random: normal, 10% discount, or 10% more expensive |
| `Price(item, market)` | `BasePrice × multiplier`, rounded to 2 decimals |
| `TryBuy(...)` | Works out the total; refuses quantity 0 or less, items that are not for sale, and not enough coins. Otherwise spends the coins and adds the items |

**In one line:** buying rules in one place, used by both the console and the API.

---

## 8. QuestService.cs: completing quests

| Part | Meaning |
|---|---|
| `AutoClaim` | `true` in the console: the reward is paid as soon as the quest condition is met. `false` in the API: the player must call the "complete" endpoint |
| `ConditionMet(player, questId, gateOpen)` | The quest-specific check: Q1 = clue found; Q2 = gate open or key owned; Q3 = tiger defeated on a day inside the quest window; Q4 = guardian defeated |
| `Start` | Starts a quest if its prerequisites are done |
| `TryComplete` | Completes the quest **once**, pays coins and XP, and may report a level-up |
| `Update(player)` | Fails expired quests, starts Q2 when Q1 is done, and (auto-claim only) completes Q2 if you own the key |
| `EnemyDefeated` | Defeating a **Tiger in the Forest** starts Q3 if needed and records the date |

The "pay once" rule is: `Quest.Complete` only works from `InProgress`. After that the status is `Completed` and a second call returns `false`. The database adds a second safety net (see `QuestRewardClaims`).

**In one line:** the one place that decides if a quest is finished and pays its reward.

---

## 9. Files.cs: reports, logs and file handling (Week 3)

| Class | What it does |
|---|---|
| `ExportResult`, `LoadResult` | Small result records (success, path, message) |
| `IDiagnosticLog` / `FileDiagnosticLog` | Writes the full exception (type, message, stack trace) to `logs/questhub.log`. The player only sees a short message |
| `ReportFormatter` | Builds CSV text: `History(...)` and `Summary(...)`. `Escape` handles commas and quotes. `TryParse` reads one line back. `Split` splits a line while respecting quotes |
| `FileService` | The only class that touches files |

### `FileService`
- `ExportAsync`: creates the folder, then writes with `await using`, which **closes the file even if writing fails**. Errors such as a bad path are logged and returned as a friendly "Export failed" message instead of crashing.
- `ReadAsync`: reads a file; reports "That file does not exist" for a missing one.
- `LoadHistoryAsync`: checks the header, reads each line, **skips and logs bad lines**, and says how many it loaded and skipped.

**In one line:** safe, async CSV export and import with logging.

---

## 10. GameSession.cs: the heart of Stage 4

### Why it exists
Before Stage 4, the console menu code called many services in a certain order. The API needs exactly the same order. So `GameSession` **wraps one player's whole game** and offers one method per action. **The console and the API both call these methods**, so each rule exists only once. This also meets the PDF requirement: "avoid duplicating business rules between the console game and the API."

### What it owns
`Player`, `Clock`, `Quests`, `Exploration`, `Ruins`, `Shop`, `Combat`, `History`, `Recorder`, plus `Status`, `PlayerId`, `Version`, `MapAnnounced` and the pending riddle (`PendingRiddle`).

### Creating, restoring and saving
| Method | What it does |
|---|---|
| `CreateNew(name, type, random, today, autoClaim)` | A fresh game; starts Q1 |
| `Restore(snapshot, random, autoClaim)` | Rebuilds every object from a `GameSnapshot` (player values, inventory, equipment, quests, facts, clock, visited places, riddle) |
| `Snapshot()` | Builds the `GameSnapshot` of the current state, including `NewEvents` |
| `MarkSaved(id, version)` | Called after a successful save: remembers the new version and how many events are now saved |
| `EnsureActive()` | Throws `GameRuleException` if the adventurer is Defeated or the adventure is Won |

### Actions
| Method | What it does |
|---|---|
| `BeginExploration` / `CompleteExploration` | Forest and Cave in two steps: roll and result, then bonus guess and a possible enemy |
| `NewRiddle` / `AnswerRiddle` | Ruins. Asking again keeps the **same** riddle (`??=`) |
| `EnterVillage`, `Buy`, `UseItem`, `Equip` | Shop and bag, each recording history |
| `OpenGate` | Returns a `GateResult`: `Locked` (no key), `Sealed` (open but quests missing), or `GuardianWaiting` (with a Temple Guardian) |
| `FinishBattle`, `DefeatGuardian` | Record a battle, update quests, and win the game |
| `AutoFight` | Used **only by the API**, where nobody chooses each turn (see below) |
| `CompleteQuest(questId)` | Used by the API claim endpoint. Checks in order: not already done, prerequisites met, condition met, then pays |
| `AfterAction(location)` | Runs after every action: defeat check, quest updates, history sync, and the "50 coins: Stage 1 complete" message |

### `GameRuleException`
Thrown when a request breaks a rule. The API turns it into **409 Conflict**; the console prints its message.

### `AutoFight` (API only)
Loops up to 100 turns: if health is 30 or less and you own a usable item, it uses it; else (not against the Guardian) it may try to escape; otherwise it attacks. Each turn the enemy attacks back. Every step is added to a `log` list that goes into the API response.

**In one line:** one class that runs a whole player's game for both the console and the API.

---

## Quick map: which service for which button
| In the game | Services involved |
|---|---|
| 1 / 2 Explore | `GameSession.BeginExploration` → `ExplorationService.Explore` → `CompleteExploration` → `CombatService` |
| 3 Village | `GameSession.EnterVillage/Buy` → `ShopService` |
| 6 Journal | `QuestService.Update` |
| 7 Ruins | `GameSession.NewRiddle/AnswerRiddle` → `RuinsService` |
| 8 Gate | `GameSession.OpenGate` → `ExplorationService.TryOpenGate` |
| 9 / 10 Analytics, export | `AnalyticsService`, `ReportFormatter`, `FileService` |
