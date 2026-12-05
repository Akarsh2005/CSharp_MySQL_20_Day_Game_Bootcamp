using QuestHub.Models;
using QuestHub.Persistence;
using QuestHub.Services;

namespace QuestHub.Api.Services;

public class GameNotFoundException(string message) : Exception(message);

// Loads a game, lets the Core rules change it, and saves it. Shared by the other services.
public class GameGateway(IGameStore store, IRandomSource random, ILogger<GameGateway> logger)
{
    public async Task<GameSession> LoadAsync(int id, CancellationToken token)
    {
        GameSnapshot saved = await store.LoadAsync(id, token)
            ?? throw new GameNotFoundException($"Player {id} does not exist.");
        return GameSession.Restore(saved, random, autoClaim: false);   // API players claim rewards themselves
    }

    public async Task SaveAsync(GameSession session, Location location, List<string> messages, CancellationToken token)
    {
        messages.AddRange(session.AfterAction(location));
        int version = await store.SaveAsync(session.Snapshot(), token);
        session.MarkSaved(session.PlayerId, version);
        logger.LogInformation("Saved player {PlayerId}, version {Version}", session.PlayerId, version);
    }

    public static PlayerResponse Describe(GameSession s) => new(
        s.PlayerId, s.Player.Name, s.Player.Type, s.Player.Health, s.Player.MaxHealth, s.Player.Coins, s.Player.Level,
        s.Player.Xp, s.Status, s.Player.Equipment.Weapon?.Name, s.Player.Equipment.Armor?.Name,
        s.Exploration.GateOpen, s.Exploration.Turns);
}

public class PlayerService(IGameStore store, IRandomSource random, GameGateway games)
{
    public async Task<PlayerResponse> CreateAsync(CreatePlayerRequest request, CancellationToken token)
    {
        var session = GameSession.CreateNew(request.Name!.Trim(), request.CharacterType!.Value, random, autoClaim: false);
        int id = await store.CreateAsync(session.Snapshot(), token);
        session.MarkSaved(id, 1);
        return GameGateway.Describe(session);
    }

    public async Task<PlayerResponse> GetAsync(int id, CancellationToken token) =>
        GameGateway.Describe(await games.LoadAsync(id, token));
}

public class InventoryService(GameGateway games)
{
    // The API has no travelling shopkeeper: each purchase is one Village visit at normal prices
    private static readonly MarketCondition NormalPrices = new("Normal prices today.", 1.00m);

    public async Task<IReadOnlyList<InventoryItemResponse>> GetAsync(int id, CancellationToken token) =>
        Describe(await games.LoadAsync(id, token));

    public async Task<PurchaseResponse> BuyAsync(int id, BuyItemRequest request, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        Item item = Find(request.ItemName!);
        if (!ItemCatalogue.ForSale.Values.Contains(item)) throw new GameRuleException($"{item.Name} is not for sale.");

        int quantity = request.Quantity!.Value;
        if (!session.EnterVillage())
            throw new GameRuleException($"The Village entry fee is {ShopService.EntryFee:0.00} coins.");
        if (!session.Buy(item, quantity, NormalPrices, out decimal total))
            throw new GameRuleException($"You cannot afford that. Total {total:0.00} plus the entry fee.");

        // Fee, price, items and history are stored in one transaction. Nothing was saved before this line.
        await games.SaveAsync(session, Location.Village, [], token);
        return new PurchaseResponse(item.Name, quantity, ShopService.EntryFee, total, session.Player.Coins);
    }

    public async Task<IReadOnlyList<InventoryItemResponse>> EquipAsync(int id, EquipRequest request, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        session.Equip(Find(request.ItemName!));
        await games.SaveAsync(session, Location.Village, [], token);
        return Describe(session);
    }

    private static Item Find(string name) =>
        ItemCatalogue.Find(name) ?? throw new GameNotFoundException($"Item '{name}' does not exist.");

    private static List<InventoryItemResponse> Describe(GameSession session) =>
        session.Player.Inventory.Entries.Select(e => new InventoryItemResponse(
            e.Id, e.Item.Name, e.Item.Category, e.Quantity,
            e.Item == session.Player.Equipment.Weapon || e.Item == session.Player.Equipment.Armor)).ToList();
}

