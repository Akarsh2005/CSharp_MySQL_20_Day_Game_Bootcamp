"""Builds QuestHub/QuestHub_Run_Tutorial.pdf: how to run and try every stage.

Run from anywhere: python tools/make_tutorial_pdf.py   (needs reportlab)
The keys and results were captured from real runs: Stage 1 with seed 9, Stages 2 to 4 with seed 1.
"""
from pathlib import Path
from xml.sax.saxutils import escape

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.platypus import (CondPageBreak, KeepTogether, PageBreak, Paragraph, Preformatted,
                                SimpleDocTemplate, Spacer, Table, TableStyle)

ROOT = Path(__file__).resolve().parent.parent
OUTPUT = ROOT / "QuestHub" / "QuestHub_Run_Tutorial.pdf"
PROJECT = r"C:\Users\91850\OneDrive\Documents\Desktop\teju\CSharp_MySQL_20_Day_Game_Bootcamp"

BLUE = colors.HexColor("#1f4e79")
LIGHT = colors.HexColor("#eaf1f8")
GREY = colors.HexColor("#f2f2f2")

styles = getSampleStyleSheet()
TITLE = ParagraphStyle("title", parent=styles["Title"], textColor=BLUE, fontSize=22)
H1 = ParagraphStyle("h1", parent=styles["Heading1"], textColor=BLUE, fontSize=16, spaceBefore=4)
H2 = ParagraphStyle("h2", parent=styles["Heading2"], textColor=BLUE, fontSize=12)
BODY = ParagraphStyle("body", parent=styles["BodyText"], fontSize=10, leading=14)
CELL = ParagraphStyle("cell", parent=BODY, fontSize=9, leading=12)
HEAD = ParagraphStyle("head", parent=CELL, fontName="Helvetica-Bold", textColor=colors.white)
CODE = ParagraphStyle("code", fontName="Courier", fontSize=8.5, leading=11.5)
WIDTH = A4[0] - 3.4 * cm


def text(value):
    return Paragraph(value, BODY)


def keys(value):
    """Keys are written in Courier, separated by commas."""
    return Paragraph(", ".join(f'<font name="Courier-Bold">{escape(k.strip())}</font>'
                               for k in value.split("|")), CELL)


def table(header, rows, widths, key_column=None):
    data = [[Paragraph(escape(h), HEAD) for h in header]]
    for row in rows:
        data.append([keys(c) if i == key_column else Paragraph(escape(str(c)), CELL)
                     for i, c in enumerate(row)])
    result = Table(data, colWidths=[w * WIDTH for w in widths], repeatRows=1)
    result.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), BLUE),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, LIGHT]),
        ("GRID", (0, 0), (-1, -1), 0.4, colors.HexColor("#b7c9dc")),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
    ]))
    return result


def code(value):
    box = Table([[Preformatted(value, CODE)]], colWidths=[WIDTH])
    box.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, -1), GREY)]))
    return box


def section(title, *content):
    return [CondPageBreak(4 * cm), Paragraph(title, H2), *content, Spacer(1, 6)]


def steps(rows):
    return table(["#", "Type", "What you should see", "Shows"], rows, [0.07, 0.30, 0.40, 0.23], key_column=1)


def calls(rows):
    return table(["Type", "Expected"], rows, [0.45, 0.55], key_column=0)


def journey(stage):
    """The winning route with seed 1. Stages 3 and 4 differ from Stage 2 in small ways."""
    leave = "8" if stage == 4 else "7"
    rows = [
        ("Arya|1", "Warrior, level 1, coins 10", "Character types"),
        ("6|3", "Q1 In Progress, others Locked", "Quest journal"),
        ("7|6", "Temple Clue, Q1 completed", "Riddle and reward"),
        ("7|40", "Healing Potion", "Ruins loot"),
        ("7|20", "Temple Key, Q2 completed", "Quest chain"),
        ("7|14", "You found 5 coins", "Ruins loot"),
    ]
    if stage >= 3:
        rows.append(("6|2|3", "A new day starts", "Three Ruins rewards a day"))
    rows += [
        ("7|12", "You found 5 coins", ""),
        ("7|49", "STAGE 1 COMPLETE", "50 coin milestone"),
        ("7|42", "Coins 55", ""),
        ("3", "High-demand season: prices up 10%", "Entry fee and market"),
        ("5|1", "Warrior Sword for 19.80", "Weapon"),
        ("3|1", "Basic Armor for 13.20", "Armor"),
        (f"2|3|{leave}", "3 potions for 16.50, then leave the shop. Coins 0.50", "Quantity"),
        ("4|3|Warrior Sword|3|Basic Armor|6", "Both are equipped", "Equipment"),
        ("5", "Weapon and armor are listed", "Player status"),
        ("1", "A Tiger appears", "Random encounter"),
        ("1|1|1", "Q3 completed, level 2, health 86 / 110", "Combat and XP"),
    ]
    guardian = [
        ("8", "The key is used and the Guardian appears", "Locked Gate"),
        ("1|1|1|1|Enter", "VICTORY. Coins 112, health 65 / 110", "Final boss"),
    ]
    numbered = [(i, *row) for i, row in enumerate(rows, 1)]
    ending = [(i, *row) for i, row in enumerate(guardian, len(rows) + 1)]
    return numbered, ending


