"""Builds QuestHub/Stage4/Stage4_Code_Guide.pdf from the Markdown files in QuestHub/Stage4/CodeGuide.

Run from anywhere:  python tools/make_codeguide_pdf.py   (needs reportlab and the Windows fonts Arial and Consolas)
It does not need MySQL or a built solution.
"""
import re
import sys
from html import escape
from pathlib import Path

sys.dont_write_bytecode = True

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (KeepTogether, PageBreak, Paragraph, Preformatted, SimpleDocTemplate, Spacer,
                                Table, TableStyle)

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "QuestHub" / "Stage4" / "CodeGuide"
OUTPUT = ROOT / "QuestHub" / "Stage4" / "Stage4_Code_Guide.pdf"

# ---------- fonts: Arial for text, Consolas for code (both have arrows and box-drawing characters) ----------
FONTS = Path(r"C:\Windows\Fonts")
pdfmetrics.registerFont(TTFont("Text", str(FONTS / "arial.ttf")))
pdfmetrics.registerFont(TTFont("Text-Bold", str(FONTS / "arialbd.ttf")))
pdfmetrics.registerFont(TTFont("Text-Italic", str(FONTS / "ariali.ttf")))
pdfmetrics.registerFont(TTFont("Text-BoldItalic", str(FONTS / "arialbi.ttf")))
pdfmetrics.registerFont(TTFont("Mono", str(FONTS / "consola.ttf")))
pdfmetrics.registerFontFamily("Text", normal="Text", bold="Text-Bold", italic="Text-Italic", boldItalic="Text-BoldItalic")

BLUE = colors.HexColor("#1F4E79")
GREY = colors.HexColor("#F2F4F7")
LINE = colors.HexColor("#C5CCD6")
CODE_BG = colors.HexColor("#EEF1F5")

styles = getSampleStyleSheet()
TITLE = ParagraphStyle("title", parent=styles["Title"], fontName="Text-Bold", textColor=BLUE, fontSize=26, leading=32)
SUBTITLE = ParagraphStyle("subtitle", fontName="Text", fontSize=12, leading=17, textColor=colors.HexColor("#444444"))
H1 = ParagraphStyle("h1", fontName="Text-Bold", textColor=BLUE, fontSize=17, leading=21, spaceBefore=12, spaceAfter=6,
                    keepWithNext=1)
H2 = ParagraphStyle("h2", fontName="Text-Bold", textColor=BLUE, fontSize=13, leading=17, spaceBefore=12, spaceAfter=4,
                    keepWithNext=1)
H3 = ParagraphStyle("h3", fontName="Text-Bold", textColor=colors.HexColor("#333333"), fontSize=11, leading=15,
                    spaceBefore=8, spaceAfter=3, keepWithNext=1)
BODY = ParagraphStyle("body", fontName="Text", fontSize=10, leading=14.5, spaceAfter=5)
ITEM = ParagraphStyle("item", parent=BODY, spaceAfter=2.5)
CELL = ParagraphStyle("cell", fontName="Text", fontSize=8.6, leading=11.4)
HEAD = ParagraphStyle("head", parent=CELL, fontName="Text-Bold", textColor=colors.white)
CODE = ParagraphStyle("code", fontName="Mono", fontSize=8.2, leading=10.8)

PAGE_WIDTH = A4[0] - 3.4 * cm


# ---------- inline text: `code` and **bold** ----------
def inline(value):
    """Markdown to ReportLab text: `code`, **bold** (bold may contain code) and *italic*."""
    out, bold = [], False
    for part in re.split(r"(`[^`]+`)", value):
        if len(part) > 1 and part.startswith("`") and part.endswith("`"):
            out.append(f'<font name="Mono" backColor="#EEF1F5">{escape(part[1:-1])}</font>')
            continue
        pieces = part.split("**")
        for index, piece in enumerate(pieces):
            if index > 0:                      # each ** switches bold on or off
                out.append("</b>" if bold else "<b>")
                bold = not bold
            text = escape(piece)
            out.append(re.sub(r"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", r"<i></i>", text))
    if bold:
        out.append("</b>")
    return "".join(out)


def split_row(line):
    """Splits a Markdown table row on | but not inside `code`."""
    cells, current, in_code = [], "", False
    line = line.strip()
    if line.startswith("|"):
        line = line[1:]
    if line.endswith("|"):
        line = line[:-1]
    for ch in line:
        if ch == "`":
            in_code = not in_code
        if ch == "|" and not in_code:
            cells.append(current.strip())
            current = ""
        else:
            current += ch
    cells.append(current.strip())
    return cells


