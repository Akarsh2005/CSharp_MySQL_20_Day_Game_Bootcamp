# Api: the REST web API

Folder: `Api`.
A **REST API** lets another program (or you, in the Swagger page) use the game with web requests. There is no screen: you send a request and get back JSON text.

Run it: `dotnet run --project Api`, then open http://localhost:5080/swagger.

| File | Job |
|---|---|
| `QuestHub.Api.csproj` | Project file (web project) |
| `Program.cs` | Starts the app, registers services, handles errors |
| `Contracts.cs` | The DTOs: exact shapes of requests and responses |
| `Controllers/PlayersController.cs` | The endpoints (URLs) |
| `Services/GameServices.cs` | The application services that do the work |
| `appsettings.json` | Logging and allowed hosts |
| `Properties/launchSettings.json` | Which address and page to open |

## How a request flows
```
Client (Swagger)
   -> PlayersController     (checks input, picks the service)
   -> Application service   (PlayerService, InventoryService, ...)
   -> GameGateway           (loads and saves)
   -> GameSession (Core)    (the rules)
   -> EfGameStore (Data)    (MySQL)
```
The controller only deals with HTTP. The rules are in Core. The database code is in Data.

---

## 1. QuestHub.Api.csproj
| Line | Meaning |
|---|---|
| `Sdk="Microsoft.NET.Sdk.Web"` | A web project (includes ASP.NET Core) |
| `Swashbuckle.AspNetCore` | Builds the **Swagger** page automatically |
| `UserSecretsId` | Same secret store as the console, so both use the same database |
| `ProjectReference Core, Data` | Uses the rules and the database layer |

---

## 2. Program.cs: starting the API

Read it top to bottom:

| Part | What it does |
|---|---|
| `WebApplication.CreateBuilder` | Starts building the app |
| `AddDbContext<QuestHubDbContext>` | Registers the database object. Reads the `QuestHub` connection string (secret) and calls `UseMySQL` |
| `AddScoped<IGameStore, EfGameStore>()` | "When someone asks for `IGameStore`, give them `EfGameStore`." **Scoped** = one new object per web request |
| `AddSingleton<ISaveCheckpoint, NoCheckpoint>()` | The test hook; does nothing in real use |
| `AddScoped<IRandomSource>` | Real random numbers |
| `AddScoped<GameGateway>`, `PlayerService`, ... | The application services |
| `AddControllers().AddJsonOptions(...)` | Enums travel as words (`"Warrior"`). `allowIntegerValues: false` rejects numbers. `UnmappedMemberHandling.Disallow` rejects unknown fields, so a client cannot send `"coins": 9999`. Internal type names are hidden from error messages |
| `AddProblemDetails`, `AddExceptionHandler<ApiExceptionHandler>` | Standard error responses and one place for error handling |
| `AddSwaggerGen` | Swagger |
| `app.UseExceptionHandler()` | Sends exceptions to `ApiExceptionHandler` |
| `app.UseSwagger()` | Only when the environment is Development |
| `app.MapControllers()` | Connects URLs to controller methods |
| `app.Run()` | Starts listening |

### `ApiExceptionHandler`
The **single place** that turns exceptions into HTTP status codes:

| Exception | Status | Meaning |
|---|---|---|
| `GameNotFoundException` | **404** | Player, item or quest does not exist |
| `GameRuleException`, `DuplicatePlayerException`, `SaveConflictException` | **409** | A game rule or save conflict |
| anything else | **500** | Message is only "An unexpected error happened." The real error goes to the log, never to the client |

### `public partial class Program;`
Lets the integration tests start this application in memory.

### Dependency injection (DI) in one minute
Classes such as `GameGateway(IGameStore store, IRandomSource random, ...)` just **ask** for what they need in the constructor. ASP.NET builds them and passes the right objects. This is why tests can swap in fake versions.

---

## 3. Contracts.cs: DTOs

A **DTO** (data transfer object) is a class made only to carry data in or out of the API. The API never returns database entities.

### Request DTOs (what a client may send)
| DTO | Fields | Validation rules |
|---|---|---|
| `CreatePlayerRequest` | `Name`, `CharacterType` | Both required. Name 1 to 50 characters |
| `BuyItemRequest` | `ItemName`, `Quantity` | Both required. Quantity 1 to 99. Name max 50 |
| `EquipRequest` | `ItemName` | Required |
| `ExploreRequest` | `Location`, optional `BonusGuess` (1 to 100), optional `Answer` (0 to 1000) | Location required |

Rules such as `[Required]` and `[Range(1, 99)]` are checked **before** any game code runs. A failure returns **400 Bad Request** automatically.
There is **no field** for coins, health, XP or quest status, so a client cannot cheat.

### Response DTOs (what comes back)
`PlayerResponse`, `InventoryItemResponse`, `PurchaseResponse`, `RiddleResponse`, `ExploreResponse`, `QuestResponse` (with `CanComplete`), `QuestCompletedResponse`, `HistoryResponse`, `EnemyStatsResponse`, `LocationEarningsResponse`, `AnalyticsResponse`.

`record` is used because a response is just read-only data.

---

## 4. Controllers/PlayersController.cs: the endpoints

| Attribute | Meaning |
|---|---|
| `[ApiController]` | Turns on automatic validation and 400 responses |
| `[Route("api/players")]` | The base address |
| `[Produces("application/json")]` | Responses are JSON |
| `[ProducesResponseType(...)]` | Documents the possible status codes in Swagger |
| `[FromServices]` | DI gives the method the service it needs |

