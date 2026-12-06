using QuestHub.Models;
using QuestHub.Persistence;

namespace QuestHub.Services;

// A request that breaks a game rule (the API answers 409 Conflict)
public class GameRuleException(string message) : Exception(message);

public record ExplorationStep(Location Location, int Number, List<string> Messages, bool BonusDue,
                              decimal CoinsBefore, int HealthBefore);

public record ExplorationOutcome(decimal BonusWon, Enemy? Enemy);

public enum GateState { Locked, Sealed, GuardianWaiting }

public record GateResult(GateState State, bool KeyUsed, Enemy? Guardian);

// One player's game. The console and the API both use these methods, so each rule exists once.
public class GameSession
{
    private const decimal TreasureMapCoins = 50m;

    private readonly IRandomSource random;
    private int savedEvents;

    public int PlayerId { get; private set; }
    public int Version { get; private set; }
    public Player Player { get; }
    public GameClock Clock { get; }
    public QuestService Quests { get; }
    public ExplorationService Exploration { get; }
    public RuinsService Ruins { get; }
    public ShopService Shop { get; }
    public CombatService Combat { get; }
    public AdventureHistory History { get; }
    public AdventureRecorder Recorder { get; }
    public GameStatus Status { get; private set; }
    public bool MapAnnounced { get; private set; }
    public RuinsChallenge? PendingRiddle { get; private set; }

    private GameSession(Player player, GameClock clock, AdventureHistory history, AdventureRecorder? recorder,
                        IRandomSource random, bool autoClaim)
    {
        this.random = random;
        Player = player;
        Clock = clock;
        History = history;
        Recorder = recorder ?? new AdventureRecorder(history);
        Quests = new QuestService(clock, autoClaim);
        Exploration = new ExplorationService(random);
        Ruins = new RuinsService(random, clock, Quests, Exploration);
        Shop = new ShopService(random);
        Combat = new CombatService(random);
    }

    public static GameSession CreateNew(string name, CharacterType type, IRandomSource random,
                                        DateOnly? today = null, bool autoClaim = true)
    {
        var clock = new GameClock(today);
        var session = new GameSession(new Player(name, type), clock, new AdventureHistory(clock), null, random, autoClaim);
        session.Quests.Start(session.Player, QuestJournal.FindClue);
        return session;
    }

    public static GameSession Restore(GameSnapshot saved, IRandomSource random, bool autoClaim = true)
    {
        var clock = new GameClock(saved.GameStartDate, saved.DaysPassed);
        var history = new AdventureHistory(clock, saved.EventCount);
        var completed = saved.Quests.Where(q => q.Status == QuestStatus.Completed).Select(q => q.QuestId);
        var recorder = new AdventureRecorder(history, completed, saved.Level);
        var player = new Player(saved.Name, saved.Type);
        player.Restore(saved.Health, saved.MaxHealth, saved.Coins, saved.Xp);

        player.Inventory.Restore(saved.Inventory.Select(i => (i.Slot, ItemCatalogue.Get(i.Item), i.Quantity)),
                                 saved.NextItemSlot);
        if (saved.Weapon != null) player.Equipment.Equip((EquipmentItem)ItemCatalogue.Get(saved.Weapon));
        if (saved.Armor != null) player.Equipment.Equip((EquipmentItem)ItemCatalogue.Get(saved.Armor));

        foreach (QuestState q in saved.Quests)
            player.Journal.Get(q.QuestId).Restore(q.Status, q.StartDate, q.CompletionDate, q.Deadline);
        player.Journal.ClueFound = saved.ClueFound;
        player.Journal.TigerDefeatedOn = saved.TigerDefeatedOn;
        player.Journal.GuardianDefeated = saved.GuardianDefeated;

        var session = new GameSession(player, clock, history, recorder, random, autoClaim)
        {
            PlayerId = saved.PlayerId,
            Version = saved.Version,
            Status = saved.Status,
            MapAnnounced = saved.MapAnnounced,
            PendingRiddle = saved.RiddleA is int a && saved.RiddleB is int b ? new RuinsChallenge(a, b) : null,
            savedEvents = saved.EventCount
        };
        session.Exploration.Restore(saved.Visited, saved.GateOpen, saved.Turns);
        session.Ruins.Restore(saved.RuinsRewardDay, saved.RuinsRewardsToday);
        return session;
    }