def reports_and_files():
    analytics = [
        ("9|1", "Five most recent events"),
        ("2", "Enemy statistics: Tiger, 1 win"),
        ("3", "Quest rewards: 45 coins, 90 XP"),
        ("4", "Locations ranked by coins earned"),
        ("6|2", "Filter: battles won"),
        ("7", "Grouped summaries"),
        ("8", "Quests joined with history"),
        ("9", "Deferred query 2, ToList copy 1"),
        ("5|0", "Export, then return to the main menu"),
    ]
    files = [
        ("10|1|Enter", "Two CSV files are written to the reports folder"),
        ("10|2|reports/adventure-history.csv", "Loaded 17 records"),
        ("10|2|nothing.csv", "That file does not exist."),
        ("10|1|reports/adventure-history.csv", "Export failed (a file is not a folder). The game continues"),
    ]
    return analytics, files


def start_page():
    return [
        Paragraph("QuestHub: Run and Try Every Stage", TITLE),
        text("A step by step tutorial for the four stages of the project. Follow one stage at a time."),
        Spacer(1, 8),
        table(["Stage", "Week", "What it adds", "Needs"], [
            ("1", "1", "Treasure Hunt: explore, shop, inventory, reach 50 coins", ".NET 10"),
            ("2", "2", "Lost Temple: characters, combat, equipment, quests", ".NET 10"),
            ("3", "3", "Analytics, files, logging, unit tests", ".NET 10"),
            ("4", "4", "MySQL saving, REST API, integration tests", ".NET 10, MySQL 8.4 service"),
        ], [0.09, 0.09, 0.57, 0.25]),
        Spacer(1, 8),
        Paragraph("How to use this tutorial", H2),
        text("1. In VS Code choose <b>Terminal, New Terminal</b> and copy the command at the start of the stage."),
        text("2. The number after <b>--</b> is a <b>seed</b>. It gives the same random numbers every time."),
        text("3. Type the keys in order from a fresh start. Commas separate each press of Enter. "
             "The word <b>Enter</b> means press Enter without typing."),
        text("4. One extra exploration or riddle changes all later random numbers. If your screen differs, "
             "stop and start again."),
        text("5. To play normally with random results, run the command without <b>-- 1</b> or <b>-- 9</b>."),
        text("6. To stop a program at any time, press <b>Ctrl+C</b>."),
    ]