### The endpoints
| Method and URL | Method name | Service | Success |
|---|---|---|---|
| `POST /api/players` | `Create` | `PlayerService` | **201 Created** plus a `Location` header |
| `GET /api/players/{id}` | `Get` | `PlayerService` | 200 |
| `GET /api/players/{id}/inventory` | `Inventory` | `InventoryService` | 200 |
| `POST /api/players/{id}/inventory` | `Buy` | `InventoryService` | 200 receipt |
| `PUT /api/players/{id}/equipment` | `Equip` | `InventoryService` | 200 (extra endpoint of mine) |
| `POST /api/players/{id}/explore` | `Explore` | `ExplorationAppService` | 200 |
| `GET /api/players/{id}/quests` | `Quests` | `QuestAppService` | 200 |
| `POST /api/players/{id}/quests/{questId}/complete` | `Complete` | `QuestAppService` | 200 |
| `GET /api/players/{id}/history?take=50` | `History` | `ReportingService` | 200 (take is 1 to 500) |
| `GET /api/players/{id}/analytics` | `Analytics` | `ReportingService` | 200 |

Details:
- `{id:int}` means the id must be a whole number.
- `CancellationToken token` lets the work stop if the client disconnects.
- `CreatedAtAction(nameof(Get), ...)` builds the 201 response with the address of the new player.
- `Explore` rejects `Village` and `LostTemple` with a **400** validation error; players use `LockedGate` to reach the Temple.

**Controllers stay thin on purpose:** they pass the request on and return the result.

---

## 5. Services/GameServices.cs: the application services

### `GameNotFoundException`
A small exception class that becomes **404**.

### `GameGateway`: load, save, describe
| Method | What it does |
|---|---|
| `LoadAsync(id)` | `store.LoadAsync` → if null, throw `GameNotFoundException` (404) → `GameSession.Restore(..., autoClaim: false)` |
| `SaveAsync(session, location, messages)` | Runs `session.AfterAction`, then `store.SaveAsync(session.Snapshot())`, then `MarkSaved`, and logs the new version |
| `Describe(session)` | Turns a session into a `PlayerResponse` |

`autoClaim: false` means API players **claim** quest rewards with the complete endpoint.

### `PlayerService`
- `CreateAsync`: `GameSession.CreateNew`, `store.CreateAsync` (a duplicate name becomes 409), then returns the player.
- `GetAsync`: load and describe.

### `InventoryService`
- `BuyAsync`:
  1. Load the session. Find the item (404 if unknown). Refuse items not for sale (409).
  2. `EnterVillage()` pays the 5 coin fee (409 if you cannot).
  3. `Buy(...)` at normal prices (409 if you cannot afford the item).
  4. **One** `SaveAsync`: fee, price, items and history are stored in one transaction. Nothing is saved before this line, so a failure leaves the database unchanged.
- `EquipAsync`: equips an owned weapon or armor.
- `GetAsync`: lists the bag with an `equipped` flag.

### `ExplorationAppService.ExploreAsync`
A `switch` on the location:
| Location | Behaviour |
|---|---|
| Forest, Cave | `BeginExploration`, then `CompleteExploration` (optional `bonusGuess`), then an automatic fight if an enemy appears |
| AncientRuins **without** `answer` | Returns a riddle (`RiddleResponse`). The riddle is **saved**, so the next call can answer it |
| AncientRuins **with** `answer` | Checks the answer |
| LockedGate | `EnterGate`: locked → 409; opened but sealed → message or 409; guardian waiting → automatic fight and possibly a win |

The Fight helper uses `AutoFight` (the API has no turn-by-turn choices) and `FinishBattle`.

### `QuestAppService`
- `GetJournalAsync`: lists quests. `CanComplete` is true only when the quest is in progress, prerequisites are done, and the condition is met. A GET does not save.
- `CompleteAsync`: finds the quest id (404 if unknown), runs `session.CompleteQuest` (409 if ineligible or already claimed), and saves the quest, reward and history **together**.

### `ReportingService`
- `HistoryAsync`: 404 if no such player, then the newest `take` events.
- `AnalyticsAsync`: loads the full history from MySQL, wraps it in an `AdventureHistory`, and uses the same `AnalyticsService` (LINQ) as the console.

---

## 6. appsettings.json and launchSettings.json

**appsettings.json**
- `Logging`: default level Information; ASP.NET and EF Core only show warnings, so the console is quiet.
- `AllowedHosts`: `localhost;127.0.0.1` only, so the API refuses other host names.
- There is **no connection string** here on purpose. It comes from user secrets.

**launchSettings.json**
- Address `http://localhost:5080`.
- Opens the `swagger` page.
- Sets `ASPNETCORE_ENVIRONMENT = Development`, which turns Swagger on.

---

## Status codes cheat sheet
| Code | When | Example |
|---|---|---|
| 200 OK | A read or an action worked | Get player |
| 201 Created | A new player was created | `POST /api/players` |
| 400 Bad Request | Input is invalid | Quantity 0, missing name, unknown field |
| 404 Not Found | The thing does not exist | Player 999999 |
| 409 Conflict | The input is valid but the game rules refuse it | Quest Q4 before Q1 to Q3, duplicate name, cannot afford |
| 500 | An unexpected failure | Details only in the log |
