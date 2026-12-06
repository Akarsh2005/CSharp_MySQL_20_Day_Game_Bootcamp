# SQL scripts, setup and settings files

The files that are not C# game code: the hand-written SQL (Day 16), the setup script, the tool settings and the documents.

---

# Part A: The SQL practice scripts (`sql` folder)

The game itself builds its tables with EF Core migrations. These scripts are the **same ideas written by hand in SQL**, because the boot camp asks you to demonstrate SQL CRUD, joins and transactions.

They run in a separate practice database `questhub_sql`, so they never touch your game data.

Run them in order (from `QuestHub/Stage4`):
```
./sql/run.ps1 01_schema.sql
./sql/run.ps1 02_crud.sql
./sql/run.ps1 03_joins_and_totals.sql
./sql/run.ps1 04_transactions.sql
```

## run.ps1: the helper that runs a script
| Step | What it does |
|---|---|
| `param($Script)` | The file name you type after the command |
| Finds `mysql.exe` | On the PATH, or in `C:\Program Files\MySQL\MySQL Server *\bin` |
| `dotnet user-secrets list` | Reads the `QuestHubOwner` connection string you stored with `setup.ps1` and picks out the user, server, port and password |
| `$env:MYSQL_PWD = ...` | Gives the password to `mysql.exe` through an environment variable, so it is **not visible in the command line** |
| `mysql ... -e "source <file>" questhub_sql` | Runs the script against the practice database and prints results as tables |
| `finally { Remove-Item Env:MYSQL_PWD }` | Always removes the password from the environment afterwards |

## 01_schema.sql: design the tables
Safe to run again: it first drops the practice tables.

### Rules you can see in it
| SQL | Meaning |
|---|---|
| `INT AUTO_INCREMENT PRIMARY KEY` | MySQL numbers the rows itself; each row is unique |
| `NOT NULL` | The column must have a value |
| `UNIQUE` | No two rows may share the value (player names, item names) |
| `DEFAULT 100` | The value used when you do not give one |
| `CHECK (Coins >= 0)` | MySQL refuses bad values. Also `Health BETWEEN 0 AND MaxHealth`, `Quantity > 0` |
| `FOREIGN KEY ... REFERENCES` | A link to another table's row |
| `ON DELETE CASCADE` | Deleting a player deletes their inventory, quest and history rows |
| `ON DELETE RESTRICT` | Refuses to delete an item or quest that is in use |
| `PRIMARY KEY (PlayerId, ItemId)` | A **composite key**: only one row per player and item, so no duplicate inventory rows |
| `INDEX IX_PlayerQuests_Status (...)` | Makes common searches faster |
| `IsActive BOOLEAN` | Lets you **deactivate** a player instead of deleting |

### Tables created
`Items`, `Players`, `PlayerInventory`, `Quests`, `QuestPrerequisites`, `PlayerQuests`, `AdventureEvents`, `Enemies`, `CombatHistory`: the **8 tables the PDF requires** plus `QuestPrerequisites`.

Then it inserts the reference data (7 items, 4 quests, prerequisites, 4 enemies) and shows the table list.

### Relationships in words
- A **player** has many inventory rows, quest rows, events and battles.
- Each inventory row points to one **item**.
- Each quest row points to one **quest**.
- Each battle points to one **enemy**.

## 02_crud.sql: Create, Read, Update, Delete
| Section | What it shows |
|---|---|
| **CREATE** | Insert players Arya and Bran. `SET @arya = ...` stores Arya's id in a variable. Add Food to the bag. Insert quest and event rows |
| Duplicate protection | Adding the same item again uses `ON DUPLICATE KEY UPDATE Quantity = Quantity + 1`, so the **quantity goes up and no second row** is made |
| **READ** | Profile; inventory joined to item names; the quest journal using a `LEFT JOIN` and `COALESCE(..., 'NotStarted')` so quests with no row still show |
| **UPDATE** | Health and coins, equipped weapon, quest status |
| Reward once | `UPDATE ... WHERE RewardClaimed = FALSE` then `ROW_COUNT()`: **1** the first time, **0** the second time. A second reward is impossible |
| **DELETE / deactivate** | Set `IsActive = FALSE` for Bran, then delete only if inactive (cascade removes his rows) |

## 03_joins_and_totals.sql: JOIN and aggregate
| Query | Idea |
|---|---|
| Players + inventory + items | Three-table `JOIN`, with `BasePrice * Quantity` as the value |
| Players + quests, players + events | More joins |
| Total earned and spent | `SUM(CASE WHEN CoinsChange > 0 ...)` with `GROUP BY` |
| Completed quests per player | `LEFT JOIN` so players with none still appear (count 0) |
| Locations ranked | `GROUP BY`, `HAVING`, `ORDER BY` |
| `EXPLAIN` | Shows whether the index `IX_Events_PlayerType` is used (look at the `key` column) |