def stage1():
    heads = ["#", "Type", "What you should see", "Shows"]
    widths = [0.07, 0.22, 0.46, 0.25]
    story = [PageBreak(), Paragraph("Stage 1: The Treasure Hunt", H1),
             code(f"cd {PROJECT}\\QuestHub\\Stage1\ndotnet run -- 9"),
             text("<b>Goal:</b> reach 50 coins while your health stays above 0.")]
    story += section("Part A: Start and menu", table(heads, [
        (1, "Enter", "Name cannot be blank.", "Input validation"),
        (2, "Arya", "Health 100, coins 10.00", "Starting values"),
        (3, "9", "Invalid option.", "Wrong menu choice"),
        (4, "5", "Turns 0, places 0", "Player status"),
        (5, "4|3", "It is empty, then back to the menu", "Empty inventory"),
    ], widths, key_column=1))
    story += section("Part B: Village shop", table(heads, [
        (6, "3", "Entry fee 5. Festival discount: 10% OFF", "Fee and market"),
        (7, "7", "Invalid selection.", "Wrong shop choice"),
        (8, "1", "Asks for a quantity", "Buying Food"),
        (9, "abc", "Please enter a whole number", "Wrong quantity"),
        (10, "1", "Receipt: 1.80, remaining 3.20", "decimal purchase"),
        (11, "2|99", "You cannot afford that.", "Not enough coins"),
        (12, "3", "Back to the main menu", ""),
        (13, "3", "You need 5.00 coins to enter the Village.", "Entry refused"),
    ], widths, key_column=1))
    story += section("Part C: Inventory", table(heads, [
        (14, "4", "ID 1, Food, quantity 1", "ID and quantity"),
        (15, "1|food", "Food is found", "Search by name"),
        (16, "1|1", "Food is found", "Search by ID"),
        (17, "2|Food", "Your health is already full.", "No healing at 100"),
        (18, "2|Map", "You do not own that item.", "Item not owned"),
        (19, "3", "Back to the main menu", ""),
        (20, "6|n", "You stay in the game", "Exit confirmation"),
    ], widths, key_column=1))
    story += section("Part D: Exploring", table(["#", "Type", "Number", "Result", "Coins after"], [
        (21, "1", "46", "Forest, even: you lose (only 3.20 left to lose)", "0.00"),
        (22, "2", "48", "Cave, even: +10", "10.00"),
        (23, "1", "27", "Forest, odd: +5", "15.00"),
        (24, "2", "43", "Cave, odd: -5", "10.00"),
        (25, "1", "96", "Forest, even: -5 and injured, health 90", "5.00"),
    ], [0.07, 0.10, 0.11, 0.55, 0.17], key_column=1))
    story += section("Part E: Heal, bonus and victory", table(heads, [
        (26, "4|2|Food|3", "Health 93, inventory empty", "Used item is removed"),
        (27, "5", "Turns 5, places 2", "Revisits count once"),
        (28, "2", "Number 60, coins 15.00", ""),
        (29, "1", "Number 93, coins 20.00", ""),
        (30, "2", "Number 50, coins 30.00, Bonus pouch", "Bonus event"),
        (31, "50", "+20, coins 50.00, then VICTORY and final status", "Guess and winning"),
    ], widths, key_column=1))
    story += section("Cases this run does not show",
                     text("<b>Wrong bonus guess:</b> play again and type 1 at step 31. You get: No bonus."),
                     text("<b>Defeat:</b> it takes ten injuries. In Program.cs, temporarily change "
                          "<font name='Courier'>static int health = MaxHealth;</font> to "
                          "<font name='Courier'>static int health = 10;</font>, run "
                          "<font name='Courier'>dotnet run -- 9</font>, type Arya and then 1 five times. "
                          "The fifth exploration should defeat you. <b>Change the line back afterwards.</b>"))
    return story


def stage2():
    route, ending = journey(2)
    story = [PageBreak(), Paragraph("Stage 2: The Lost Temple", H1),
             code(f"cd {PROJECT}\\QuestHub\\Stage2\ndotnet run -- 1"),
             text("<b>Goal:</b> collect the clue and the key, defeat the Tiger, open the gate and defeat the Guardian.")]
    story += section("The winning journey", steps(route + ending))
    story += section("Extra cases (start again with: dotnet run)",
                     table(["Case", "Do this", "Expected"], [
                         ("Locked gate", "Type 8 before getting a key", "Explains how to get the key"),
                         ("Wrong riddle", "Type 7, then 0", "A trap takes 10 health"),
                         ("Deadline", "Solve one riddle, then type 6, 1, 2, 2, 2, 2",
                          "The Tiger quest fails. Type 1 to restart it"),
                         ("Escape", "Choose 3 during a fight", "You escape with no reward, or the escape fails"),
                         ("Rule checks", "dotnet run -- --check", "All checks passed."),
                     ], [0.18, 0.40, 0.42]))
    return story


def stage3():
    route, ending = journey(3)
    analytics, files = reports_and_files()
    story = [PageBreak(), Paragraph("Stage 3: Analytics, Files and Tests", H1),
             code(f"cd {PROJECT}\\QuestHub\\Stage3\ndotnet run -- 1"),
             text("Do the parts in order. Winning ends the game, so view analytics <b>before</b> the Guardian.")]
    story += section("A. Play up to the Tiger", steps(route))
    story += section("B. Adventure analytics", calls(analytics))
    story += section("C. Files and errors", calls(files))
    story += section("D. Defeat the Guardian", steps(ending),
                     text("Then type <b>y</b> to export the final report."))
    story += section("E. Log and unit tests",
                     code("Get-Content logs\\questhub.log -Tail 20\ndotnet test ..\\Stage3.Tests"),
                     text("The log shows the details of the failed export. The tests show <b>40 passed</b>."))
    return story


