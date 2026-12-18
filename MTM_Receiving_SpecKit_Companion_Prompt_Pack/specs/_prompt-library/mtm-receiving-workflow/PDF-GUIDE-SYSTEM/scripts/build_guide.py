from __future__ import annotations

import argparse
import io
import sys
from pathlib import Path
from xml.sax.saxutils import escape

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT, TA_RIGHT
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import inch
from reportlab.platypus import (
    BaseDocTemplate, PageTemplate, Frame, Paragraph, Spacer, Table, TableStyle,
    Image, KeepTogether, PageBreak, HRFlowable
)
from reportlab.pdfbase.pdfmetrics import stringWidth
from reportlab.lib.utils import ImageReader
from pypdf import PdfReader, PdfWriter
from reportlab.pdfgen import canvas

from common import load_json, safe_relative_file, slug
from validate_guide import validate_guide

NAVY = colors.HexColor("#152A42")
BLUE = colors.HexColor("#0878B8")
TEAL = colors.HexColor("#1B739B")
ORANGE = colors.HexColor("#F2A12A")
PALE = colors.HexColor("#F2F6F8")
PALE_BLUE = colors.HexColor("#E9F3F8")
TEXT = colors.HexColor("#203246")
MUTED = colors.HexColor("#607183")
LINE = colors.HexColor("#D9E1E7")
WHITE = colors.white
PAGE_W, PAGE_H = letter
LEFT = 46
RIGHT = 46
TOP = 88
BOTTOM = 48
CONTENT_W = PAGE_W - LEFT - RIGHT


def P(text: str, style: ParagraphStyle) -> Paragraph:
    safe = escape(str(text)).replace("\n", "<br/>")
    # Support the editorial convention **exact UI label** without allowing raw XML/HTML.
    import re
    safe = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", safe)
    return Paragraph(safe, style)


def styles():
    base = getSampleStyleSheet()
    return {
        "body": ParagraphStyle("MTMBody", parent=base["BodyText"], fontName="Helvetica", fontSize=9.2, leading=13.4, textColor=TEXT, spaceAfter=3),
        "small": ParagraphStyle("MTMSmall", parent=base["BodyText"], fontName="Helvetica", fontSize=8, leading=10.5, textColor=MUTED),
        "small_dark": ParagraphStyle("MTMSmallDark", parent=base["BodyText"], fontName="Helvetica-Bold", fontSize=7.6, leading=9, textColor=colors.HexColor("#B8C8D6")),
        "section": ParagraphStyle("MTMSection", parent=base["Heading2"], fontName="Helvetica-Bold", fontSize=17, leading=20, textColor=NAVY, spaceBefore=2, spaceAfter=7),
        "subhead": ParagraphStyle("MTMSubhead", parent=base["Heading3"], fontName="Helvetica-Bold", fontSize=11.5, leading=14, textColor=NAVY, spaceBefore=3, spaceAfter=5),
        "blue_label": ParagraphStyle("MTMBlueLabel", parent=base["Normal"], fontName="Helvetica-Bold", fontSize=8.2, leading=10, textColor=BLUE, spaceAfter=4),
        "title": ParagraphStyle("MTMTitle", parent=base["Title"], fontName="Helvetica-Bold", fontSize=27, leading=31, textColor=NAVY, alignment=TA_LEFT, spaceAfter=8),
        "desc": ParagraphStyle("MTMDesc", parent=base["BodyText"], fontName="Helvetica", fontSize=11.2, leading=15.5, textColor=MUTED, spaceAfter=13),
        "step_title": ParagraphStyle("MTMStepTitle", parent=base["Heading3"], fontName="Helvetica-Bold", fontSize=12.2, leading=15, textColor=NAVY, spaceAfter=4),
        "callout": ParagraphStyle("MTMCallout", parent=base["BodyText"], fontName="Helvetica-Bold", fontSize=8.6, leading=11, textColor=NAVY, alignment=TA_LEFT),
        "table_head": ParagraphStyle("MTMTableHead", parent=base["Normal"], fontName="Helvetica-Bold", fontSize=7.8, leading=9, textColor=WHITE),
        "table_body": ParagraphStyle("MTMTableBody", parent=base["Normal"], fontName="Helvetica", fontSize=8.2, leading=10.6, textColor=TEXT),
        "foot": ParagraphStyle("MTMFoot", parent=base["Normal"], fontName="Helvetica", fontSize=7.1, leading=8.5, textColor=MUTED),
    }

ST = styles()