## 04_transactions.sql: all or nothing
| Part | What it shows |
|---|---|
| 1. Successful purchase | `START TRANSACTION`, `SELECT ... FOR UPDATE` (lock the balance row), deduct coins, add the item, record the event, `COMMIT`. Coins go from 20 to 15 |
| 2. Failure part way | `START TRANSACTION`, deduct 5, check inside (10), then `ROLLBACK`. Afterwards coins are **15 again** |
| 3. Stored procedure `BuyItem` | `DECLARE EXIT HANDLER FOR SQLEXCEPTION` rolls back automatically when any statement fails. `DELIMITER //` lets the procedure body contain `;` |
| Test calls | `CALL BuyItem(...)` with quantity 1 **commits**. With quantity 99 the `CHECK (Coins >= 0)` fails, so it **rolls back** and no event is left |

This matches the PDF: "The database must not retain a partial purchase."

---

# Part B: setup.ps1: one-time setup

Run from `QuestHub/Stage4`: `./setup.ps1`

| Step | What it does |
|---|---|
| Parameters | `-Port 3306` and `-ServiceName MySQL84` (change them only if your MySQL is different) |
| `Invoke-Step` | Small helper: runs a command and stops if its exit code is not 0 |
| 1. Find `mysql.exe` | PATH, or the newest folder in `C:\Program Files\MySQL` |
| 2. Service check | If the Windows service is not running, it starts it |
| 3. Root password | Takes it from `QUESTHUB_ROOT_PASSWORD` if set, otherwise **asks you (hidden input)**. It is never saved to any file |
| 4. New passwords | Makes two random 24-character passwords for `questhub_app` and `questhub_owner` |
| SQL block | Creates the three databases; creates both users (and `ALTER USER` to reset the password if they exist); grants rights |
| Runs the SQL | Pipes it into `mysql.exe -uroot`. The root password goes through `MYSQL_PWD` and is removed afterwards |
| 5. User secrets | `dotnet user-secrets set ConnectionStrings:QuestHub ...` and the other three keys |
| 6. Tables | `dotnet tool restore`, then `dotnet ef database update --project Data` |

### The two accounts (least privilege)
| Account | Rights | Used for |
|---|---|---|
| `questhub_app` | SELECT, INSERT, UPDATE, DELETE on `questhub` | The game and API at runtime. **Cannot drop or change tables** |
| `questhub_owner` | ALL on `questhub`, `questhub_sql`, `questhub_lessons%`, `questhub_test%` | Migrations, SQL practice, lessons and integration tests |

The wildcard grants (written with escaped underscores) let the tests create and drop `questhub_test_<random>` databases only.

---

# Part C: Settings and tool files

| File | What it is |
|---|---|
| `QuestHub.slnx` | The **solution** file: lists the six projects so `dotnet build QuestHub.slnx` and `dotnet test QuestHub.slnx` can handle them all. The new `.slnx` format is simple XML |
| `dotnet-tools.json` | Records the local tool `dotnet-ef` version 10.0.12, so `dotnet tool restore` installs the right one for migrations |
| `Api/appsettings.json` | API logging levels and allowed hosts (no passwords) |
| `Api/Properties/launchSettings.json` | The API address `http://localhost:5080` and the Swagger page |
| `.gitignore` (repo root) | Tells Git to ignore `bin/`, `obj/`, logs, reports, test results and `.env`. Secrets are outside the repo anyway (user secrets) |
| `requests.http` | Ready-made API calls. In VS Code install the "REST Client" extension, then click "Send Request" above a call. Calls marked 1 to 4 show 201, 400, 404 and 409 |

### User secrets
- Stored outside the project (in your Windows user profile), under the id `questhub-stage4-local`.
- They are **not encrypted**; they only keep passwords out of Git.
- See them with `dotnet user-secrets list --project Data` (careful: this shows passwords).
- In a real deployment you would use environment variables such as `ConnectionStrings__QuestHub`.

---

# Part D: The documents

| File | What it contains |
|---|---|
| `README.md` | Setup, daily commands, project layout, configuration keys, database tables, migrations, transactions, the rules chosen where the PDF is silent |
| `API.md` | Every endpoint with its body, success code and error codes, plus response shapes |
| `CAPSTONE.md` | The demonstration script (9 steps), how to show a failed transaction, how to handle the **unseen change request**, the Git branch and merge commands, and likely questions with short answers |
| `Stage4_Study_Guide.pdf` | A 7-page study guide with real captured API output |
| `CodeGuide/` | This guide |

---

# The Week 4 lesson programs (`Week4` folder, outside Stage4)
Five small programs, one per day (Days 16 to 20), each with a notes PDF:

| Day | Program | Topic |
|---|---|---|
| 1 | `Week4/Day1` | SQL from C# (`MySql.Data`): transactions, rollback |
| 2 | `Week4/Day2` | EF Core: `DbContext`, saving and loading |
| 3 | `Week4/Day3` | A small minimal web API (no database) |
| 4 | `Week4/Day4` | Secure configuration and AAA-style database checks |
| 5 | `Week4/Day5` | A change request (bulk discount) written test-first |

Run one with: `dotnet run --project Week4/Day1/Week4Day1.csproj` from the repository root.