    public GameSnapshot Snapshot() => new()
    {
        PlayerId = PlayerId,
        Version = Version,
        Name = Player.Name,
        Type = Player.Type,
        Health = Player.Health,
        MaxHealth = Player.MaxHealth,
        Coins = Player.Coins,
        Xp = Player.Xp,
        Level = Player.Level,
        Status = Status,
        GameStartDate = Clock.StartDate,
        DaysPassed = Clock.DaysPassed,
        Turns = Exploration.Turns,
        NextItemSlot = Player.Inventory.NextId,
        RuinsRewardDay = Ruins.RewardDay,
        RuinsRewardsToday = Ruins.RewardsToday,
        ClueFound = Player.Journal.ClueFound,
        TigerDefeatedOn = Player.Journal.TigerDefeatedOn,
        GuardianDefeated = Player.Journal.GuardianDefeated,
        RiddleA = PendingRiddle?.A,
        RiddleB = PendingRiddle?.B,
        MapAnnounced = MapAnnounced,
        GateOpen = Exploration.GateOpen,
        Weapon = Player.Equipment.Weapon?.Name,
        Armor = Player.Equipment.Armor?.Name,
        Inventory = Player.Inventory.Entries.Select(e => new ItemState(e.Id, e.Item.Name, e.Quantity)).ToList(),
        Quests = Player.Journal.Quests
            .Select(q => new QuestState(q.Id, q.Status, q.StartDate, q.CompletionDate, q.Deadline)).ToList(),
        Visited = Exploration.Visited.ToList(),
        EventCount = savedEvents,
        NewEvents = History.After(savedEvents)
    };

    // Called after the snapshot has been stored successfully
    public void MarkSaved(int playerId, int version)
    {
        PlayerId = playerId;
        Version = version;
        savedEvents = History.Count;
    }

    public void EnsureActive()
    {
        if (Status == GameStatus.Defeated) throw new GameRuleException("This adventurer has been defeated.");
        if (Status == GameStatus.Won) throw new GameRuleException("This adventure is already won.");
    }

    // ---------- Forest and Cave ----------
    public ExplorationStep BeginExploration(Location location)
    {
        EnsureActive();
        decimal coins = Player.Coins;
        int health = Player.Health;
        int number = Exploration.Roll();
        List<string> messages = Exploration.Explore(Player, location, number);
        bool bonus = Player.Health > 0 && ExplorationService.IsBonusNumber(number);
        return new ExplorationStep(location, number, messages, bonus, coins, health);
    }

    public ExplorationOutcome CompleteExploration(ExplorationStep step, int? bonusGuess)
    {
        decimal won = step.BonusDue && bonusGuess is int guess ? Exploration.ResolveBonus(Player, step.Number, guess) : 0m;
        Recorder.Exploration(step.Location, Player.Coins - step.CoinsBefore, step.HealthBefore - Player.Health,
                             $"Rolled {step.Number}");
        return new ExplorationOutcome(won, Player.Health > 0 ? Exploration.RollEncounter() : null);
    }

    // ---------- Ancient Ruins ----------
    public RuinsChallenge NewRiddle()
    {
        EnsureActive();
        return PendingRiddle ??= Ruins.NewChallenge();   // asking again does not change the riddle
    }

    public RuinsResult AnswerRiddle(int answer)
    {
        EnsureActive();
        RuinsChallenge challenge = PendingRiddle ?? throw new GameRuleException("Ask for a riddle first.");
        PendingRiddle = null;

        decimal coins = Player.Coins;
        bool clueWasDone = Player.Journal.IsCompleted(QuestJournal.FindClue);
        RuinsResult result = Ruins.Solve(Player, challenge, answer);

        // Quest coins are recorded with the quest, so they are not counted twice here
        decimal questCoins = !clueWasDone && Player.Journal.IsCompleted(QuestJournal.FindClue)
            ? Player.Journal.Get(QuestJournal.FindClue).Reward.Coins : 0m;
        Recorder.Exploration(Location.AncientRuins, Player.Coins - coins - questCoins, result.Damage, result.Message);
        return result;
    }

    // ---------- Village and inventory ----------
    public bool EnterVillage()
    {
        EnsureActive();
        if (!Shop.TryEnter(Player)) return false;
        Exploration.MarkVisited(Location.Village);
        Recorder.Purchase("Village entry fee", ShopService.EntryFee);
        return true;
    }

    public bool Buy(Item item, int quantity, MarketCondition market, out decimal total)
    {
        EnsureActive();
        if (!Shop.TryBuy(Player, item, quantity, market, out total)) return false;
        Recorder.Purchase($"{quantity} x {item.Name}", total);
        return true;
    }

    public bool UseItem(Item item, Location location, out string message)
    {
        EnsureActive();
        if (!Player.UseItem(item, out message)) return false;
        Recorder.ItemUse(location, item.Name);
        return true;
    }

    public void Equip(Item item)
    {
        EnsureActive();
        if (item is not EquipmentItem equipment) throw new GameRuleException($"{item.Name} cannot be equipped.");
        if (!Player.Equipment.Equip(equipment)) throw new GameRuleException($"You do not own {item.Name}.");
    }