class GuideDoc(BaseDocTemplate):
    def __init__(self, filename, guide, section_label, source, **kwargs):
        super().__init__(filename, pagesize=letter, leftMargin=LEFT, rightMargin=RIGHT, topMargin=TOP, bottomMargin=BOTTOM, **kwargs)
        self.guide = guide
        self.section_label = section_label
        self.source = source
        frame = Frame(LEFT, BOTTOM, CONTENT_W, PAGE_H - TOP - BOTTOM, id="normal", leftPadding=0, rightPadding=0, topPadding=0, bottomPadding=0)
        self.addPageTemplates([PageTemplate(id="mtm", frames=[frame], onPage=self.draw_chrome)])

    def draw_chrome(self, c, doc):
        c.saveState()
        c.setFillColor(NAVY)
        c.rect(0, PAGE_H - 64, PAGE_W, 64, fill=1, stroke=0)
        logo_path = safe_relative_file(self.source, self.guide.get("brand", {}).get("logo_path"))
        if logo_path and logo_path.exists():
            try:
                img = ImageReader(str(logo_path))
                iw, ih = img.getSize()
                maxw, maxh = 48, 40
                scale = min(maxw / iw, maxh / ih)
                w, h = iw * scale, ih * scale
                c.drawImage(img, 46, PAGE_H - 54 + (40-h)/2, width=w, height=h, mask="auto", preserveAspectRatio=True, anchor="c")
                text_x = 46 + maxw + 12
            except Exception:
                text_x = self.draw_wordmark(c)
        else:
            text_x = self.draw_wordmark(c)
        c.setFillColor(WHITE)
        c.setFont("Helvetica-Bold", 10.5)
        c.drawString(text_x, PAGE_H - 30, self.guide.get("brand", {}).get("application_name", "MTM RECEIVING APPLICATION"))
        c.setFillColor(colors.HexColor("#C7D4E0"))
        c.setFont("Helvetica-Bold", 7.8)
        c.drawString(text_x, PAGE_H - 45, "USER HOW-TO GUIDE")
        c.setFillColor(colors.HexColor("#D4E1EB"))
        c.setFont("Helvetica-Bold", 7.7)
        c.drawRightString(PAGE_W - 46, PAGE_H - 37, self.section_label[:34].upper())
        # Section-PDF footer; the assembly pass replaces this with global numbering.
        c.setStrokeColor(LINE)
        c.setLineWidth(0.6)
        c.line(LEFT, 32, PAGE_W - RIGHT, 32)
        c.setFillColor(MUTED)
        c.setFont("Helvetica", 7.1)
        c.drawString(LEFT, 19, self.guide.get("footer_notice", "")[:105])
        c.drawRightString(PAGE_W - RIGHT, 19, f"SECTION PREVIEW | PAGE {doc.page}")
        c.restoreState()

    def draw_wordmark(self, c):
        c.setFillColor(TEAL)
        c.roundRect(46, PAGE_H - 54, 48, 40, 9, fill=1, stroke=0)
        c.setFillColor(WHITE)
        c.setFont("Helvetica-Bold", 16)
        c.drawCentredString(70, PAGE_H - 39, self.guide.get("brand", {}).get("fallback_wordmark", "MTM"))
        c.setFillColor(colors.HexColor("#F3C46F"))
        c.setFont("Helvetica-Bold", 5.8)
        c.drawString(101, PAGE_H - 55, "TEMPORARY WORDMARK")
        return 110


def section_heading(number, heading):
    items = []
    if number:
        items.append(P(number.upper(), ST["blue_label"]))
    items.append(P(heading, ST["section"]))
    items.append(HRFlowable(width=48, thickness=2.4, color=ORANGE, spaceBefore=0, spaceAfter=9, hAlign="LEFT"))
    return items


