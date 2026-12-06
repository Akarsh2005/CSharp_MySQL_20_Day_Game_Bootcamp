"""Builds QuestHub/Stage4/Stage4_Study_Guide.pdf with API answers captured from a live run.

First:  QuestHub/Stage4/setup.ps1  and  dotnet build QuestHub/Stage4/QuestHub.slnx
Then:   python tools/make_stage4_pdf.py
The run creates one player called Guide-xxxxxx in your database.
"""
import json
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid
from html import escape
from pathlib import Path

sys.dont_write_bytecode = True

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.platypus import PageBreak, Paragraph, Preformatted, SimpleDocTemplate, Spacer, Table, TableStyle

ROOT = Path(__file__).resolve().parent.parent
STAGE = ROOT / "QuestHub" / "Stage4"
DLL = STAGE / "Api" / "bin" / "Debug" / "net10.0" / "QuestHub.Api.dll"
DOTNET = shutil.which("dotnet") or r"C:\Program Files\dotnet\dotnet.exe"
BASE = "http://localhost:5081"


def call(method, path, body=None):
    request = urllib.request.Request(BASE + path, method=method, headers={"Content-Type": "application/json"},
                                     data=None if body is None else json.dumps(body).encode())
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            return response.status, json.loads(response.read() or b"null")
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read() or b"null")