public class ExplorationAppService(GameGateway games)
{
    public async Task<ExploreResponse> ExploreAsync(int id, ExploreRequest request, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        Location location = request.Location!.Value;
        var messages = new List<string>();
        int? number = null;
        RiddleResponse? riddle = null;

        switch (location)
        {
            case Location.Forest or Location.Cave:
                ExplorationStep step = session.BeginExploration(location);
                number = step.Number;
                messages.AddRange(step.Messages);
                ExplorationOutcome outcome = session.CompleteExploration(step, request.BonusGuess);
                if (outcome.BonusWon > 0) messages.Add($"Bonus pouch: you win {outcome.BonusWon:0.00} coins.");
                if (outcome.Enemy is Enemy enemy) Fight(session, enemy, location, messages);
                break;

            case Location.AncientRuins when request.Answer == null:
                RuinsChallenge challenge = session.NewRiddle();
                riddle = new RiddleResponse(challenge.A, challenge.B,
                    $"What is {challenge.A} x {challenge.B}? Send the same request again with \"answer\".");
                break;

            case Location.AncientRuins:
                RuinsResult result = session.AnswerRiddle(request.Answer.Value);
                messages.Add(result.Message);
                break;

            case Location.LockedGate:
                EnterGate(session, messages);
                break;
        }

        await games.SaveAsync(session, location, messages, token);
        return new ExploreResponse(location, number, riddle, messages, GameGateway.Describe(session));
    }

    private static void Fight(GameSession session, Enemy enemy, Location location, List<string> messages)
    {
        CombatResult result = session.AutoFight(enemy, location, messages);
        messages.AddRange(session.FinishBattle(location, enemy, result));
    }

    private static void EnterGate(GameSession session, List<string> messages)
    {
        GateResult gate = session.OpenGate();
        if (gate.State == GateState.Locked) throw new GameRuleException("The gate is locked. You need the Temple Key.");
        if (gate.State == GateState.Sealed)
        {
            if (!gate.KeyUsed) throw new GameRuleException("The Temple is sealed until quests Q1, Q2 and Q3 are completed.");
            messages.Add("The key opens the gate, but the Temple is sealed until quests Q1 to Q3 are completed.");
            return;
        }

        if (gate.KeyUsed) messages.Add("The gate opens.");
        Enemy guardian = gate.Guardian!;
        CombatResult result = session.AutoFight(guardian, Location.LostTemple, messages);
        session.FinishBattle(Location.LostTemple, guardian, result);
        if (result.Outcome == CombatOutcome.Victory) messages.AddRange(session.DefeatGuardian());
    }
}

public class QuestAppService(GameGateway games)
{
    public async Task<IReadOnlyList<QuestResponse>> GetJournalAsync(int id, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        Player player = session.Player;
        session.Quests.Update(player);   // show expired quests as failed (not saved by a GET)

        return player.Journal.Quests.Select(q => new QuestResponse(
            q.Id, q.Title, q.Description, player.Journal.Describe(q), q.Reward.Coins, q.Reward.Xp,
            q.StartDate, q.CompletionDate, q.Deadline,
            q.Status == QuestStatus.InProgress && player.Journal.PrerequisitesMet(q) &&
            session.Quests.ConditionMet(player, q.Id, session.Exploration.GateOpen))).ToList();
    }

    public async Task<QuestCompletedResponse> CompleteAsync(int id, string questId, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        string known = session.Player.Journal.Quests.FirstOrDefault(q => q.Id.Equals(questId, StringComparison.OrdinalIgnoreCase))?.Id
            ?? throw new GameNotFoundException($"Quest '{questId}' does not exist.");

        List<string> messages = session.CompleteQuest(known);
        await games.SaveAsync(session, Location.Village, messages, token);   // quest, reward and event together
        return new QuestCompletedResponse(known, messages, GameGateway.Describe(session));
    }
}

public class ReportingService(IGameStore store, GameGateway games)
{
    public async Task<IReadOnlyList<HistoryResponse>> HistoryAsync(int id, int take, CancellationToken token)
    {
        await games.LoadAsync(id, token);   // 404 for an unknown player
        var records = await store.HistoryAsync(id, token);
        return records.TakeLast(take).Select(r => new HistoryResponse(
            r.Id, r.Timestamp, r.Type.ToString(), r.Location.ToString(), r.EnemyName, r.QuestId, r.CoinsChange,
            r.DamageReceived, r.Battle?.ToString(), r.Description)).ToList();
    }

    // The same LINQ analytics as Week 3, now over history from the database
    public async Task<AnalyticsResponse> AnalyticsAsync(int id, CancellationToken token)
    {
        GameSession session = await games.LoadAsync(id, token);
        var analytics = new AnalyticsService(new AdventureHistory(session.Clock, await store.HistoryAsync(id, token)));
        GroupStats all = analytics.Overall();
        var rewards = analytics.TotalQuestRewards(session.Player.Journal);

        return new AnalyticsResponse(
            all.Events, all.Earned, all.Spent, all.Lost, all.Damage, all.Wins, all.Losses,
            analytics.CompletedQuests(session.Player.Journal).Count, rewards.Coins, rewards.Xp,
            analytics.EnemiesByVictories()
                .Select(e => new EnemyStatsResponse(e.Enemy, e.Wins, e.Losses, e.Escapes, e.AverageDamage)).ToList(),
            analytics.LocationsByCoinsEarned()
                .Select(l => new LocationEarningsResponse(l.Location.ToString(), l.Earned)).ToList());
    }
}