    // ---------- gate and temple ----------
    public GateResult OpenGate()
    {
        EnsureActive();
        Exploration.MarkVisited(Location.LockedGate);
        bool wasOpen = Exploration.GateOpen;
        if (!Exploration.TryOpenGate(Player)) return new GateResult(GateState.Locked, false, null);
        if (!Exploration.CanEnterTemple(Player)) return new GateResult(GateState.Sealed, !wasOpen, null);

        Exploration.MarkVisited(Location.LostTemple);
        Quests.Start(Player, QuestJournal.EnterTemple);
        return new GateResult(GateState.GuardianWaiting, !wasOpen, new TempleGuardian());
    }

    // ---------- combat ----------
    public List<string> FinishBattle(Location location, Enemy enemy, CombatResult result)
    {
        Recorder.Battle(location, result);
        if (result.Outcome != CombatOutcome.Victory) return [];
        return Quests.EnemyDefeated(Player, enemy, location);
    }

    public List<string> DefeatGuardian()
    {
        var messages = new List<string>();
        Player.Journal.GuardianDefeated = true;
        if (Quests.AutoClaim) Quests.TryComplete(Player, QuestJournal.EnterTemple, messages);
        Recorder.SyncProgress(Player, Location.LostTemple);
        Recorder.End(Location.LostTemple, won: true);
        Status = GameStatus.Won;
        return messages;
    }

    // Used by the API, where nobody is choosing each turn:
    // attack; when health is low use a healing item, otherwise try to escape.
    public CombatResult AutoFight(Enemy enemy, Location location, List<string> log)
    {
        int damage = 0;
        log.Add($"A {enemy.Name} appears.");
        for (int turn = 0; turn < 100 && Player.Health > 0 && !enemy.IsDefeated; turn++)
        {
            Item? potion = Player.Health <= 30
                ? Player.Inventory.Entries.Select(e => e.Item).FirstOrDefault(i => i is IUsable) : null;

            if (potion != null && Player.UseItem(potion, out string message))
            {
                Recorder.ItemUse(location, potion.Name);
                log.Add(message);
            }
            else if (Player.Health <= 30 && enemy is not TempleGuardian && Combat.TryEscape())
            {
                log.Add("You escaped.");
                break;
            }
            else
            {
                var (dealt, _) = Combat.PlayerAttack(Player, enemy);
                log.Add($"You hit the {enemy.Name} for {dealt}.");
            }

            var (taken, text) = Combat.EnemyAttack(enemy, Player);
            damage += taken;
            if (text.Length > 0) log.Add($"{text} You take {taken} damage.");
        }
        CombatResult result = Combat.Finish(Player, enemy, damage);
        log.Add($"Result: {result.Outcome}.");
        return result;
    }

    // ---------- quests ----------
    public List<string> CompleteQuest(string questId)
    {
        if (Status == GameStatus.Defeated) throw new GameRuleException("This adventurer has been defeated.");
        Quest quest = Player.Journal.Get(questId);
        Quests.Update(Player);   // apply expired deadlines first

        if (quest.Status == QuestStatus.Completed)
            throw new GameRuleException("That quest reward has already been claimed.");
        if (!Player.Journal.PrerequisitesMet(quest))
            throw new GameRuleException("Complete the earlier quests first.");
        if (!Quests.ConditionMet(Player, questId, Exploration.GateOpen))
            throw new GameRuleException($"You have not yet done what '{quest.Title}' asks.");

        var messages = new List<string>();
        if (!Quests.TryComplete(Player, questId, messages))
            throw new GameRuleException($"That quest is {Player.Journal.Describe(quest)} and cannot be completed.");
        return messages;
    }

    // ---------- run after every action ----------
    public List<string> AfterAction(Location location)
    {
        var messages = new List<string>();
        if (Player.Health == 0 && Status == GameStatus.Active)
        {
            Recorder.SyncProgress(Player, location);
            Recorder.End(location, won: false);
            Status = GameStatus.Defeated;
            messages.Add("You have been defeated.");
            return messages;
        }

        messages.AddRange(Quests.Update(Player));
        Recorder.SyncProgress(Player, location);

        // The Week 1 goal of 50 coins completes Stage 1; the game continues to the Lost Temple
        if (!MapAnnounced && Player.Coins >= TreasureMapCoins)
        {
            MapAnnounced = true;
            messages.Add("==== STAGE 1 COMPLETE: 50 coins, the first treasure is unlocked! ====\n" +
                         "You found a clue to the Lost Temple. Stage 2: finish the quests and defeat the Guardian.");
        }
        return messages;
    }
}