def capture():
    """Starts the API, makes a few calls and returns (title, request, answer) text."""
    process = subprocess.Popen([DOTNET, str(DLL), "--urls", BASE, "--environment", "Development"],
                               cwd=STAGE / "Api", stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    steps = []
    try:
        for _ in range(60):
            time.sleep(0.5)
            try:
                call("GET", "/api/players/0")
                break
            except OSError:
                pass

        def step(title, method, path, body=None):
            status, answer = call(method, path, body)
            if isinstance(answer, dict):
                answer.pop("traceId", None)
                answer.pop("type", None)
            request = f"{method} {path}" + ("" if body is None else f"\n{json.dumps(body)}")
            text = json.dumps(answer, indent=1)
            lines = text.split("\n")
            if len(lines) > 22:
                text = "\n".join(lines[:20] + ["   ... shortened ..."])
            steps.append((title, request, f"{status}\n{text}"))
            return answer

        name = "Guide-" + uuid.uuid4().hex[:6]
        player = step("Create a player", "POST", "/api/players", {"name": name, "characterType": "Warrior"})
        url = f"/api/players/{player['id']}"
        asked = step("Ask for a riddle", "POST", url + "/explore", {"location": "AncientRuins"})
        riddle = asked["riddle"]
        step("Answer it", "POST", url + "/explore",
             {"location": "AncientRuins", "answer": riddle["a"] * riddle["b"]})
        step("Claim the quest reward", "POST", url + "/quests/Q1/complete")
        step("Claim it again: business-rule conflict", "POST", url + "/quests/Q1/complete")
        step("Buy food", "POST", url + "/inventory", {"itemName": "Food", "quantity": 2})
        step("Inventory", "GET", url + "/inventory")
        step("Invalid request", "POST", url + "/inventory", {"itemName": "Food", "quantity": 0})
        step("Missing resource", "GET", "/api/players/999999")
        step("History", "GET", url + "/history?take=2")
        step("Analytics", "GET", url + "/analytics")
        return steps
    finally:
        process.kill()


styles = getSampleStyleSheet()
BODY = styles["BodyText"]
CELL = ParagraphStyle("cell", parent=BODY, fontSize=8.5, leading=11)
CODE = ParagraphStyle("code", fontName="Courier", fontSize=7.5, leading=9.5, backColor=colors.HexColor("#F2F4F7"),
                      borderPadding=5, leftIndent=5, spaceBefore=6, spaceAfter=10)


def text(value):
    return Paragraph(escape(value), BODY)


def h1(value):
    return Paragraph(escape(value), styles["Heading1"])


def h2(value):
    return Paragraph(escape(value), styles["Heading2"])


def code(value):
    return Preformatted(value, CODE, maxLineLength=108, newLineChars="")


def table(header, rows, first=150):
    columns = len(header)
    widths = [first] + [(510 - first) / (columns - 1)] * (columns - 1)
    data = [[Paragraph(f"<b>{escape(h)}</b>", CELL) for h in header]]
    data += [[Paragraph(escape(str(c)), CELL) for c in row] for row in rows]
    result = Table(data, colWidths=widths, repeatRows=1)
    result.setStyle(TableStyle([("GRID", (0, 0), (-1, -1), 0.5, colors.HexColor("#B8C2CC")),
                                ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#DCE6F0")),
                                ("VALIGN", (0, 0), (-1, -1), "TOP")]))
    return result


def between(path, start, end):
    lines = (STAGE / path).read_text(encoding="utf-8-sig").splitlines()
    first = next(i for i, line in enumerate(lines) if start in line)
    last = next(i for i in range(first, len(lines)) if end in lines[i])
    indent = len(lines[first]) - len(lines[first].lstrip())
    return "\n".join(line[indent:] for line in lines[first:last + 1])


def build():
    steps = capture()
    story = [
        Paragraph("QuestHub Week 4: Saving the Adventure", styles["Title"]),
        h1("1. What Week 4 adds, simply"),
        text("Until Week 3, closing the game lost everything. Now MySQL remembers it. Week 4 also adds a web API, so "
             "another program can create players and play through HTTP requests. The game rules are the same."),
        table(["Word", "In plain words"], [
            ("MySQL", "The database: tables that keep data after the program closes"),
            ("EF Core", "A translator between C# objects and table rows"),
            ("Migration", "A recorded step that creates or changes the tables"),
            ("Transaction", "All the changes happen, or none of them"),
            ("API", "A way for programs to ask the game to do things over HTTP"),
            ("DTO", "The exact shape of data sent to or from the API"),
            ("MySQL service", "MySQL runs in the background on Windows (service MySQL84, port 3306)"),
            ("User secrets", "Keeps passwords outside the source code")]),
        h2("The picture"),
        code("You  ->  Console game  --\\\n                           >--  Core (rules)  <--  Data (EF Core)  <-->  MySQL\n"
             "Swagger -> Web API  -----/"),
        h1("2. Set up and run"),
        text("Check that the MySQL84 service is running (Get-Service MySQL84). Open a PowerShell terminal in VS Code, then:"),
        code("cd QuestHub\\Stage4\n./setup.ps1                      # once; asks for the MySQL root password\n"
             "dotnet run --project Console     # play\ndotnet run --project Api         # http://localhost:5080/swagger\n"
             "dotnet test QuestHub.slnx        # all tests"),
        h2("Prove that progress is saved"),
        table(["Step", "Do this"], [
            ("1", "Run the console game, enter a new name and choose a character"),
            ("2", "Choose 7 and answer the riddle, then 3 and buy something"),
            ("3", "Choose 5 and write down health, coins, XP and items"),
            ("4", "Choose 11, then y"),
            ("5", "Run it again with the same name. Choose 5: the values match")], 50),
        PageBreak(),
        h1("3. Using the API (captured from a live run)"),
        text("In Swagger, open an endpoint, press 'Try it out', fill it in and press Execute. Your ids and random "
             "values will differ."),
    ]
    for title, request, answer in steps:
        story += [h2(title), code(request), code(answer)]
    story += [
        table(["Code", "Meaning"], [("200", "Done"), ("201", "Created"), ("400", "The request is wrong"),
                                    ("404", "No such thing"), ("409", "A game rule says no"),
                                    ("500", "Unexpected failure; details stay in the server log")], 60),
        PageBreak(),
        h1("4. What each code file is for"),
        table(["File", "Purpose"], [
            ("Core/Models, Core/Services", "The Week 3 game rules, now with save and restore methods"),
            ("Core/Services/GameSession.cs", "One player's game. Console and API both call it"),
            ("Core/Persistence/GameState.cs", "The snapshot of a game and the IGameStore interface"),
            ("Data/Entities.cs", "One class for each table"),
            ("Data/QuestHubDbContext.cs", "Keys, constraints, indexes, relationships, seed data"),
            ("Data/EfGameStore.cs", "Loads and saves a game in one transaction"),
            ("Data/Setup.cs", "Finds the connection string"),
            ("Data/Migrations", "InitialCreate and AddTreasureShield"),
            ("Console/Game.cs", "Menu; saves after each action"),
            ("Console/UI", "Screens from Week 3"),
            ("Api/Program.cs", "Registers services and maps errors to status codes"),
            ("Api/Controllers/PlayersController.cs", "Routes and input checks only"),
            ("Api/Services/GameServices.cs", "Load, apply rules, save"),
            ("Api/Contracts.cs", "Request and response DTOs"),
            ("Tests", "Rules without a database"),
            ("IntegrationTests", "Real HTTP and a temporary database")], 200),
        h2("Follow one purchase through the code"),
        code("POST /api/players/1/inventory\n -> PlayersController.Buy          checks the input\n"
             " -> InventoryService.BuyAsync      loads the game\n -> GameSession.EnterVillage, Buy  applies the rules\n"
             " -> EfGameStore.SaveAsync          one transaction\n      Players, PlayerInventory, PlayerQuests\n"
             "      AdventureEvents\n      COMMIT\n -> PurchaseResponse               200"),
        h2("The transaction"),
        code(between("Data/EfGameStore.cs", "await db.SaveChangesAsync(token);                  // step 1",
                     "await transaction.CommitAsync(token);              // both")),
        text("If anything throws before CommitAsync, the transaction is disposed and everything is rolled back. The "
             "integration tests force a failure between the two steps and check that nothing changed."),
        h1("5. The database"),
        table(["Table", "Keeps", "Protection"], [
            ("Players", "Stats and game state", "Unique name; health and coin checks"),
            ("Items / Quests / Enemies", "Definitions", "Unique names"),
            ("QuestPrerequisites", "Which quest unlocks which", "Two-column key"),
            ("PlayerInventory", "Quantities", "One row per player and item"),
            ("PlayerQuests", "Status and dates", "One row per player and quest"),
            ("QuestRewardClaims", "Paid rewards", "A second claim is impossible"),
            ("PlayerLocations", "Visited places", "One row each"),
            ("AdventureEvents", "History", "Unique sequence per player"),
            ("CombatHistory", "Battles", "Linked to enemy and event")]),
        text("Practise SQL with ./sql/run.ps1 followed by 01_schema.sql, 02_crud.sql, 03_joins_and_totals.sql and "
             "04_transactions.sql."),
        h1("6. Tests, change requests and questions"),
        text("Unit tests check rules in memory. Integration tests start the API against a temporary database, then "
             "delete it. The Treasure Shield shows a full change request: rule, migration, unit and integration tests."),
        table(["Question", "Short answer"], [
            ("Why is Core separate?", "Rules are written once and tested without a database"),
            ("What is a migration?", "A versioned change to the database schema"),
            ("How is a half purchase prevented?", "One transaction; no commit means rollback"),
            ("How is a double reward prevented?", "Status check, plus a primary key on claims"),
            ("What is the Version column?", "It stops an old copy overwriting newer progress"),
            ("Why DTOs?", "To control what clients send and see"),
            ("400, 404 or 409?", "Bad input; not found; rule conflict"),
            ("Where is the password?", "In user secrets, outside the project folder"),
            ("Why two database accounts?", "The running game cannot change tables")], 200),
        text("For the demonstration script and Git steps, see CAPSTONE.md. For every endpoint, see API.md."),
    ]

    def footer(canvas, doc):
        canvas.setFont("Helvetica", 8)
        canvas.drawRightString(A4[0] - 40, 25, f"Week 4 study guide - page {doc.page}")

    target = STAGE / "Stage4_Study_Guide.pdf"
    SimpleDocTemplate(str(target), pagesize=A4, leftMargin=40, rightMargin=40, topMargin=40, bottomMargin=40,
                      title="QuestHub Week 4 Study Guide").build(
        [item for part in story for item in (part, Spacer(1, 3))], onFirstPage=footer, onLaterPages=footer)
    print("created", target.relative_to(ROOT))
    for title, request, answer in steps:
        print(f"## {title}: {answer.splitlines()[0]}")


build()
