"""Builds the 20 lesson PDFs. Run from anywhere:  python tools/make_pdfs.py"""
import sys
from html import escape
from pathlib import Path

sys.dont_write_bytecode = True

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.platypus import Paragraph, Preformatted, SimpleDocTemplate, Spacer, Table, TableStyle

from week1_content import WEEK1
from week2_content import WEEK2
from week3_content import WEEK3
from week4_content import WEEK4
from extra_week1 import EXTRA1
from extra_week2 import EXTRA2
from extra_week3 import EXTRA3
from extra_week4 import EXTRA4

ROOT = Path(__file__).resolve().parent.parent
styles = getSampleStyleSheet()
BODY = styles["BodyText"]
CELL = ParagraphStyle("cell", parent=BODY, fontSize=8.5, leading=11)
CODE = ParagraphStyle("code", fontName="Courier", fontSize=8, leading=10,
                      backColor=colors.HexColor("#F2F4F7"), borderPadding=5,
                      leftIndent=5, spaceBefore=6, spaceAfter=10)


def text(value, style=BODY):
    return Paragraph(escape(value), style)


def code(value):
    return Preformatted(value, CODE, maxLineLength=105, newLineChars="")


def table(header, rows, widths):
    data = [[Paragraph(f"<b>{escape(h)}</b>", CELL) for h in header]]
    data += [[text(c, CELL) for c in row] for row in rows]
    result = Table(data, colWidths=widths, repeatRows=1)
    result.setStyle(TableStyle([
        ("GRID", (0, 0), (-1, -1), 0.5, colors.HexColor("#B8C2CC")),
        ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#DCE6F0")),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
    ]))
    return result


def build(week, day, lesson):
    folder = ROOT / f"Week{week}" / f"Day{day}"
    source = (folder / "Program.cs").read_text(encoding="utf-8")
    target = folder / f"Week{week}_Day{day}_Notes.pdf"
    heading = lambda title: Paragraph(escape(title), styles["Heading2"])

    story = [
        Paragraph(escape(f"Week {week}, Day {day}: {lesson['title']}"), styles["Title"]),
        heading("1. Goal"), text(lesson["goal"]),
        heading("2. Concepts"),
        table(["Idea", "In plain words"], lesson["concepts"], [120, 390]),
        heading("3. Syntax"), code(lesson["syntax"]),
        heading("Learn it with examples"),
        text("These are SQL examples. Open a MySQL prompt (see QuestHub/Stage4/README.md), choose the "
             "questhub_sql database, predict the output, then run each one."
             if (week, day) == (4, 1) else
             "Try each example on its own: replace the contents of a practice project's Program.cs "
             "with it, predict the output, then run it."),
    ]
    examples = (EXTRA1, EXTRA2, EXTRA3, EXTRA4)[week - 1][day - 1]
    for number, (title, explanation, snippet, result) in enumerate(examples, start=1):
        story += [Paragraph(escape(f"Example {number}: {title}"), styles["Heading3"]),
                  text(explanation), code(snippet), text("Output:"), code(result)]
    story += [
        heading("4. Code walkthrough (Program.cs)"),
        table(["Part", "What it does"], lesson["walk"], [120, 390]),
        heading("5. Run it"),
        code(f"cd Week{week}/Day{day}\ndotnet run"),
        heading("6. Expected output"),
        text(f"Input used: {lesson['input']}. Random values will differ on your run."),
        code(lesson["output"]),
        heading("7. Common errors"),
        table(["What you see", "Cause", "Fix"], lesson["errors"], [200, 150, 160]),
        heading("8. Practice tasks (try before reading the answers)"),
    ]
    story += [text(f"{level}: {task}") for level, task, _ in lesson["practice"]]
    story += [heading("9. Trainer questions")]
    story += [table(["Question", "Short answer"], lesson["qa"], [200, 310])]
    story += [heading("10. Where this appears in QuestHub"), text(lesson["game"])]
    story += [heading("11. Study plan (about 3 hours)")]
    story += [table(["Time", "Activity"], [
        ("45 min", "Read these notes"),
        ("45 min", "Type the code yourself and run it"),
        ("30 min", "Change it, break it and use the debugger"),
        ("45 min", "Do the practice tasks"),
        ("15 min", "Explain the day aloud without notes"),
    ], [80, 430])]
    story += [heading("12. Practice answers")]
    for level, _, answer in lesson["practice"]:
        story += [text(level), code(answer)]
    story += [heading("13. Full source of Program.cs"), code(source)]

    def footer(canvas, doc):
        canvas.setFont("Helvetica", 8)
        canvas.drawRightString(A4[0] - 40, 25, f"Week {week} Day {day} - page {doc.page}")

    SimpleDocTemplate(str(target), pagesize=A4, leftMargin=40, rightMargin=40,
                      topMargin=40, bottomMargin=40,
                      title=f"Week {week} Day {day}: {lesson['title']}").build(
        [item for part in story for item in (part, Spacer(1, 3))],
        onFirstPage=footer, onLaterPages=footer)
    print("created", target.relative_to(ROOT))


for week_number, lessons in ((1, WEEK1), (2, WEEK2), (3, WEEK3), (4, WEEK4)):
    for day_number, lesson_data in enumerate(lessons, start=1):
        build(week_number, day_number, lesson_data)
