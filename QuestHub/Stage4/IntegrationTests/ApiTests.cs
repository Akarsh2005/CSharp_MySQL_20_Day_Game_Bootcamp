using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuestHub.Api;
using QuestHub.Data;
using QuestHub.Models;
using QuestHub.Persistence;
using QuestHub.Services;

namespace QuestHub.IntegrationTests;

public class ApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient client = api.CreateClient();

    // ---------- helpers ----------
    private async Task<PlayerResponse> CreatePlayerAsync()
    {
        api.Checkpoint.Fail = false;
        api.Random.Value = 41;
        var response = await client.PostAsJsonAsync("/api/players",
            new { name = "T" + Guid.NewGuid().ToString("N")[..10], characterType = "Warrior" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        return await ReadAsync<PlayerResponse>(response);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private async Task<T> GetAsync<T>(string url) => (await client.GetFromJsonAsync<T>(url, Json))!;

    private Task<HttpResponseMessage> PostAsync(string url, object body) => client.PostAsJsonAsync(url, body);

    private async Task<ExploreResponse> ExploreAsync(int id, string location, int? answer = null)
    {
        var response = await PostAsync($"/api/players/{id}/explore",
            answer == null ? new { location } : (object)new { location, answer });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<ExploreResponse>(response);
    }

    private async Task<ExploreResponse> SolveRiddleAsync(int id)
    {
        ExploreResponse asked = await ExploreAsync(id, "AncientRuins");
        return await ExploreAsync(id, "AncientRuins", asked.Riddle!.A * asked.Riddle.B);
    }

    private Task<HttpResponseMessage> CompleteAsync(int id, string quest) =>
        client.PostAsync($"/api/players/{id}/quests/{quest}/complete", null);

    // ---------- players ----------
    [Fact]
    public async Task CreatePlayer_ThenRetrieve_ReturnsThePersistedRecord()
    {
        // Arrange
        PlayerResponse created = await CreatePlayerAsync();

        // Act
        PlayerResponse fetched = await GetAsync<PlayerResponse>($"/api/players/{created.Id}");

        // Assert
        Assert.Equal(created, fetched);
        await using var db = api.NewDbContext();
        PlayerEntity row = await db.Players.SingleAsync(p => p.Id == created.Id);
        Assert.Equal(100, row.Health);
        Assert.Equal(10m, row.Coins);
        Assert.Equal(4, await db.PlayerQuests.CountAsync(q => q.PlayerId == created.Id));
    }

    // ---------- inventory ----------
    [Fact]
    public async Task BuyingTheSameItemTwice_KeepsOneRowAndAddsTheQuantities()
    {
        // Arrange: Cave wins give 10 coins each
        PlayerResponse player = await CreatePlayerAsync();
        api.Random.Value = 42;
        await ExploreAsync(player.Id, "Cave");

        // Act: each purchase costs the 5 coin entry fee plus 2 per Food
        await PostAsync($"/api/players/{player.Id}/inventory", new { itemName = "Food", quantity = 2 });
        var second = await PostAsync($"/api/players/{player.Id}/inventory", new { itemName = "food", quantity = 1 });

        // Assert
        PurchaseResponse receipt = await ReadAsync<PurchaseResponse>(second);
        Assert.Equal(4m, receipt.CoinsLeft);                    // 20 - 9 - 7
        var items = await GetAsync<List<InventoryItemResponse>>($"/api/players/{player.Id}/inventory");
        Assert.Equal(3, Assert.Single(items).Quantity);
        await using var db = api.NewDbContext();
        Assert.Equal(1, await db.PlayerInventory.CountAsync(i => i.PlayerId == player.Id));
    }

    // ---------- exploring ----------
    [Fact]
    public async Task Exploring_PersistsCoinsLocationAndHistory()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        api.Random.Value = 41;                                  // odd: Forest match, no enemy

        // Act
        ExploreResponse result = await ExploreAsync(player.Id, "Forest");

        // Assert
        Assert.Equal(41, result.Number);
        Assert.Equal(15m, result.Player.Coins);
        await using var db = api.NewDbContext();
        Assert.Equal(15m, (await db.Players.SingleAsync(p => p.Id == player.Id)).Coins);
        Assert.True(await db.PlayerLocations.AnyAsync(l => l.PlayerId == player.Id && l.Location == Location.Forest));
        var history = await GetAsync<List<HistoryResponse>>($"/api/players/{player.Id}/history");
        Assert.Equal("Exploration", Assert.Single(history).Type);
    }

    [Fact]
    public async Task History_WithTake_ReturnsOnlyTheNewestEventsInOrder()
    {
        // Arrange: three explorations give events 1, 2 and 3
        PlayerResponse player = await CreatePlayerAsync();
        api.Random.Value = 41;
        for (int i = 0; i < 3; i++) await ExploreAsync(player.Id, "Forest");

        // Act
        var history = await GetAsync<List<HistoryResponse>>($"/api/players/{player.Id}/history?take=2");

        // Assert
        Assert.Equal(new[] { 2, 3 }, history.Select(h => h.Id));
    }

    // ---------- quests ----------
    [Fact]
    public async Task CompletingAQuest_PaysOnce_AndASecondClaimIsAConflict()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        await SolveRiddleAsync(player.Id);

        // Act
        var first = await CompleteAsync(player.Id, "Q1");
        var second = await CompleteAsync(player.Id, "Q1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(20m, (await ReadAsync<QuestCompletedResponse>(first)).Player.Coins);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(20m, (await GetAsync<PlayerResponse>($"/api/players/{player.Id}")).Coins);
        await using var db = api.NewDbContext();
        Assert.Equal(1, await db.QuestRewardClaims.CountAsync(c => c.PlayerId == player.Id));
    }

    // ---------- 400, 404, 409 ----------
    [Theory]
    [InlineData("/api/players", """{"name":"   ","characterType":"Warrior"}""")]
    [InlineData("/api/players", """{"name":"Bad","characterType":"Wizard"}""")]
    [InlineData("/api/players", """{"name":"Cheat","characterType":"Warrior","coins":9999}""")]
    [InlineData("/api/players/{id}/inventory", """{"itemName":"Food","quantity":0}""")]
    [InlineData("/api/players/{id}/inventory", """{"itemName":"Food"}""")]
    [InlineData("/api/players/{id}/explore", """{"location":"Village"}""")]
    [InlineData("/api/players/{id}/explore", """{"location":"Moon"}""")]
    public async Task InvalidRequests_Return400(string url, string body)
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();

        // Act
        var response = await client.PostAsync(url.Replace("{id}", player.Id.ToString()),
            new StringContent(body, Encoding.UTF8, "application/json"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingResources_Return404()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();

        // Act and Assert
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/players/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/players/999999/history")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CompleteAsync(player.Id, "Q9")).StatusCode);
        var unknownItem = await PostAsync($"/api/players/{player.Id}/inventory", new { itemName = "Lamp", quantity = 1 });
        Assert.Equal(HttpStatusCode.NotFound, unknownItem.StatusCode);
    }

    [Fact]
    public async Task RuleConflicts_Return409_AndChangeNothing()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        string url = $"/api/players/{player.Id}";

        // Act
        var ineligible = await CompleteAsync(player.Id, "Q1");
        var tooExpensive = await PostAsync($"{url}/inventory", new { itemName = "Warrior Sword", quantity = 1 });
        var notForSale = await PostAsync($"{url}/inventory", new { itemName = "Temple Key", quantity = 1 });
        var lockedGate = await PostAsync($"{url}/explore", new { location = "LockedGate" });
        var sameName = await PostAsync("/api/players", new { name = player.Name, characterType = "Healer" });

        // Assert
        Assert.All(new[] { ineligible, tooExpensive, notForSale, lockedGate, sameName },
                   r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(10m, (await GetAsync<PlayerResponse>(url)).Coins);   // the entry fee was not kept
        Assert.Empty(await GetAsync<List<HistoryResponse>>($"{url}/history"));
    }

    // ---------- transactions ----------
    [Fact]
    public async Task PurchaseFailingHalfWay_IsRolledBack()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        api.Checkpoint.Fail = true;   // coins and items are written, then the failure happens

        // Act
        var response = await PostAsync($"/api/players/{player.Id}/inventory", new { itemName = "Food", quantity = 1 });
        api.Checkpoint.Fail = false;

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("secret-internal-detail", await response.Content.ReadAsStringAsync());
        await using var db = api.NewDbContext();
        Assert.Equal(10m, (await db.Players.SingleAsync(p => p.Id == player.Id)).Coins);
        Assert.False(await db.PlayerInventory.AnyAsync(i => i.PlayerId == player.Id));
        Assert.False(await db.AdventureEvents.AnyAsync(e => e.PlayerId == player.Id));
    }

    [Fact]
    public async Task QuestCompletionFailingHalfWay_IsRolledBack_AndCanBeRetried()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        await SolveRiddleAsync(player.Id);
        api.Checkpoint.Fail = true;

        // Act
        var failed = await CompleteAsync(player.Id, "Q1");
        api.Checkpoint.Fail = false;

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        await using (var db = api.NewDbContext())
        {
            Assert.Equal(10m, (await db.Players.SingleAsync(p => p.Id == player.Id)).Coins);
            Assert.False(await db.QuestRewardClaims.AnyAsync(c => c.PlayerId == player.Id));
        }
        Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(player.Id, "Q1")).StatusCode);
    }

    [Fact]
    public async Task DatabaseConstraints_RejectNegativeCoinsAndSecondRewardClaims()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        await SolveRiddleAsync(player.Id);
        await CompleteAsync(player.Id, "Q1");
        await using var db = api.NewDbContext();

        // Act and Assert
        await Assert.ThrowsAnyAsync<Exception>(() =>
            db.Database.ExecuteSqlAsync($"UPDATE Players SET Coins = -1 WHERE Id = {player.Id}"));

        db.QuestRewardClaims.Add(new QuestRewardClaimEntity
            { PlayerId = player.Id, QuestId = "Q1", Coins = 10, Xp = 20, ClaimedOn = new DateOnly(2026, 1, 1) });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // ---------- persistence ----------
    [Fact]
    public async Task AnOutOfDateCopy_CannotOverwriteNewerProgress()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        await using var db = api.NewDbContext();
        var store = new EfGameStore(db, new NoCheckpoint());
        GameSnapshot old = (await store.LoadAsync(player.Id))!;

        // Act
        await ExploreAsync(player.Id, "Forest");               // someone else saves first

        // Assert
        await Assert.ThrowsAsync<SaveConflictException>(() => store.SaveAsync(old));
        Assert.Equal(15m, (await GetAsync<PlayerResponse>($"/api/players/{player.Id}")).Coins);
    }

    [Fact]
    public async Task ConsoleStyleSession_SurvivesARestart()
    {
        // Arrange: play with the same classes the console game uses
        string name = "C" + Guid.NewGuid().ToString("N")[..10];
        var random = new ChosenRandom { Value = 41 };
        int id;
        await using (var db = api.NewDbContext())
        {
            var store = new EfGameStore(db, new NoCheckpoint());
            var session = GameSession.CreateNew(name, CharacterType.Healer, random);
            id = await store.CreateAsync(session.Snapshot());
            session.MarkSaved(id, 1);
            session.NewRiddle();
            session.AnswerRiddle(81);                           // 9 x 9: completes Q1
            session.EnterVillage();
            session.Buy(ItemCatalogue.Food, 3, new MarketCondition("Normal", 1m), out _);
            session.Clock.AdvanceDay();
            session.AfterAction(Location.Village);
            await store.SaveAsync(session.Snapshot());
        }

        // Act: a new database context, as after restarting the program
        await using var again = api.NewDbContext();
        var restored = GameSession.Restore((await new EfGameStore(again, new NoCheckpoint()).LoadAsync(id))!, random);

        // Assert
        Assert.Equal(9m, restored.Player.Coins);                // 10 + 10 reward - 5 - 6
        Assert.Equal(20, restored.Player.Xp);
        Assert.Equal(3, restored.Player.Inventory.TotalQuantity);
        Assert.True(restored.Player.Journal.IsCompleted(QuestJournal.FindClue));
        Assert.Equal(QuestStatus.InProgress, restored.Player.Journal.Get(QuestJournal.ObtainKey).Status);
        Assert.Equal(1, restored.Clock.DaysPassed);
        Assert.Contains(Location.AncientRuins, restored.Exploration.Visited);
    }

    // ---------- change request: Treasure Shield ----------
    [Fact]
    public async Task TreasureShield_IsBoughtStoredAndConsumedByOneAttack()
    {
        // Arrange: earn coins, then buy the shield through the normal shopping rules
        PlayerResponse player = await CreatePlayerAsync();
        string url = $"/api/players/{player.Id}";
        api.Random.Value = 42;
        await ExploreAsync(player.Id, "Cave");
        await ExploreAsync(player.Id, "Cave");
        await PostAsync($"{url}/inventory", new { itemName = "Treasure Shield", quantity = 1 });
        var before = await GetAsync<List<InventoryItemResponse>>($"{url}/inventory");
        Assert.Equal(1, Assert.Single(before).Quantity);

        // Act: a Tiger attacks
        api.Random.Value = 7;
        ExploreResponse fight = await ExploreAsync(player.Id, "Forest");

        // Assert
        Assert.Single(fight.Messages, m => m.Contains("Treasure Shield absorbs"));
        Assert.Empty(await GetAsync<List<InventoryItemResponse>>($"{url}/inventory"));
    }

    // ---------- the whole adventure ----------
    [Fact]
    public async Task FullJourneyThroughTheApi_WinsTheTreasure()
    {
        // Arrange
        PlayerResponse player = await CreatePlayerAsync();
        string url = $"/api/players/{player.Id}";

        // Act
        await SolveRiddleAsync(player.Id);                                    // clue
        Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(player.Id, "Q1")).StatusCode);
        await SolveRiddleAsync(player.Id);                                    // loot value 2: the key
        Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(player.Id, "Q2")).StatusCode);

        api.Random.Value = 42;                                                // Cave wins, no enemies
        for (int i = 0; i < 3; i++) await ExploreAsync(player.Id, "Cave");
        foreach (string item in new[] { "Warrior Sword", "Basic Armor" })
        {
            var bought = await PostAsync($"{url}/inventory", new { itemName = item, quantity = 1 });
            Assert.Equal(HttpStatusCode.OK, bought.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{url}/equipment", new { itemName = item })).StatusCode);
        }

        api.Random.Value = 7;                                                 // a Tiger appears
        await ExploreAsync(player.Id, "Forest");
        Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(player.Id, "Q3")).StatusCode);

        ExploreResponse temple = await ExploreAsync(player.Id, "LockedGate");
        Assert.Equal(GameStatus.Won, temple.Player.Status);
        Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(player.Id, "Q4")).StatusCode);

        // Assert
        var quests = await GetAsync<List<QuestResponse>>($"{url}/quests");
        Assert.All(quests, q => Assert.Equal("Completed", q.Status));
        var analytics = await GetAsync<AnalyticsResponse>($"{url}/analytics");
        Assert.Equal(2, analytics.BattlesWon);
        Assert.Equal(4, analytics.QuestsCompleted);
        await using var db = api.NewDbContext();
        Assert.Equal(2, await db.CombatHistory.CountAsync(c => c.PlayerId == player.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync($"{url}/explore", new { location = "Cave" })).StatusCode);
    }
}
