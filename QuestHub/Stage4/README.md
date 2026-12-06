# QuestHub Week 4: MySQL, EF Core and a REST API

## Setup (once)
1. Install the .NET 10 SDK and **MySQL Community Server 8.4** (the Windows installer; it creates the service
   `MySQL84` and listens on port 3306).
2. In a PowerShell terminal in this folder:
   ```
   ./setup.ps1
   ```
   It asks for the MySQL **root** password (typed hidden, never saved). It then creates the three databases and
   two limited accounts with random passwords, stores the connection strings in .NET user secrets and applies the
   migrations. If your service has another name, use `./setup.ps1 -ServiceName <name>`; for another port, `-Port 3307`.

If PowerShell refuses to run scripts: `powershell -ExecutionPolicy Bypass -File ./setup.ps1`

## Every day
MySQL starts with Windows (service `MySQL84`). If it is stopped, start it in `services.msc`, or in an
administrator terminal: `Start-Service MySQL84`.
```
dotnet run --project Console          # play
dotnet run --project Api              # API with Swagger at http://localhost:5080/swagger
dotnet test QuestHub.slnx             # 47 unit tests and 21 integration tests
```
The console and API use the same database, so a player created in one can be read by the other.
To start again from nothing, as root in a MySQL prompt: `DROP DATABASE questhub; CREATE DATABASE questhub CHARACTER SET utf8mb4;`
then run `./setup.ps1` again.

## Layout
| Folder | Contents | Depends on |
|---|---|---|
| `Core` | Game rules, `GameSession`, the `IGameStore` interface | nothing |
| `Data` | EF Core entities, `DbContext`, migrations, `EfGameStore` | Core |
| `Console` | The playable game | Core, Data |
| `Api` | Controllers, DTOs, application services | Core, Data |
| `Tests` | Unit tests (no database) | Core |
| `IntegrationTests` | Real HTTP calls and a temporary MySQL database | Api |
| `sql` | Hand-written schema and practice queries | |

## Configuration keys
| Key | Used by | Account | Rights |
|---|---|---|---|
| `ConnectionStrings:QuestHub` | Console, API | `questhub_app` | read and change rows only |
| `ConnectionStrings:QuestHubOwner` | `dotnet ef` | `questhub_owner` | may change tables |
| `ConnectionStrings:QuestHubTest` | integration tests | `questhub_owner` | creates `questhub_test_*` databases |
| `ConnectionStrings:QuestHubLessons` | Week4 lessons | `questhub_owner` | lesson databases |

Set one by hand: `dotnet user-secrets set "ConnectionStrings:QuestHub" "server=...;..." --project Data`.
Outside development use environment variables, for example `ConnectionStrings__QuestHub`.
User secrets are not encrypted; they only keep passwords out of the repository.

## Database
| Table | Holds | Key rules |
|---|---|---|
| `Players` | stats, game clock, gate, equipment, version | unique name; CHECK health and coins |
| `Items`, `Quests`, `QuestPrerequisites`, `Enemies` | definitions (seeded from the game classes) | unique names |
| `PlayerInventory` | quantity per item | key (PlayerId, ItemId): no duplicate rows |
| `PlayerQuests` | status and dates | key (PlayerId, QuestId); CHECK dates |
| `QuestRewardClaims` | paid rewards | key (PlayerId, QuestId): no second claim |
| `PlayerLocations` | visited places | one row each |
| `AdventureEvents` | history | unique (PlayerId, Sequence) |
| `CombatHistory` | battles, linked to an event and an enemy | foreign keys |

Deleting a player deletes their rows (cascade). Deleting an item, quest or enemy that is in use is refused (restrict).

**Updates:** keys never change after a row is created (automatic numbers and fixed quest ids), so no
`ON UPDATE` rule is declared. MySQL then refuses a change to a key that other rows still point to.

**Relationships:** a player has many inventory rows, quest rows, locations, events and battles. Each inventory row
points to one item, each quest row to one quest, each battle to one enemy and one event.

### Migrations
`InitialCreate` builds the schema. `AddTreasureShield` adds the `LastPlayedUtc` column and the new item.
```
dotnet ef migrations add SomeName --project Data
dotnet ef database update --project Data
```

### Transactions
Every save is one transaction (`EfGameStore.SaveAsync`): coins, items, quest status, reward claim and history are
committed together or not at all. A `Version` column stops an out-of-date copy overwriting newer progress.
Tests make a save fail half way and check that nothing changed.

## Rules chosen where the specification is silent
Confirm these with your trainer.

| Topic | Rule |
|---|---|
| API encounters | Fought automatically: attack; at 30 health or less use a healing item, else try to escape |
| API purchase | One Village visit: 5 coin entry fee plus the normal price |
| API quest completion | Allowed only when the saved data shows the condition was met. The console pays automatically |
| API exploring | Forest, Cave, AncientRuins (riddle in two calls) and LockedGate (gate and Guardian) |
| Extra endpoint | `PUT /api/players/{id}/equipment`, so weapons and armor can be used through the API |
| Player names | Unique. The console loads the player with the name you type |
| Finished games | Kept and read-only; status, journal and reports can be viewed. Use a new name to play again |
| Treasure Shield | Costs 12, absorbs one whole attack including poison, then is used up |
| Authentication | None. The API is for local practice and must not be exposed to a network |

## Limits
- Quitting in the middle of a fight returns you to the last saved action.
- `Advance one day` is available in the console only.