def draw_overview(guide, data):
    story = []
    status = str(guide.get("status", "draft")).upper()
    chip = Table([[P(status + " | DESIGN REVIEW" if status != "FINAL" else "APPROVED GUIDE", ST["blue_label"])]], colWidths=[CONTENT_W])
    chip.setStyle(TableStyle([
        ("BACKGROUND", (0,0),(-1,-1), colors.HexColor("#FFF2DE")),
        ("TEXTCOLOR", (0,0),(-1,-1), colors.HexColor("#945000")),
        ("BOX", (0,0),(-1,-1), 0, colors.white),
        ("LEFTPADDING", (0,0),(-1,-1), 10), ("RIGHTPADDING", (0,0),(-1,-1), 8),
        ("TOPPADDING", (0,0),(-1,-1), 6), ("BOTTOMPADDING", (0,0),(-1,-1), 4),
    ]))
    story += [Spacer(1, 9), chip, Spacer(1, 12), P(guide["title"], ST["title"]), P(guide.get("description", ""), ST["desc"])]
    meta = [
        [P("WORKFLOW ID", ST["small_dark"]), P("MODULE", ST["small_dark"]), P("GUIDE STATUS", ST["small_dark"]), P("REVISION", ST["small_dark"])],
        [P(guide["workflow_id"], ParagraphStyle("m1", parent=ST["body"], fontName="Helvetica-Bold", fontSize=10, textColor=WHITE)),
         P(guide["module"], ParagraphStyle("m2", parent=ST["body"], fontName="Helvetica-Bold", fontSize=10, textColor=WHITE)),
         P(guide["status"].capitalize(), ParagraphStyle("m3", parent=ST["body"], fontName="Helvetica-Bold", fontSize=10, textColor=WHITE)),
         P(guide["revision"], ParagraphStyle("m4", parent=ST["body"], fontName="Helvetica-Bold", fontSize=10, textColor=WHITE))]
    ]
    t=Table(meta, colWidths=[CONTENT_W*0.24, CONTENT_W*0.23, CONTENT_W*0.28, CONTENT_W*0.25])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0,0),(-1,-1), NAVY), ("BOX",(0,0),(-1,-1),0,NAVY),
        ("LEFTPADDING",(0,0),(-1,-1),12), ("RIGHTPADDING",(0,0),(-1,-1),6),
        ("TOPPADDING",(0,0),(-1,0),10), ("BOTTOMPADDING",(0,0),(-1,0),3),
        ("TOPPADDING",(0,1),(-1,1),2), ("BOTTOMPADDING",(0,1),(-1,1),10),
        ("ROUNDEDCORNERS", [9,9,9,9])
    ]))
    story += [t, Spacer(1, 22)]
    story += section_heading(data.get("section_number", "01 / PURPOSE"), data.get("heading", "What this guide helps you do"))
    story += [P(data["purpose"], ST["body"]), Spacer(1, 17)]
    before = [P("BEFORE YOU BEGIN", ST["blue_label"])]
    for item in data["before_you_begin"]:
        before.append(P("- " + item, ST["body"]))
    glance = [P("AT A GLANCE", ST["blue_label"])]
    for k, label in [("audience","Audience"),("prerequisites","Prerequisites"),("expected_result","Expected result")]:
        row=Table([[P(label, ST["small"]), P(str(data["at_a_glance"][k]), ST["body"])]], colWidths=[85, CONTENT_W*0.5-85])
        row.setStyle(TableStyle([("VALIGN",(0,0),(-1,-1),"TOP"),("LEFTPADDING",(0,0),(-1,-1),0),("RIGHTPADDING",(0,0),(-1,-1),3),("TOPPADDING",(0,0),(-1,-1),2),("BOTTOMPADDING",(0,0),(-1,-1),4)]))
        glance.extend([row, Spacer(1,4)])
    cards = Table([[before, glance]], colWidths=[CONTENT_W*0.5-10, CONTENT_W*0.5-10])
    cards.setStyle(TableStyle([
        ("BACKGROUND",(0,0),(0,0),PALE), ("BACKGROUND",(1,0),(1,0),PALE_BLUE),
        ("VALIGN",(0,0),(-1,-1),"TOP"), ("LEFTPADDING",(0,0),(-1,-1),16), ("RIGHTPADDING",(0,0),(-1,-1),14),
        ("TOPPADDING",(0,0),(-1,-1),15), ("BOTTOMPADDING",(0,0),(-1,-1),14),
        ("BOX",(0,0),(-1,-1),0,WHITE)
    ]))
    story.append(cards)
    return story


def fit_image(path: Path, max_width: float, max_height: float):
    image = Image(str(path))
    scale = min(max_width / image.imageWidth, max_height / image.imageHeight)
    image.drawWidth = image.imageWidth * scale
    image.drawHeight = image.imageHeight * scale
    image.hAlign = "CENTER"
    return image


def screenshot_placeholder(caption: str, width: float):
    content = [[P("SCREENSHOT SLOT", ST["blue_label"])], [P("Replace with verified WinApp MCP capture", ST["small"])], [P(caption, ST["small"])]]
    t=Table(content, colWidths=[width-20])
    t.setStyle(TableStyle([
        ("BACKGROUND",(0,0),(-1,-1),PALE_BLUE), ("BOX",(0,0),(-1,-1),0.7,colors.HexColor("#C5D6E1")),
        ("ALIGN",(0,0),(-1,-1),"CENTER"), ("LEFTPADDING",(0,0),(-1,-1),8), ("RIGHTPADDING",(0,0),(-1,-1),8),
        ("TOPPADDING",(0,0),(-1,-1),5), ("BOTTOMPADDING",(0,0),(-1,-1),5)
    ]))
    return t