def build_table(rows):
    header, body = rows[0], rows[1:]
    columns = len(header)
    body = [r + [""] * (columns - len(r)) if len(r) < columns else r[:columns] for r in body]

    # Column widths follow the amount of text, with a minimum so that no column becomes a sliver
    longest = [max(len(re.sub(r"[`*]", "", row[c])) for row in [header] + body) for c in range(columns)]
    weight = [min(max(n, 9), 70) ** 0.8 for n in longest]
    widths = [PAGE_WIDTH * w / sum(weight) for w in weight]
    # A column is never narrower than its longest unbroken word (such as questhub_owner)
    word = [max(len(w) for row in [header] + body for w in re.sub(r"[`*]", "", row[c]).split() or [""])
            for c in range(columns)]
    floor = [min(PAGE_WIDTH * 0.4, w * 4.9 + 14) for w in word]
    for _ in range(columns):
        short = [c for c in range(columns) if widths[c] < floor[c]]
        if not short:
            break
        taken = sum(floor[c] - widths[c] for c in short)
        for c in short:
            widths[c] = floor[c]
        rest = [c for c in range(columns) if c not in short]
        spare = sum(widths[c] for c in rest)
        for c in rest:
            widths[c] -= taken * widths[c] / spare

    data = [[Paragraph(inline(c), HEAD) for c in header]]
    data += [[Paragraph(inline(c), CELL) for c in row] for row in body]
    table = Table(data, colWidths=widths, repeatRows=1)
    table.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), BLUE),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, GREY]),
        ("GRID", (0, 0), (-1, -1), 0.4, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3.5), ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5),
    ]))
    return [table, Spacer(1, 8)]


def build_code(lines):
    text = "\n".join(lines) if lines else " "
    box = Table([[Preformatted(text, CODE)]], colWidths=[PAGE_WIDTH])
    box.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), CODE_BG), ("BOX", (0, 0), (-1, -1), 0.4, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 8), ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    return [box, Spacer(1, 8)]


def too_wide(lines):
    return [l for l in lines if pdfmetrics.stringWidth(l, "Mono", CODE.fontSize) > PAGE_WIDTH - 16]


# ---------- Markdown to flowables ----------
class Heading(Paragraph):
    """A heading that also adds an entry to the PDF outline (the bookmarks panel)."""

    def __init__(self, text, style, level):
        super().__init__(escape(text.replace("`", "")), style)
        self.level = level
        self.plain = re.sub(r"[`*]", "", text)


def convert(path, first_file):
    text_all = path.read_text(encoding="utf-8")
    # In the PDF a file name such as 03_Data_MySQL.md becomes "Part 3", and a "how to open this file" line is dropped
    text_all = re.sub(r"`?0(\d)_\w+\.md`?", lambda m: f"Part {int(m.group(1))}", text_all)
    lines = [l for l in text_all.splitlines() if "Open this file in VS Code" not in l]
    flow = [] if first_file else [PageBreak()]
    seen_title = False
    i = 0
    while i < len(lines):
        line = lines[i]
        stripped = line.strip()

        if stripped.startswith("```"):
            block = []
            i += 1
            while i < len(lines) and not lines[i].strip().startswith("```"):
                block.append(lines[i].rstrip())
                i += 1
            for bad in too_wide(block):
                print(f"WARNING: code line may be cut off in {path.name}: {bad[:60]}")
            flow += build_code(block)
            i += 1
            continue

        if stripped.startswith("|"):
            rows = []
            while i < len(lines) and lines[i].strip().startswith("|"):
                rows.append(split_row(lines[i]))
                i += 1
            rows = [r for r in rows if not all(re.fullmatch(r":?-{2,}:?", c) for c in r if c) or not any(r)]
            flow += build_table(rows)
            continue

        if stripped == "---":
            line_rule = Table([[""]], colWidths=[PAGE_WIDTH], rowHeights=[1])
            line_rule.setStyle(TableStyle([("LINEABOVE", (0, 0), (-1, 0), 0.5, LINE)]))
            flow += [Spacer(1, 4), line_rule, Spacer(1, 4)]
            i += 1
            continue

        heading = re.match(r"(#{1,3}) (.*)", stripped)
        if heading:
            level = len(heading.group(1))
            seen_title = True
            flow.append(Heading(heading.group(2), {1: H1, 2: H2, 3: H3}[level], level - 1))
            i += 1
            continue

        item = re.match(r"(\s*)(-|\d+\.) (.*)", line)
        if item:
            indent = len(item.group(1)) // 2
            marker = "•" if item.group(2) == "-" else item.group(2)
            text = item.group(3)
            i += 1
            while i < len(lines) and lines[i].strip() and not re.match(r"\s*(-|\d+\.) ", lines[i]) \
                    and not lines[i].strip().startswith(("|", "```", "#")):
                text += " " + lines[i].strip()
                i += 1
            left = 14 + 14 * indent
            flow.append(Paragraph(inline(text), ParagraphStyle(
                "li", parent=ITEM, leftIndent=left + 4, bulletIndent=left - 8, bulletFontName="Text-Bold"),
                bulletText=marker))
            continue

        if not stripped:
            i += 1
            continue

        text = stripped
        i += 1
        while i < len(lines) and lines[i].strip() and not re.match(r"\s*(-|\d+\.) ", lines[i]) \
                and not lines[i].strip().startswith(("|", "```", "#", "---")):
            text += " " + lines[i].strip()
            i += 1
        flow.append(Paragraph(inline(text), BODY))
    return flow