def stage4():
    route, ending = journey(4)
    analytics, files = reports_and_files()
    story = [PageBreak(), Paragraph("Stage 4: MySQL and REST API", H1),
             text("Make sure the <b>MySQL84</b> service is <b>Running</b> (first command), then start the game."),
             code(f"cd {PROJECT}\\QuestHub\\Stage4\nGet-Service MySQL84\ndotnet run --project Console -- 1"),
             text("Setup was already done on this computer. On a new computer run <font name='Courier'>./setup.ps1</font> "
                  "once."),
             text("Use a name that has not been used before. A known name loads that saved game instead. "
                  "Note the <b>player id</b>. Do not quit halfway, or the random numbers start again.")]
    story += section("A1. Play up to the Tiger", steps(route))
    story += section("A2. Adventure analytics", calls(analytics))
    story += section("A3. Files and errors", calls(files))
    story += section("A4. Defeat the Guardian", steps(ending),
                     text("Then type <b>y</b> to export the final report."))
    story += section("B. Prove it was saved", code("dotnet run --project Console -- 1"), calls([
        ("Arya", "Welcome back. The adventure is finished"),
        ("5", "Level 2, coins 112, same weapon and armor"),
        ("6", "The journal is read-only"),
        ("9|2|0", "Tiger and Temple Guardian wins"),
        ("1", "This adventure is already won."),
        ("11|y", "Exit"),
    ]))
    story += section("C. REST API",
                     code("dotnet run --project Api"),
                     text("Open <b>http://localhost:5080/swagger</b>. Pick a call, choose <b>Try it out</b>, fill it "
                          "in and choose <b>Execute</b>. Press Ctrl+C in the terminal when finished."),
                     Spacer(1, 4),
                     table(["Call", "Input", "Expected"], [
                         ("GET /api/players/{id}", "Arya's id", "200 status"),
                         ("GET /api/players/{id}/inventory", "Arya's id", "200 items"),
                         ("GET /api/players/{id}/quests", "Arya's id", "200 journal"),
                         ("GET /api/players/{id}/history", "Arya's id", "200 events"),
                         ("GET /api/players/{id}/analytics", "Arya's id", "200 summary"),
                         ("POST /api/players", '{"name":"Bran","characterType":"Ranger"}', "201. Note Bran's id"),
                         ("POST /api/players/{id}/inventory", 'Bran, {"itemName":"Food","quantity":0}',
                          "400 invalid request"),
                         ("GET /api/players/{id}", "999999", "404 not found"),
                         ("POST /api/players/{id}/quests/{questId}/complete", "Bran, Q4", "409 not allowed yet"),
                         ("POST /api/players/{id}/explore", 'Arya, {"location":"Cave"}', "409 already won"),
                     ], [0.44, 0.36, 0.20]))
    story += section("D. Tests (stop the game and the API first)",
                     code("dotnet test QuestHub.slnx"),
                     text("Expect <b>47 unit tests</b> and <b>21 integration tests</b> to pass."))
    story += section("E. SQL practice",
                     code("./sql/run.ps1 01_schema.sql\n./sql/run.ps1 02_crud.sql\n"
                          "./sql/run.ps1 03_joins_and_totals.sql\n./sql/run.ps1 04_transactions.sql"),
                     text("Run them in this order. They use a separate practice database."))
    story += section("F. When you finish", text("Nothing to stop: MySQL keeps running in the background. Just close the game with option 11."))
    story += section("If something goes wrong", table(["Message", "What to do"], [
        ("Cannot reach the database", "Start the MySQL84 service (services.msc, or Start-Service MySQL84 as administrator)"),
        ("Running scripts is disabled",
         "powershell -ExecutionPolicy Bypass -File ./sql/run.ps1 01_schema.sql"),
        ("A file is in use during build", "Stop the running game or API with Ctrl+C"),
        ("Connection string is not set", "Run ./setup.ps1"),
    ], [0.35, 0.65]))
    return story


def footer(canvas, document):
    canvas.setFont("Helvetica", 8)
    canvas.setFillColor(colors.grey)
    canvas.drawRightString(A4[0] - 1.7 * cm, 1.1 * cm, f"QuestHub tutorial - page {document.page}")


def build():
    document = SimpleDocTemplate(str(OUTPUT), pagesize=A4, leftMargin=1.7 * cm, rightMargin=1.7 * cm,
                                 topMargin=1.5 * cm, bottomMargin=1.7 * cm,
                                 title="QuestHub: Run and Try Every Stage")
    document.build(start_page() + stage1() + stage2() + stage3() + stage4(),
                   onFirstPage=footer, onLaterPages=footer)
    print(OUTPUT)


if __name__ == "__main__":
    build()
