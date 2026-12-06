# Capstone demonstration

Rehearse once before showing it. All commands run in `QuestHub/Stage4`.

## Before you start
```
Get-Service MySQL84              # should say Running
dotnet build QuestHub.slnx
```

## The journey
| # | Show | How | Say |
|---|---|---|---|
| 1 | Create Arya | `dotnet run --project Console`, name `Arya`, Warrior | "The player is saved as soon as she is created." |
| 2 | Explore | `1` or `2` | "The result and a history record are saved together." |
| 3 | Complete a quest | `7`, answer the riddle | "Q1 pays once; a claims table prevents a second payment." |
| 4 | Buy an item | `3`, buy Food (you need 5 coins to enter) | "Coins, bag and history are one transaction." |
| 5 | Persistence | `5` (note values), `11`, `y`, run again, name `Arya`, `5` | "Same values, loaded from MySQL." |
| 6 | Use the API | `dotnet run --project Api`, open `/swagger` | Get player, inventory, quests, history, analytics |
| 7 | Four cases | `requests.http` calls marked 1 to 4 | 201, 400, 404, 409 |
| 8 | Tests | `dotnet test QuestHub.slnx` | "Unit tests for rules, integration tests for HTTP and database." |
| 9 | Secrets | `git grep -i "password="` and `dotnet user-secrets list --project Data` | "No password is committed; connection strings live in user secrets outside the repository." |

For step 9 the search should only find setup code and examples without a real password.

### Show a failed transaction
```
dotnet test IntegrationTests --filter RolledBack
./sql/run.ps1 01_schema.sql
./sql/run.ps1 02_crud.sql
./sql/run.ps1 04_transactions.sql
```

### Look inside the database
```
dotnet user-secrets list --project Data     # find the password inside ConnectionStrings:QuestHub (do not show it)
& "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -uquesthub_app -p questhub
```
Type the `questhub_app` password from the `ConnectionStrings:QuestHub` secret (do not show it on screen). Then:
```
SELECT Id, Name, Coins, Health, Level FROM Players;
SELECT * FROM PlayerInventory;
SELECT Sequence, EventType, CoinsChange, Description FROM AdventureEvents ORDER BY Id DESC LIMIT 10;
```

## The unseen change request
1. **Clarify** with questions: how much, how often, what happens at the limit, does it persist, API too?
2. **Find** the affected parts (table below).
3. **Branch:** `git switch -c feature/short-name`
4. **Test first**, change `Core`, then data and API if needed.
5. `dotnet test QuestHub.slnx`, then show it working.

| Request type | Core | Data | API | Tests |
|---|---|---|---|---|
| New item | `Items.cs` catalogue and effect | migration (seeds the item) | usually none | unit and integration |
| Quest prerequisite | `Quests.cs` | migration | 409 case | unit |
| Discount rule | `ShopService.cs` | none | receipt values | boundaries |
| Daily limit | `ExplorationService` or `GameSession` | new column, migration | 409 case | unit and restart |

The Treasure Shield is already implemented as a worked example. Follow it: `Items.cs`, `Player.ReceiveAttack`,
`CombatService.EnemyAttack`, migration `AddTreasureShield`, `SessionAndShieldTests.cs`.

## Git workflow to show
Run from the repository root. Do new work on a branch, then merge it:
```
git switch -c feature/spec-review
git status                      # check that .env is NOT listed
git add -A
git commit -m "Close gaps found in the specification review"
git switch main
git merge --no-ff feature/spec-review -m "Merge specification review fixes"
git log --graph --oneline       # shows the branch and the merge
```
For a pull request instead of a local merge: `git push -u origin feature/spec-review`, then open it on GitHub.

## Likely questions
| Question | Short answer |
|---|---|
| Why is `Core` separate? | The console and API share the rules, and they can be tested without a database. |
| How is a half purchase prevented? | One transaction; no commit means rollback. |
| How is a double reward prevented? | The rule checks status, and the claims table's primary key enforces it. |
| What if two programs save at once? | The version check rejects the older copy with a conflict. |
| Why DTOs? | Clients see and send only what is intended. |
| Why two database accounts? | The running game cannot drop or alter tables. |