def draw_procedure(source, data):
    story=[]
    story += [Spacer(1,7)] + section_heading(data.get("section_number","03 / PROCEDURE"),data.get("heading","Follow the steps in order"))
    if data.get("intro"):
        story += [P(data["intro"],ST["body"]),Spacer(1,7)]
    for i,step in enumerate(data["steps"], start=1):
        title=P(step["title"],ST["step_title"])
        instruction=P(step["instruction"],ST["body"])
        detail_flows=[P("- " + escape(x),ST["body"]) for x in step.get("details",[])]
        action_box=Table([[P(f"{i:02d}",ParagraphStyle(f"num{i}",parent=ST["body"],fontName="Helvetica-Bold",fontSize=11,textColor=WHITE,alignment=1))]],colWidths=[30],rowHeights=[28])
        action_box.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),BLUE),("VALIGN",(0,0),(-1,-1),"MIDDLE"),("ALIGN",(0,0),(-1,-1),"CENTER"),("BOX",(0,0),(-1,-1),0,BLUE)]))
        top=Table([[action_box, [title,instruction]+detail_flows]],colWidths=[38,CONTENT_W-38])
        top.setStyle(TableStyle([("VALIGN",(0,0),(-1,-1),"TOP"),("LEFTPADDING",(0,0),(-1,-1),0),("RIGHTPADDING",(0,0),(-1,-1),4),("TOPPADDING",(0,0),(-1,-1),0),("BOTTOMPADDING",(0,0),(-1,-1),3)]))
        img_path=safe_relative_file(source,step.get("screenshot_path"))
        if img_path and img_path.is_file():
            img=fit_image(img_path,CONTENT_W-45,3.15*inch)
            caption=P(step.get("screenshot_caption", ""),ST["small"])
            shot=Table([[img],[caption]],colWidths=[CONTENT_W-45])
            shot.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),PALE),("BOX",(0,0),(-1,-1),0.5,LINE),("LEFTPADDING",(0,0),(-1,-1),8),("RIGHTPADDING",(0,0),(-1,-1),8),("TOPPADDING",(0,0),(-1,0),8),("BOTTOMPADDING",(0,0),(-1,0),5),("TOPPADDING",(0,1),(-1,1),4),("BOTTOMPADDING",(0,1),(-1,1),7)]))
        else:
            shot=screenshot_placeholder(step.get("screenshot_caption", "Required capture."),CONTENT_W-45)
        card=Table([[top],[shot]],colWidths=[CONTENT_W])
        card.setStyle(TableStyle([("VALIGN",(0,0),(-1,-1),"TOP"),("LEFTPADDING",(0,0),(-1,-1),8),("RIGHTPADDING",(0,0),(-1,-1),8),("TOPPADDING",(0,0),(-1,0),7),("BOTTOMPADDING",(0,0),(-1,0),4),("TOPPADDING",(0,1),(-1,1),2),("BOTTOMPADDING",(0,1),(-1,1),8),("LINEBELOW",(0,0),(-1,-1),0.6,LINE)]))
        story.append(KeepTogether([card,Spacer(1,9)]))
    return story


def draw_completion(data):
    story=[Spacer(1,7)]
    comp=data["completion"]
    story += section_heading("04 / COMPLETION",comp["heading"])
    story += [P(comp["instruction"],ST["body"]),Spacer(1,8)]
    call=Table([[P(comp["success_callout"],ST["callout"])]],colWidths=[CONTENT_W])
    call.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),PALE_BLUE),("BOX",(0,0),(-1,-1),0,PALE_BLUE),("LEFTPADDING",(0,0),(-1,-1),12),("RIGHTPADDING",(0,0),(-1,-1),12),("TOPPADDING",(0,0),(-1,-1),9),("BOTTOMPADDING",(0,0),(-1,-1),9)]))
    story += [call,Spacer(1,15)]
    ver=data["verification"]
    story += section_heading("05 / VERIFICATION",ver["heading"])
    for item in ver["items"]:
        story.append(P("- " + item,ST["body"]))
    story += [Spacer(1,14)]
    tr=data["troubleshooting"]
    story += section_heading("06 / TROUBLESHOOTING",tr["heading"])
    rows=[[P("OBSERVATION",ST["table_head"]),P("SAFE RESPONSE",ST["table_head"])]]
    for item in tr["items"]:
        rows.append([P(item["observation"],ST["table_body"]),P(item["response"],ST["table_body"])])
    t=Table(rows,colWidths=[CONTENT_W*0.36,CONTENT_W*0.64],repeatRows=1)
    t.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("ROWBACKGROUNDS",(0,1),(-1,-1),[WHITE,PALE]),("GRID",(0,0),(-1,-1),0.4,LINE),("VALIGN",(0,0),(-1,-1),"TOP"),("LEFTPADDING",(0,0),(-1,-1),8),("RIGHTPADDING",(0,0),(-1,-1),8),("TOPPADDING",(0,0),(-1,-1),6),("BOTTOMPADDING",(0,0),(-1,-1),6)]))
    story.append(t)
    if data.get("review_note"):
        story += [Spacer(1,12)]
        note=Table([[P("REVIEW NOTES - NOT FINAL USER INSTRUCTIONS",ST["blue_label"])],[P(data["review_note"],ST["small"])]],colWidths=[CONTENT_W])
        note.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),PALE),("BOX",(0,0),(-1,-1),0,PALE),("LEFTPADDING",(0,0),(-1,-1),10),("RIGHTPADDING",(0,0),(-1,-1),10),("TOPPADDING",(0,0),(-1,-1),6),("BOTTOMPADDING",(0,0),(-1,-1),6)]))
        story.append(note)
    return story