# ---------- document ----------
class GuideDocument(SimpleDocTemplate):
    def afterFlowable(self, flowable):
        if isinstance(flowable, Heading) and flowable.level <= 1:
            key = f"h{self.page}-{id(flowable)}"
            self.canv.bookmarkPage(key)
            self.canv.addOutlineEntry(flowable.plain, key, level=flowable.level, closed=flowable.level == 0)


def footer(canvas, document):
    canvas.saveState()
    canvas.setFont("Text", 8)
    canvas.setFillColor(colors.HexColor("#777777"))
    canvas.drawString(1.7 * cm, 1.0 * cm, "QuestHub Stage 4 - Code Guide")
    canvas.drawRightString(A4[0] - 1.7 * cm, 1.0 * cm, f"Page {document.page}")
    canvas.restoreState()


def cover():
    parts = [
        ("Start here", "The big picture, the six projects, how a save works"),
        ("Core / Models", "Player, enemies, items, inventory, quests, the snapshot"),
        ("Core / Services", "Game rules, GameSession, combat, quests, analytics"),
        ("Data / MySQL", "EF Core, the database design, transactions, migrations"),
        ("Api", "Controllers, DTOs, services, status codes"),
        ("Console", "The menu game, load and save flow, screens"),
        ("Tests", "Unit tests and integration tests"),
        ("SQL and settings", "The four SQL scripts, setup.ps1, config files, documents"),
    ]
    rows = [[Paragraph(f"<b>{n}. {escape(t)}</b>", CELL), Paragraph(escape(d), CELL)] for n, (t, d) in enumerate(parts)]
    contents = Table(rows, colWidths=[PAGE_WIDTH * 0.3, PAGE_WIDTH * 0.7])
    contents.setStyle(TableStyle([
        ("ROWBACKGROUNDS", (0, 0), (-1, -1), [colors.white, GREY]), ("GRID", (0, 0), (-1, -1), 0.4, LINE),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5)]))
    return [
        Spacer(1, 3.5 * cm),
        Paragraph("QuestHub Stage 4", TITLE),
        Paragraph("Code Guide: every file explained in simple English", SUBTITLE),
        Spacer(1, 1 * cm),
        Paragraph("MySQL saving, EF Core, the REST API, the tests and the SQL scripts. Each part explains what a file "
                  "does, how its pieces fit together, and why it is written that way.", BODY),
        Spacer(1, 0.8 * cm),
        Paragraph("<b>Contents</b>", H2),
        contents,
        Spacer(1, 0.8 * cm),
        Paragraph("Source: QuestHub/Stage4. The same text is in QuestHub/Stage4/CodeGuide as Markdown files.", BODY),
    ]


def check_glyphs(text_files):
    """Warn about characters that the fonts cannot draw."""
    needed = set("".join(p.read_text(encoding="utf-8") for p in text_files))
    for font in ("Text", "Mono"):
        face = pdfmetrics.getFont(font).face
        missing = sorted(c for c in needed if ord(c) > 32 and ord(c) not in face.charToGlyph)
        if missing:
            print(f"NOTE: font {font} has no glyph for: {' '.join(missing)}")


def build():
    files = sorted(SOURCE.glob("0*.md"))
    if not files:
        raise SystemExit(f"No Markdown files found in {SOURCE}")
    check_glyphs(files)

    story = cover()
    for number, path in enumerate(files):
        story += convert(path, first_file=False)

    document = GuideDocument(str(OUTPUT), pagesize=A4, leftMargin=1.7 * cm, rightMargin=1.7 * cm,
                             topMargin=1.6 * cm, bottomMargin=1.8 * cm,
                             title="QuestHub Stage 4 - Code Guide", author="QuestHub boot camp")
    document.build(story, onFirstPage=lambda c, d: None, onLaterPages=footer)
    print(OUTPUT)


if __name__ == "__main__":
    build()
