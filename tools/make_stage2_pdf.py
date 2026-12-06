"""Builds QuestHub/Stage2/Stage2_Study_Guide.pdf using output captured from real game runs.

Build the game first:  dotnet build QuestHub/Stage2
Then run:              python tools/make_stage2_pdf.py
"""
import re
import shutil
import subprocess
import sys
from html import escape
from pathlib import Path

sys.dont_write_bytecode = True

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.platypus import PageBreak, Paragraph, Preformatted, SimpleDocTemplate, Spacer, Table, TableStyle

ROOT = Path(__file__).resolve().parent.parent
STAGE = ROOT / "QuestHub" / "Stage2"
DLL = STAGE / "bin" / "Debug" / "net10.0" / "QuestHub.Stage2.dll"
DOTNET = shutil.which("dotnet") or r"C:\Program Files\dotnet\dotnet.exe"

PROMPT = re.compile(r"(Enter your name: |Choose your character: |Choose an option: |Enter quantity \(1-99\): |"
                    r"Item name or ID: |Item name or ID to use: |Item name or ID to equip: |"
                    r"Item ID \(Enter to cancel\): |Guess a number from 1 to 100: |\(y/n\): |"
                    r"What is \d x \d\? |claim the treasure\.\.\.)$")


class Game:
    """Drives one run of the game and remembers what was typed and printed."""

    def __init__(self, seed):
        self.process = subprocess.Popen([DOTNET, str(DLL), str(seed)], stdin=subprocess.PIPE,
                                        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        self.keys = []
        self.log = ""
        self.last = self._read()
        self.log += self.last

    def _read(self):
        text = ""
        while True:
            byte = self.process.stdout.read(1)
            if not byte:
                break
            text += byte.decode("utf-8", "replace")
            if byte in (b" ", b".") and PROMPT.search(text):
                break
        return text.replace("\r", "")

    def send(self, key):
        self.keys.append(key)
        if len(self.keys) > 400:
            raise RuntimeError("run is too long")
        self.process.stdin.write((key + "\n").encode())
        self.process.stdin.flush()
        self.last = self._read()
        self.log += key + "\n" + self.last
        return self.last

    def close(self):
        self.process.kill()


def number(pattern, text, default=None):
    found = re.findall(pattern, text)
    return float(found[-1]) if found else default


def solve_riddle(game):
    a, b = map(int, re.search(r"What is (\d) x (\d)\? $", game.last).groups())
    return game.send(str(a * b))


def finish_events(game):
    """Answers a bonus pouch and fights any enemy that appeared."""
    while True:
        if game.last.endswith("Guess a number from 1 to 100: "):
            game.send("50")
        elif "1. Attack  2. Use Item  3. Escape" in game.last.split("Your health:")[-1] \
                and game.last.endswith("Choose an option: "):
            health = number(r"Your health: (\d+)", game.last, 100)
            if health <= 35:
                game.send("2")
                if game.last.endswith("(Enter to cancel): "):
                    potion = re.search(r"(\d+)\. Healing Potion", game.last)
                    game.send(potion.group(1) if potion else "")
                    continue
            game.send("1")
        else:
            return


def journey(seed):
    """Plays a whole game. Returns phases as (title, keys, output, explanation)."""
    game = Game(seed)
    phases = []
    marks = [0, 0]

    def phase(title, explanation):
        keys = game.keys[marks[0]:]
        output = game.log[:marks[1]].split("\n")[-1] + game.log[marks[1]:]
        marks[0], marks[1] = len(game.keys), len(game.log)
        phases.append((title, keys, output, explanation))

    try:
        game.send("Arya")
        game.send("1")
        phase("Create your hero", "CreatePlayer asks for a name and a type, builds a Player object and starts "
              "quest Q1 'Find the Clue'.")
        game.send("6")
        game.send("3")
        phase("Read the quest journal", "JournalScreen lists four quests. Only Q1 is In Progress; the others are Locked.")

        game.send("7")
        solve_riddle(game)
        if "Temple Clue" not in game.log:
            return None
        phase("Find the Clue in the Ancient Ruins", "The first correct riddle completes Q1 and pays its reward. "
              "This unlocks Q2 and Q3.")

        coins = 20.0
        has_key = False
        for _ in range(40):
            if has_key and coins >= 55:
                break
            game.send("7")
            solve_riddle(game)
            has_key = has_key or "You found the Temple Key!" in game.last
            game.send("5")
            coins = number(r"Coins: (\d+\.\d\d)", game.last)
        else:
            return None
        phase("Collect the Temple Key and coins", "Each correct riddle gives coins, a potion or the key "
              "(ExplorationService.RuinsLoot). Finding the key completes Q2. There are no enemies in the Ruins.")

        game.send("3")
        for item, quantity in (("5", "1"), ("3", "1"), ("2", "3")):
            game.send(item)
            game.send(quantity)
        game.send("7")
        if game.log[marks[1]:].count("----- Receipt -----") != 3:
            return None
        phase("Shop in the Village", "You pay the entry fee, then buy a Warrior Sword (5), Basic Armor (3) and "
              "three Healing Potions (2). Number 7 returns.")

        for key in ("4", "3", "Warrior Sword", "3", "Basic Armor", "6", "5"):
            game.send(key)
        phase("Equip your gear and check status", "The sword raises attack from 10 to 25. Armor blocks 3 damage and "
              "the Warrior blocks 5 more.")

        for _ in range(40):
            if "Quest completed: Defeat the Tiger" in game.log:
                break
            game.send("1")
            finish_events(game)
            if "You have been defeated" in game.log:
                return None
            if "Quest completed: Defeat the Tiger" not in game.log:
                game.send("5")
                if number(r"Health: (\d+) /", game.last) <= 60:
                    for key in ("4", "2", "Healing Potion", "6"):
                        game.send(key)
        else:
            return None
        phase("Hunt the Tiger in the Forest", "Each Forest visit rolls a number, and sometimes an enemy appears. "
              "Defeating a Tiger here completes Q3.")

        game.send("8")
        for _ in range(30):
            if game.last.endswith("claim the treasure..."):
                break
            finish_events(game)
            if not game.last.endswith("claim the treasure..."):
                return None
        game.send("")
        if "VICTORY" not in game.log:
            return None
        phase("Open the gate and defeat the Guardian", "The key is used up, the gate opens, and the Temple "
              "Guardian appears. Winning completes Q4 and ends the game.")
        return phases
    except (RuntimeError, AttributeError, TypeError, OSError):
        return None
    finally:
        game.close()


def find_journey():
    """The shortest winning journey among the first seeds."""
    best = None
    for seed in range(1, 121):
        phases = journey(seed)
        if phases:
            size = sum(len(p[1]) for p in phases)
            if best is None or size < best[0]:
                best = (size, seed, phases)
    if best is None:
        raise SystemExit("No winning seed found")
    return best[1], best[2]


def demo(seed, setup, steps):
    """Runs setup keys silently, then returns the transcript of the remaining steps."""
    game = Game(seed)
    for key in setup:
        if key == "<riddle>":
            solve_riddle(game)
        else:
            game.send(key)
    start = len(game.log)
    prompt = game.last.split("\n")[-1]
    for key in steps:
        game.send(key)
    game.close()
    return prompt + game.log[start:]


def tidy(text, limit=90):
    """Removes repeated main menus (and status blocks while farming) and shortens long output."""
    if "You found the Temple Key!" in text:
        text = re.sub(r"Player: .*?(Coins: \d+\.\d\d)\n.*?Exploration turns: \d+", r"\1", text, flags=re.S)
    menu = re.compile(r"\n*1\. Explore Forest\n.*?9\. Exit Game\n", re.S)
    text = menu.sub("\n\n", text)
    text = re.sub(r"\n{3,}", "\n\n", text).strip("\n")
    lines = text.split("\n")
    if len(lines) > limit:
        head, tail = limit // 2, limit // 2
        lines = lines[:head] + [f"   ... ({len(lines) - head - tail} lines not shown) ..."] + lines[-tail:]
    return "\n".join(lines)


styles = getSampleStyleSheet()
BODY = styles["BodyText"]
CELL = ParagraphStyle("cell", parent=BODY, fontSize=8.5, leading=11)
CODE = ParagraphStyle("code", fontName="Courier", fontSize=7, leading=9, backColor=colors.HexColor("#F2F4F7"),
                      borderPadding=5, leftIndent=5, spaceBefore=6, spaceAfter=10)


def rich(value):
    return escape(value)


def text(value):
    return Paragraph(rich(value), BODY)


def h1(value):
    return Paragraph(escape(value), styles["Heading1"])


def h2(value):
    return Paragraph(escape(value), styles["Heading2"])


def h3(value):
    return Paragraph(escape(value), styles["Heading3"])


def code(value):
    return Preformatted(value, CODE, maxLineLength=116, newLineChars="")


def table(header, rows, widths):
    data = [[Paragraph(f"<b>{escape(h)}</b>", CELL) for h in header]]
    data += [[Paragraph(escape(str(c)), CELL) for c in row] for row in rows]
    result = Table(data, colWidths=widths, repeatRows=1)
    result.setStyle(TableStyle([("GRID", (0, 0), (-1, -1), 0.5, colors.HexColor("#B8C2CC")),
                                ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#DCE6F0")),
                                ("VALIGN", (0, 0), (-1, -1), "TOP")]))
    return result


def two(header, rows, first=170):
    return table(header, rows, [first, 510 - first])


def game_explained():
    return [
        h1("Part 1: The game, explained simply"),
        text("You are an adventurer searching for the treasure of the Lost Temple. The Temple is sealed. To get in "
             "you must find a clue, get a key, prove your strength against a Tiger, open a gate and finally defeat "
             "the Temple Guardian."),
        h3("The journey"),
        code("Find the Clue (Ruins)\n   -> Get the Temple Key (Cave or Ruins)\n   -> Defeat a Tiger (Forest)\n"
             "   -> Open the Locked Gate\n   -> Defeat the Temple Guardian\n   -> TREASURE: you win"),
        h3("Win and lose"),
        two(["Result", "How"], [("Win", "Defeat the Temple Guardian and claim the treasure"),
                                ("Lose", "Your health reaches 0")]),
        text("You start with 100 health, 10 coins, level 1 and an empty bag. At 50 coins the game shows STAGE 1 COMPLETE and carries on."),
        h3("Choose a character"),
        two(["Type", "Special power"], [
            ("Warrior", "Takes 5 less physical damage from every hit. Easiest for beginners"),
            ("Ranger", "Gets 10% more coins found while exploring"),
            ("Healer", "Healing Potions restore 5 extra health")]),
        h3("The main menu"),
        two(["Option", "What happens"], [
            ("1. Explore Forest", "Odd number: +5 coins. Even: -5 coins. An enemy may appear"),
            ("2. Explore Cave", "Even number: +10 coins. Odd: -5 coins. An enemy may appear"),
            ("3. Visit Village", "Pay 5 coins and shop"),
            ("4. View Inventory", "Search, use, equip and unequip items"),
            ("5. View Player Status", "Level, XP, health, coins, gear, places, turns"),
            ("6. View Quest Journal", "Quest status and dates; restart the Tiger quest; advance a day"),
            ("7. Explore Ancient Ruins", "Answer a multiplication riddle. No enemies here"),
            ("8. Enter Locked Gate", "Needs the Temple Key, then quests Q1 to Q3"),
            ("9. Exit Game", "Asks you to confirm")]),
        h3("Exploring the Forest and Cave"),
        text("A random number from 1 to 100 is rolled. If you miss and the number also divides by 3, you lose 10 "
             "health. If the number is 25, 50, 75 or 100 you get a bonus pouch: guess within 10 to win 20 coins. "
             "After exploring there is a 40% chance of meeting an enemy."),
        h3("The Ancient Ruins"),
        two(["Answer", "Result"], [
            ("Wrong", "A trap: -10 health"),
            ("First correct answer", "You find the Temple Clue (completes Q1)"),
            ("Later correct answers", "5 coins, a Healing Potion, or the Temple Key")]),
        h3("The Village shop"),
        table(["No.", "Item", "Normal price", "What it does"], [
            (1, "Food", 2, "Heals 3"), (2, "Healing Potion", 5, "Heals 10"),
            (3, "Basic Armor", 12, "Blocks 3 damage"), (4, "Advanced Armor", 25, "Blocks 6 damage"),
            (5, "Warrior Sword", 18, "Attack +15"), (6, "Ranger Bow", 16, "Attack +10")], [40, 130, 90, 250]),
        text("Each visit has normal prices, 10% off or 10% more. Buying armor or a weapon is not enough: you must "
             "EQUIP it from the inventory. Any character may use any weapon."),
        h3("Enemies"),
        table(["Enemy", "Health", "Damage", "Coins", "XP", "Special"], [
            ("Frog", 20, 5, 3, 10, "-"), ("Snake", 40, 10, 6, 20, "30% chance of 5 poison damage"),
            ("Tiger", 70, 20, 12, 35, "Hits hardest"), ("Temple Guardian", 100, 15, 30, 60, "Final boss")],
            [95, 45, 50, 40, 30, 250]),
        h3("Fighting"),
        two(["Choice", "What happens"], [
            ("1. Attack", "You hit for 10, plus your weapon bonus. A surviving enemy hits back"),
            ("2. Use Item", "Heal, then the enemy hits back. Cancelling costs nothing"),
            ("3. Escape", "70% success with no reward. If it fails, the enemy hits you")]),
        text("Damage you take = enemy damage - armor - 5 if you are a Warrior. Poison ignores both. Example: a Tiger "
             "hits a Warrior in Basic Armor for 20 - 3 - 5 = 12."),
        h3("Quests"),
        table(["Quest", "How to complete", "Needs first", "Reward"], [
            ("Q1 Find the Clue", "Solve a Ruins riddle", "-", "10 coins, 20 XP"),
            ("Q2 Obtain Temple Key", "Find the key: even number in the Cave, or Ruins loot", "Q1", "15 coins, 30 XP"),
            ("Q3 Defeat the Tiger", "Defeat a Tiger in the Forest within 3 days", "Q1", "20 coins, 40 XP"),
            ("Q4 Enter the Lost Temple", "Defeat the Temple Guardian", "Q1, Q2, Q3", "50 coins")],
            [125, 195, 75, 115]),
        text("A quest is Locked, Available, In Progress, Completed or Failed. Q3 fails if you are late, and you can "
             "restart it from the journal. Days only pass when you choose 'Advance one day'."),
        h3("Levels"),
        text("Every 100 XP gives a new level: maximum health +10 and you heal 10."),
        h3("Tips to win"),
        two(["Tip", "Why"], [
            ("Solve riddles first", "Safe coins, potions and the key"),
            ("Buy a weapon and armor and equip both", "A Tiger is dangerous with bare hands"),
            ("Heal before your health is low", "The Tiger hits hard"),
            ("Escape if you are not ready", "You lose nothing but the reward")], 210),
    ]


def code_explained():
    story = [
        PageBreak(),
        h1("Part 4: What every code file is for"),
        text("Stage 1 was one file. Stage 2 splits the work so that each file has one job."),
        code("QuestHub/Stage2/\n  Program.cs      starts the game\n  Game.cs         main menu: decides who does what\n"
             "  SelfCheck.cs    tests the rules\n  UI/             reads typing, prints results\n"
             "  Services/       applies the game rules\n  Models/         the things in the game"),
        text("A restaurant comparison: Program.cs opens the door, Game.cs is the waiter, UI is the menu and the "
             "talking, Services is the kitchen, and Models are the ingredients."),
    ]

    def file(name, purpose, rows):
        story.extend([h3(name), text(purpose), two(["Part", "Purpose"], rows)])

    file("Program.cs", "The entry point.", [
        ("--check", "Runs SelfCheck and returns 0 (all passed) or 1"),
        ("a number such as 7", "Used as the seed so random numbers repeat"),
        ("new Game(seed).Run()", "Creates the game and starts it")])
    file("Game.cs", "Coordinates the menu. The detailed rules live in the services.", [
        ("Game(seed)", "Creates the random source, clock, services and combat screen"),
        ("Run", "Prints the title, creates the player, loops over the main menu"),
        ("CreatePlayer", "Asks for name and character type"),
        ("Explore", "Roll, apply rules, bonus pouch, possible fight, show health and coins"),
        ("ExploreRuins", "Riddle, then clue or loot, or trap damage"),
        ("EnterGate", "Uses the key, checks quests, starts the Guardian fight, ends the game on victory"),
        ("AfterAction", "Checks defeat, updates quests, announces the 50-coin milestone"),
        ("ShowStatus", "Prints everything about the player")])
    story.append(h2("Models: the things in the game"))
    file("Models/Basics.cs", "Small shared types.", [
        ("enums", "Fixed lists of choices: CharacterType, ItemCategory, QuestStatus, CombatAction, "
                  "CombatOutcome, Location"),
        ("records", "Small data holders: QuestReward, MarketCondition, CombatResult"),
        ("IAttackable", "Anything with a name and health that can take damage"),
        ("IUsable", "Anything that can be used, with TryUse")])
    file("Models/Player.cs", "The hero. Only this class changes its own health, coins and XP.", [
        ("Constructor", "Rejects a blank name, unknown type, bad health or negative coins"),
        ("Level, AttackPower", "Calculated from XP and the equipped weapon"),
        ("TakeDamage, Heal", "Keep health between 0 and the maximum"),
        ("ReceiveAttack", "Applies armor and the Warrior ability; poison ignores them"),
        ("EarnCoins, SpendCoins", "Coins can never become negative"),
        ("EarnExplorationCoins", "Adds the Ranger bonus"),
        ("GainXp", "Levels up: maximum health +10"),
        ("UseItem", "Checks ownership, uses the item through IUsable, removes one")])
    file("Models/Items.cs", "What each item is.", [
        ("Item (abstract)", "Name, category and price shared by every item"),
        ("Consumable", "Food and potions; TryUse heals, Healer bonus on potions"),
        ("KeyItem", "The Temple Key"),
        ("EquipmentItem, Weapon, Armor", "Gear with an attack bonus or defence"),
        ("ItemCatalogue", "One object for each item, plus the shop list ForSale (a Dictionary)")])
    file("Models/Inventory.cs", "The bag and the equipment slots.", [
        ("InventoryEntry", "One line in the bag: ID, item, quantity"),
        ("Add, Remove, Owns", "Stack the same item; remove the line at zero; IDs never reused"),
        ("Search", "By ID number or part of the name, ignoring capitals"),
        ("Equipment", "One weapon slot and one armor slot; a new item replaces the old")])
    file("Models/Enemies.cs", "The opponents.", [
        ("Enemy (abstract)", "Health, damage, rewards, TakeDamage and a virtual Attack"),
        ("Frog", "Uses the normal attack"),
        ("Snake, Tiger, TempleGuardian", "Override Attack with their own behaviour or message")])
    file("Models/Quests.cs", "Quests and their rules.", [
        ("Quest.Start", "Only from Not Started or Failed; records start date and deadline"),
        ("Quest.CheckExpiry", "Past the deadline means Failed"),
        ("Quest.Complete", "Only while In Progress; records the date and reward, so it pays once"),
        ("QuestJournal", "Holds the four quests, checks prerequisites, gives the status text")])

    story.append(h2("Services: the rules (no printing or typing here)"))
    file("Services/Abstractions.cs", "Interfaces so that randomness and dates can be controlled in tests.", [
        ("IRandomSource, RandomSource", "Random numbers, with an optional seed"),
        ("IClock, GameClock", "Today's game date; AdvanceDay moves it forward"),
        ("ICombatService", "What any combat engine must offer")])
    file("Services/ExplorationService.cs", "Forest, Cave, Ruins and gate rules.", [
        ("Explore", "Parity rules, penalties, injury, key in the Cave"),
        ("IsBonusNumber, ResolveBonus", "The bonus pouch"),
        ("RollEncounter", "40% chance of a Frog, Snake or Tiger"),
        ("RuinsLoot", "Coins, potion or key"),
        ("TryOpenGate, CanEnterTemple", "Consume the key; require Q1 to Q3"),
        ("Visited, Unlocked", "HashSets, so a place is stored once")])
    file("Services/CombatService.cs", "One combat engine for all enemies.", [
        ("PlayerAttack", "Damages the enemy; returns damage and whether it was defeated"),
        ("EnemyAttack", "Calls the enemy's own Attack, then Player.ReceiveAttack"),
        ("TryEscape", "70% success"),
        ("AwardVictory", "Pays coins and XP once for each enemy")])
    file("Services/ShopService.cs", "Village rules.", [
        ("TryEnter", "Takes the 5-coin fee if you can pay"),
        ("PickMarket, Price", "Normal, discount or higher prices"),
        ("TryBuy", "Checks the money, then adds items to the bag")])
    file("Services/QuestService.cs", "Quest progress.", [
        ("Start", "Starts a quest if the earlier ones are completed"),
        ("TryComplete", "Completes it and pays the reward"),
        ("Update", "Fails late quests, starts the key quest, completes it if you own the key"),
        ("EnemyDefeated", "A Tiger beaten in the Forest completes Q3")])

    story.append(h2("UI and checks"))
    file("UI/Screens.cs", "Everything the player sees apart from the main menu.", [
        ("Input", "Text, Number (repeats until valid), Confirm, Show"),
        ("CombatScreen", "The fight loop and choosing a healing item"),
        ("InventoryScreen", "Search, use, equip, unequip"),
        ("ShopScreen", "Item list, quantity, receipt"),
        ("JournalScreen", "Quest list, restart the Tiger quest, advance a day")])
    file("SelfCheck.cs", "Checks rules for the player, combat, quests, world and shop.", [
        ("FixedRandom", "A pretend random source that gives predictable values"),
        ("Check", "Prints PASS or FAIL")])
    story.append(text("QuestHub.Stage2.csproj holds the project settings (.NET 10). The bin and obj folders are build "
                      "output and can be ignored."))
    return story


def together():
    return [
        h1("Part 5: How the files work together"),
        h3("Buying Food"),
        code("Game.Run                 you press 3\n -> ShopScreen.Show      asks item and quantity        (UI)\n"
             " -> ShopService.TryBuy   works out the total           (Service)\n"
             " -> Player.SpendCoins    takes the coins               (Model)\n"
             " -> Inventory.Add        stores the Food               (Model)\n"
             " -> ShopScreen           prints the receipt            (UI)"),
        h3("Fighting"),
        code("Game.Explore\n -> ExplorationService.RollEncounter    creates a Tiger\n"
             " -> CombatScreen.Fight                  asks Attack / Item / Escape\n"
             " -> CombatService.PlayerAttack          Enemy.TakeDamage\n"
             " -> CombatService.EnemyAttack           Tiger.Attack -> Player.ReceiveAttack\n"
             " -> CombatService.AwardVictory          coins and XP\n"
             " -> QuestService.EnemyDefeated          completes Q3"),
        h2("OOP ideas to show your trainer"),
        table(["Idea", "Where", "In simple words"], [
            ("Class and object", "Player, new Player(name, type)", "A blueprint and a real thing made from it"),
            ("Encapsulation", "Health { get; private set; }", "Others can read it; only Player changes it"),
            ("Inheritance", "Tiger : Enemy", "A Tiger gets everything an Enemy has"),
            ("Polymorphism", "Attack overridden by enemies", "Same call, different behaviour"),
            ("Abstraction", "abstract class Item", "You create only specific kinds of item"),
            ("Interface", "IUsable, IAttackable", "Code depends on what something can do"),
            ("Composition", "Player has Inventory, Equipment, Journal", "A big object built from smaller ones"),
            ("Enum", "QuestStatus", "A fixed set of named choices"),
            ("Record", "QuestReward", "Small data that does not change"),
            ("Tuple", "(Damage, Defeated)", "Return two values"),
            ("Nullable", "DateOnly?, Weapon?", "May have no value yet"),
            ("Single responsibility", "ShopService vs ShopScreen", "Rules and screen are separate"),
            ("Dependency inversion", "IRandomSource", "Real or fixed random numbers can be supplied")],
            [110, 175, 225]),
        h2("Experiments (change, run, undo)"),
        two(["Change", "What to watch"], [
            ("Tiger health 70 to 30 in Enemies.cs", "How many attacks does it now take?"),
            ("EntryFee 5m to 0m in ShopService.cs", "Which message changes?"),
            ("Escape chance 70 to 100 in CombatService.cs", "Can you ever fail to escape?"),
            ("Run --check after each change", "Which checks fail, and why?")], 220),
        h2("Trainer questions"),
        two(["Question", "Short answer"], [
            ("Why split into many files?", "Each is easier to read, test and change"),
            ("Why is Enemy abstract?", "There is no plain enemy, only specific kinds"),
            ("What is the difference between virtual and override?",
             "virtual allows replacing a method; override replaces it"),
            ("Why do services not use Console?", "So the rules can be tested without typing"),
            ("Why IRandomSource?", "Tests need predictable results"),
            ("How is a quest paid only once?", "Complete works only while the quest is In Progress"),
            ("Why DateOnly?", "Quests care about days, not times"),
            ("Interface or abstract class?", "An abstract class shares code; an interface states abilities")], 220),
    ]


def build():
    seed, phases = find_journey()
    riddle = [("Arya"), "1"]
    errors = demo(seed, [], ["", "Arya", "5", "1", "x", "8", "9", "n"])
    deadline = demo(seed, riddle + ["7", "<riddle>"], ["6", "1", "2", "2", "2", "2", "3"])

    story = [Paragraph("QuestHub Stage 2: The Lost Temple", styles["Title"]),
             text("A study guide: understand the game, play it, and learn what each code file does."),
             table(["Part", "Contents"], [(1, "The game, explained simply"), (2, "How to run it"),
                                          (3, "A guided play-through and extra tests"), (4, "What every code file is for"),
                                          (5, "How the files work together, OOP ideas, practice"),
                                          (6, "Full source code")], [60, 450])]
    story += game_explained()

    story += [
        h1("Part 2: How to run it"),
        text("Open a terminal in VS Code (Terminal, then New Terminal) and go to the Stage2 folder."),
        code("cd QuestHub\\Stage2          # from the project folder\n"
             "dotnet run -- --check     # rule checks\n"
             "dotnet run                # normal random game\n"
             f"dotnet run -- {seed:<12}# the repeatable game used in Part 3"),
        text("If your terminal is already in the Stage2 folder, skip the cd line. Ctrl+C stops the game."),

        PageBreak(),
        h1(f"Part 3: Guided play-through with seed {seed}"),
        code(f"dotnet run -- {seed}"),
        text("Start a fresh game and type the keys in order, pressing Enter after each. The same keys give the same "
             "result. One different key changes the later numbers; if that happens, restart, or just play on using "
             "your own judgement. The grey boxes were captured from a real run. Repeated main menus are removed and "
             "long output is shortened. Quest dates will show the day you play."),
    ]
    for index, (title, keys, output, explanation) in enumerate(phases, start=1):
        typed = "  ".join(f"[{k}]" if k else "[Enter]" for k in keys)
        story += [h3(f"Step {index}: {title}"), text("Type in this order:"), code(typed_wrap(typed)),
                  code(tidy(output)), text("In the code: " + explanation)]

    story += [
        h2("Extra test 1: wrong input"),
        text("In a new game with the same seed: press Enter at the name, then Arya, 5 (not a valid character), 1, "
             "x, 8 (no key yet), 9, n."),
        code(tidy(errors, 70)),
        h2("Extra test 2: a missed deadline"),
        text("In a new game with the same seed: Arya, 1, 7, answer the riddle correctly. Then 6, 1 (start the Tiger "
             "quest), press 2 four times, then 3."),
        code(tidy(deadline, 60)),
        h2("More things to try"),
        two(["Try", "Expected"], [
            ("Escape from a fight", "No reward, or the enemy hits if it fails"),
            ("Use a potion at full health", "Refused, potion kept"),
            ("Buy more than you can afford", "Refused, coins unchanged"),
            ("Equip Food", "That item cannot be equipped"),
            ("Play as Ranger, then Healer", "Different coins and healing")], 210),
    ]
    story += code_explained()
    story += together()

    story += [PageBreak(), h1("Part 6: Full source code")]
    files = ["Program.cs", "Game.cs", "Models/Basics.cs", "Models/Player.cs", "Models/Items.cs",
             "Models/Inventory.cs", "Models/Enemies.cs", "Models/Quests.cs", "Services/Abstractions.cs",
             "Services/ExplorationService.cs", "Services/CombatService.cs", "Services/ShopService.cs",
             "Services/QuestService.cs", "UI/Screens.cs", "SelfCheck.cs"]
    for name in files:
        lines = (STAGE / name).read_text(encoding="utf-8-sig").splitlines()
        story += [h3(name), code("\n".join(f"{i:>3}  {line}" for i, line in enumerate(lines, 1)))]

    def footer(canvas, doc):
        canvas.setFont("Helvetica", 8)
        canvas.drawRightString(A4[0] - 40, 25, f"Stage 2 study guide - page {doc.page}")

    target = STAGE / "Stage2_Study_Guide.pdf"
    SimpleDocTemplate(str(target), pagesize=A4, leftMargin=40, rightMargin=40, topMargin=40, bottomMargin=40,
                      title="QuestHub Stage 2 Study Guide").build(
        [item for part in story for item in (part, Spacer(1, 3))], onFirstPage=footer, onLaterPages=footer)
    print("seed", seed)
    print("created", target.relative_to(ROOT))
    for title, keys, output, _ in phases:
        print(f"\n##### {title}: {keys}\n{tidy(output)}")
    print("\n##### errors\n" + tidy(errors, 70))
    print("\n##### deadline\n" + tidy(deadline, 60))


def typed_wrap(typed, width=100):
    lines, current = [], ""
    for token in typed.split("  "):
        if current and len(current) + len(token) + 2 > width:
            lines.append(current)
            current = ""
        current = f"{current}  {token}" if current else token
    return "\n".join(lines + [current])


build()