def build_section(source: Path, guide: dict, section_id: str, data: dict, target: Path):
    target.parent.mkdir(parents=True,exist_ok=True)
    label=data.get("section_label",section_id.upper())
    doc=GuideDoc(str(target),guide,label,source,title=guide["title"],author="MTM Receiving Application Documentation")
    if section_id=="overview": story=draw_overview(guide,data)
    elif section_id=="procedure": story=draw_procedure(source,data)
    elif section_id=="completion": story=draw_completion(data)
    else: raise ValueError(f"Unsupported section: {section_id}")
    doc.build(story)


def add_global_page_numbers(pdf_path: Path, app_name: str, footer_notice: str):
    reader=PdfReader(str(pdf_path))
    total=len(reader.pages)
    writer=PdfWriter()
    for index,page in enumerate(reader.pages, start=1):
        packet=io.BytesIO()
        c=canvas.Canvas(packet,pagesize=letter)
        c.setFillColor(WHITE)
        c.rect(LEFT, 8, CONTENT_W, 23, fill=1, stroke=0)
        c.setStrokeColor(LINE)
        c.setLineWidth(0.6)
        c.line(LEFT, 32, PAGE_W - RIGHT, 32)
        c.setFillColor(MUTED)
        c.setFont("Helvetica",7.1)
        c.drawString(LEFT,19,footer_notice[:105])
        c.drawRightString(PAGE_W-RIGHT,19,f"PAGE {index} OF {total} | {app_name}")
        c.save(); packet.seek(0)
        overlay=PdfReader(packet).pages[0]
        page.merge_page(overlay)
        writer.add_page(page)
    meta=reader.metadata or {}
    writer.add_metadata({"/Title": meta.title or "MTM How-To Guide", "/Author": "MTM Receiving Application Documentation", "/Subject": "User-facing workflow instructions"})
    temp=pdf_path.with_suffix(".numbered.tmp.pdf")
    with temp.open("wb") as f: writer.write(f)
    temp.replace(pdf_path)


def main():
    parser=argparse.ArgumentParser(description="Compile individual JSON sections and assemble an MTM How-To PDF")
    parser.add_argument("--source",required=True,type=Path)
    parser.add_argument("--output-dir",required=True,type=Path)
    group=parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--all",action="store_true")
    group.add_argument("--section",choices=["overview","procedure","completion"])
    args=parser.parse_args()
    source=args.source.resolve(); out=args.output_dir.resolve()
    errors,guide,section_data=validate_guide(source)
    if errors:
        print("Validation failed:")
        for e in errors: print(" - "+e)
        return 1
    selected=guide["sections"] if args.all else [args.section]
    built=[]
    section_dir=out/"sections"
    for sid in selected:
        filename={"overview":"01-overview.pdf","procedure":"02-procedure.pdf","completion":"03-completion.pdf"}[sid]
        target=section_dir/filename
        build_section(source,guide,sid,section_data[sid],target)
        built.append(target)
        print(f"Built section: {target}")
    if args.all:
        writer=PdfWriter()
        for path in built:
            writer.append(str(path))
        combined=out/guide["output_filename"]
        combined.parent.mkdir(parents=True,exist_ok=True)
        with combined.open("wb") as f: writer.write(f)
        add_global_page_numbers(combined,guide.get("brand",{}).get("application_name","MTM RECEIVING APPLICATION"),guide.get("footer_notice", ""))
        print(f"Assembled guide: {combined}")
    return 0

if __name__=="__main__":
    raise SystemExit(main())
