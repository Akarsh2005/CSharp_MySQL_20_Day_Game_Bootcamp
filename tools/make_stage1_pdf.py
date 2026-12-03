"""Builds QuestHub/Stage1/Stage1_Study_Guide.pdf using output captured from real game runs.

Build the game first:  dotnet build QuestHub/Stage1
Then run:              python tools/make_stage1_pdf.py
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
STAGE = ROOT / "QuestHub" / "Stage1"
DLL = STAGE / "bin" / "Debug" / "net10.0" / "QuestHub.Stage1.dll"
DOTNET = shutil.which("dotnet") or r"C:\Program Files\dotnet\dotnet.exe"
SOURCE = (STAGE / "Program.cs").read_text(encoding="utf-8").splitlines()

PROMPT = re.compile(r"(Enter your name: |Choose an option: |Enter quantity \(1-99\): |Item name or ID: |"
                    r"Item name or ID to use: |Guess a number from 1 to 100: |\(y/n\): )$")

# (title, what to type, what the code does)
WALKTHROUGH = [
    ("Start and enter your name", ["Arya"],
     "Main calls ReadName, then ShowHealthAndCoins, then prints the menu inside the while loop."),
    ("Check your status", ["5"],
     "The switch calls ShowStatus. Nothing has changed yet."),
    ("Explore the Forest", ["1"],
     "Explore(Forest, \"Forest\") adds a turn, records the place and compares the parity of a random number."),
    ("Explore the Cave", ["2"], "The same method runs with location 2, so an even number wins. 57 is odd, so you miss, and because it "
     "divides by 3 you are also injured."),
    ("Explore the Forest again", ["1"], "Turns go up, but the Forest is already in the HashSet."),
    ("Explore the Cave again", ["2"], "70 is even, which matches the Cave, so you gain 10 coins."),
    ("Visit the Village and buy 2 Food", ["3", "1", "2", "3"],
     "VisitVillage takes the 5-coin fee, PickMarket chooses prices, Buy checks affordability and AddItem stores "
     "the items. Typing 3 returns."),
    ("Search for and use Food", ["4", "1", "food", "2", "food", "3"],
     "Search ignores capital letters. UseItem heals, lowers the quantity and removes the entry at zero."),
    ("Final status", ["5"], "TotalQuantity adds up the items; visited.Count counts different places."),
    ("Exit", ["6", "y"], "Confirm returns true for y, so playing becomes false and the loop ends."),
]

ERRORS = [
    ("Leave the name blank", ["", "Arya"]),
    ("Type a letter in the menu", ["x"]),
    ("Open an empty inventory", ["4", "3"]),
    ("Type a word as the quantity, then ask for too many", ["3", "1", "two", "99", "3"]),
    ("Try to use an item you do not own", ["4", "2", "Map", "3"]),
    ("Start to exit, then change your mind", ["6", "n"]),
]


def play(seed, steps):
    """Runs the game and returns one transcript per step, with typed text shown."""
    process = subprocess.Popen([DOTNET, str(DLL), str(seed)], stdin=subprocess.PIPE,
                               stdout=subprocess.PIPE, stderr=subprocess.STDOUT)

    def read_to_prompt():
        text = ""
        while True:
            byte = process.stdout.read(1)
            if not byte:
                return text
            text += byte.decode("utf-8", "replace")
            if text.endswith(" ") and PROMPT.search(text):
                return text

    pending = read_to_prompt().replace("\r", "")
    transcripts = []
    for keys in steps:
        shown = ""
        for key in keys:
            # keep only the prompt line from earlier output, unless this is the very first screen
            shown += pending if not transcripts and not shown else pending if shown else pending.split("\n")[-1]
            shown += key + "\n"
            process.stdin.write((key + "\n").encode())
            process.stdin.flush()
            pending = read_to_prompt().replace("\r", "")
        # include the result of the last key, without the next main menu
        shown += pending.split("\n1. Explore Forest")[0].rstrip()
        transcripts.append(shown.strip("\n"))
    process.kill()
    return transcripts


def find_seed():
    """A seed whose walkthrough shows an injury, a purchase and item use, with no bonus prompt."""
    for seed in range(1, 300):
        result = play(seed, [keys for _, keys, _ in WALKTHROUGH])
        text = "\n".join(result)
        if all(marker in text for marker in ("You were injured", "Receipt", "You used Food")) \
                and "Bonus pouch" not in text:
            return seed, result
    raise SystemExit("No suitable seed found")


styles = getSampleStyleSheet()
BODY = styles["BodyText"]
CELL = ParagraphStyle("cell", parent=BODY, fontSize=8.5, leading=11)
CODE = ParagraphStyle("code", fontName="Courier", fontSize=7, leading=9, backColor=colors.HexColor("#F2F4F7"),
                      borderPadding=5, leftIndent=5, spaceBefore=6, spaceAfter=10)


def text(value):
    return Paragraph(escape(value), BODY)


def h1(value):
    return Paragraph(escape(value), styles["Heading2"])


def h2(value):
    return Paragraph(escape(value), styles["Heading3"])


def code(value):
    return Preformatted(value, CODE, maxLineLength=120, newLineChars="")


def table(header, rows, widths):
    data = [[Paragraph(f"<b>{escape(h)}</b>", CELL) for h in header]]
    data += [[Paragraph(escape(str(c)), CELL) for c in row] for row in rows]
    result = Table(data, colWidths=widths, repeatRows=1)
    result.setStyle(TableStyle([("GRID", (0, 0), (-1, -1), 0.5, colors.HexColor("#B8C2CC")),
                                ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#DCE6F0")),
                                ("VALIGN", (0, 0), (-1, -1), "TOP")]))
    return result


def line_of(fragment):
    return next(i for i, line in enumerate(SOURCE, 1) if fragment in line)


def method(signature):
    """The source of one method, copied from Program.cs."""
    start = line_of(signature) - 1
    if "=>" in SOURCE[start] or (start + 1 < len(SOURCE) and SOURCE[start].rstrip().endswith("=>")):
        end = next(i for i in range(start, len(SOURCE)) if SOURCE[i].rstrip().endswith(";"))
    else:
        end = next(i for i in range(start + 1, len(SOURCE)) if SOURCE[i] == "    }")
    return "\n".join(line[4:] for line in SOURCE[start:end + 1])


def build():
    seed, transcripts = find_seed()
    errors = play(seed, [keys for _, keys in ERRORS])

    story = [
        Paragraph("QuestHub Stage 1: The Treasure Hunt", styles["Title"]),
        text("A study guide: understand the code, run it, and explore what it prints."),

        h1("1. The game"),
        text("You start with 100 health and 10 coins. Reach 50 coins to win. If health reaches 0 you lose."),
        table(["Menu option", "What it does"], [
            ("1. Explore Forest", "Odd random number: +5 coins. Even: -5 coins"),
            ("2. Explore Cave", "Even random number: +10 coins. Odd: -5 coins"),
            ("3. Visit Village", "Pay 5 coins, then buy Food or Healing Potion"),
            ("4. View Inventory", "List, search and use items"),
            ("5. View Player Status", "Name, health, coins, items, places, turns"),
            ("6. Exit Game", "Asks you to confirm"),
        ], [140, 370]),
        text("Extra rules: losing on a number divisible by 3 also costs 10 health. On 25, 50, 75 or 100 you guess "
             "a number, and within 10 wins 20 coins. Coins never go below 0 and health stays between 0 and 100."),
        table(["Item", "Price", "Heals"], [("Food", "2.00", "3"), ("Healing Potion", "5.00", "10")], [200, 150, 160]),
        text("Each Village visit picks normal prices, 10% off or 10% more."),

        h1("2. How to run it"),
        text("Open a terminal in the project folder (in VS Code: Terminal, then New Terminal)."),
        code("dotnet --version                              # checks .NET is installed\n"
             "dotnet run --project QuestHub/Stage1          # normal random game\n"
             f"dotnet run --project QuestHub/Stage1 -- {seed:<6}# repeatable game used in this guide"),
        text(f"The number after -- is a seed. With seed {seed}, the same keys give the same random numbers. "
             "Press Ctrl+C to stop the game at any time."),

        h1("3. Map of the code (Program.cs)"),
        table(["Method or part", "Line", "Its one job"], [
            ("Constants and data", line_of("const int MaxHealth"), "Fixed rules and what the game remembers"),
            ("Main", line_of("static void Main"), "Menu loop"),
            ("ReadText / ReadName / ReadNumber", line_of("static string ReadText"), "Get safe input"),
            ("Explore", line_of("static void Explore"), "Parity rules, penalty, injury"),
            ("BonusPouch", line_of("static void BonusPouch"), "Guessing event"),
            ("VisitVillage / PickMarket / Buy", line_of("static void VisitVillage"), "Shop"),
            ("AddItem / Search / ShowItems", line_of("static void AddItem"), "Inventory storage"),
            ("ManageInventory / UseItem", line_of("static void ManageInventory"), "Inventory menu"),
            ("ShowStatus / IsGameOver", line_of("static void ShowStatus"), "Status, victory and defeat"),
        ], [190, 40, 280]),

        h1("4. Flow of the program"),
        code("start\n  ask the name\n  repeat while playing:\n      show menu and read the choice\n"
             "      switch (choice) -> call one method\n      IsGameOver()?  yes -> stop\n  say goodbye"),

        h1("5. Concepts used, with where to find them"),
        table(["Concept", "Example in the game", "Why"], [
            ("int, string, bool, decimal", "health, playerName, playing, coins", "decimal keeps money exact"),
            ("const", "MaxHealth, VillageFee", "Named values that never change"),
            ("if / else", "parity check in Explore", "Decide between outcomes"),
            ("switch", "main menu", "One value, many choices"),
            ("while", "main menu, shop, inventory", "Repeat until the player leaves"),
            ("Methods and return values", "AdjustedPrice returns a decimal", "One job per method"),
            ("Array", "PenaltyMessages", "A fixed set"),
            ("List<T>", "inventory", "Grows and shrinks"),
            ("Dictionary", "Catalogue", "Find price and healing by name"),
            ("HashSet", "visited", "A place counts only once"),
            ("Tuple", "PickMarket returns (Label, Multiplier)", "Return two values"),
            ("Validation", "int.TryParse", "Wrong input gives a message, not a crash"),
        ], [130, 190, 190]),

        h1("6. The important methods"),
        h2("Explore: the core rule"),
        text("number % 2 is 1 for odd and 0 for even. location % 2 is 1 for the Forest (1) and 0 for the Cave (2). "
             "When they are equal, you win."),
        code(method("static void Explore")),
        h2("ReadNumber: safe input"),
        text("The loop only ends when the text is a number inside the allowed range."),
        code(method("static int ReadNumber")),
        h2("Buy: money and affordability"),
        text("Price is adjusted by the market, then multiplied by quantity. Nothing changes if you cannot afford it."),
        code(method("static void Buy")),
        h2("UseItem: checks before acting"),
        text("It refuses if you do not own the item, if several match, or if health is already full."),
        code(method("static void UseItem")),
        h2("IsGameOver"),
        code(method("static bool IsGameOver")),

        PageBreak(),
        h1(f"7. Guided run with seed {seed}"),
        code(f"dotnet run --project QuestHub/Stage1 -- {seed}"),
        text("Follow the steps in order from a fresh start. The grey boxes were captured from a real run. "
             "Before each step, guess what will happen. After the step, the main menu appears again."),
    ]

    for number, ((title, keys, explanation), output) in enumerate(zip(WALKTHROUGH, transcripts), start=1):
        story += [h2(f"Step {number}: {title}"),
                  text("Type: " + ", then ".join(keys)), code(output), text("In the code: " + explanation)]

    story += [h1("8. Try the error cases"),
              text("Restart the game with the same seed and enter these in order. Check that it never crashes.")]
    for (title, keys), output in zip(ERRORS, errors):
        story += [h2(title), text("Type: " + ", then ".join(k if k else "(just Enter)" for k in keys)), code(output)]

    story += [
        h1("9. Watch it with the debugger (VS Code)"),
        table(["Step", "Action"], [
            ("1", "Install the C# Dev Kit extension"),
            ("2", "In Settings, set csharp.debug.console to integratedTerminal so you can type input"),
            ("3", f"Open QuestHub/Stage1/Program.cs, click left of line {line_of('int number = random.Next')} "
                  "to set a breakpoint"),
            ("4", "Press F5 and choose C# if asked. Select the Stage1 project"),
            ("5", "Type your name and choose 1. The program pauses on the breakpoint"),
            ("6", "Press F10 to run one line at a time. Watch number, coins and health in Variables"),
            ("7", "Press F11 to step into a method, and F5 to continue"),
        ], [40, 470]),

        h1("10. Experiments (change, run, undo)"),
        table(["Change", "Predict, then check"], [
            ("VictoryCoins = 20m", "The game is won much sooner"),
            ("Cave reward 10m to 25m", "How many good Cave visits are needed to win?"),
            ("VillageFee = 0m", "Can you enter with no coins?"),
            ("Add a fourth penalty message", "It appears without other changes. Why?"),
            ("number % 3 to number % 2 in the injury check",
             "When does each location injure you now? (Cave: never. Forest: every miss)"),
        ], [230, 280]),

        h1("11. Practice tasks"),
        text("Easy: show the number of turns next to health and coins."),
        text("Medium: add a Torch to the shop that costs 3 coins."),
        text("Challenge: stop the player from exploring more than 20 times."),
        h2("Hints and answers"),
        code('// Easy: in ShowHealthAndCoins\nConsole.WriteLine($"Turns: {turns}");\n\n'
             '// Medium: add ["Torch"] = (3.00m, 0) to Catalogue, print a new shop line,\n'
             '// allow that menu number in VisitVillage, and stop UseItem consuming a Torch.\n\n'
             '// Challenge: at the start of Explore\nif (turns >= 20)\n{\n'
             '    Console.WriteLine("You are too tired to explore.");\n    return;\n}'),

        h1("12. Trainer questions"),
        table(["Question", "Short answer"], [
            ("Why decimal for coins?", "Discounts create fractions and decimal keeps them exact."),
            ("How is odd or even checked?", "With the remainder operator: number % 2."),
            ("Why a HashSet for locations?", "Revisiting must not raise the unique count."),
            ("Why a List for inventory?", "The number of items changes."),
            ("Why a Dictionary for the catalogue?", "Price and healing are looked up by item name."),
            ("How are item IDs kept unique?", "nextItemId only ever increases."),
            ("What stops health going over 100?", "Math.Min(MaxHealth, ...)."),
            ("Why separate methods?", "Each is easier to read, test and change."),
            ("What does static mean here?", "The member belongs to the class, so no object is needed."),
        ], [200, 310]),

        PageBreak(),
        h1("13. Full source with line numbers"),
        code("\n".join(f"{i:>3}  {line}" for i, line in enumerate(SOURCE, 1))),
    ]

    def footer(canvas, doc):
        canvas.setFont("Helvetica", 8)
        canvas.drawRightString(A4[0] - 40, 25, f"Stage 1 study guide - page {doc.page}")

    target = STAGE / "Stage1_Study_Guide.pdf"
    SimpleDocTemplate(str(target), pagesize=A4, leftMargin=40, rightMargin=40, topMargin=40, bottomMargin=40,
                      title="QuestHub Stage 1 Study Guide").build(
        [item for part in story for item in (part, Spacer(1, 3))], onFirstPage=footer, onLaterPages=footer)
    print("seed", seed)
    print("created", target.relative_to(ROOT))
    print("\n\n".join(transcripts))
    print("\n=== error cases ===\n" + "\n\n".join(errors))


build()
