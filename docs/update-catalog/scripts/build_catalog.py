#!/usr/bin/env python3
"""Build the complete catalog, Markdown companion, visuals and page renders from JSON."""
from __future__ import annotations
import json, pathlib, re
from collections import Counter
from xml.sax.saxutils import escape
import fitz
from PIL import Image, ImageOps, ImageDraw
from reportlab.pdfgen import canvas
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph
from reportlab.lib.utils import ImageReader
from catalog_visuals import make_illustration

ROOT=pathlib.Path(__file__).resolve().parents[1]
DATA=ROOT/"data/catalog.json"; PDF=ROOT/"MTM_Receiving_Update_Catalog.pdf"; MD=ROOT/"MTM_Receiving_Update_Catalog.md"
RENDERS=ROOT/"renders"
for name,filename in [("Lato","Lato_400Regular.ttf"),("Lato-Bold","Lato_700Bold.ttf")]:
    pdfmetrics.registerFont(TTFont(name,str(ROOT/"mockup/fonts"/filename)))
pdfmetrics.registerFontFamily("Lato",normal="Lato",bold="Lato-Bold")
W,H=letter; M=42; CW=W-2*M
NAVY="#172C3B"; TEXT="#182A35"; SUB="#465B66"; LINE="#CCD9DF"; PALE="#F2F6F7"; WHITE="#FFFFFF"
COL={"New":"#176E57","Updated":"#215D9A","Removed":"#A4482D"}
TINT={"New":"#E9F5EF","Updated":"#EAF2FA","Removed":"#F8EFEA"}
CATEGORIES=list(COL); GAP=9; TOP=119; BOTTOM=734
LABEL_W=78; PAD=15; INNER=CW-2*PAD
def visual_note(v):
    suffix=". Illustration, not a screenshot." if v.get("kind")=="diagram" else ". Actual application capture, cropped and annotated."
    return v["caption"].rstrip(".")+suffix
SECTION={"New":("New features","Capabilities added since version 6.0.0."),
         "Updated":("Updated workflows","Changes to existing controls, reports and day-to-day tasks."),
         "Removed":("Removed features","Options no longer available and how to proceed.")}
ORDER={
"New":["NEW-001","NEW-003","NEW-002","NEW-004","NEW-010","NEW-005","NEW-006","NEW-007","NEW-011","NEW-012","NEW-008","NEW-009"],
"Updated":["UPD-014","UPD-004","UPD-012","UPD-011","UPD-005","UPD-015","UPD-002","UPD-001","UPD-007","UPD-013","UPD-003","UPD-016","UPD-010","UPD-009","UPD-008","UPD-006"],
"Removed":["REM-002","REM-001"]}
def ordered(data,category):
    rank={v:i for i,v in enumerate(ORDER[category])}
    return sorted([f for f in data["features"] if f["category"]==category and f.get("include_in_publication",True)],key=lambda f:(rank.get(f["id"],1000),f["id"]))
def color(s): return HexColor(s)
def paragraph(s,w,size=11.5,leading=None,bold=False,ink=TEXT,markup=False):
    st=ParagraphStyle("text",fontName="Lato-Bold" if bold else "Lato",fontSize=size,leading=leading or size*1.3,textColor=color(ink))
    p=Paragraph(s if markup else escape(s),st);_,h=p.wrap(w,1000)
    return p,h
def draw_p(c,p,x,y,h):
    p.drawOn(c,x,H-y-h)
def para(c,s,x,y,w,size=11.5,leading=None,bold=False,ink=TEXT,markup=False):
    p,h=paragraph(s,w,size,leading,bold,ink,markup);draw_p(c,p,x,y,h);return h
def txt(c,s,x,y,size=11,bold=False,ink=TEXT,right=False):
    c.setFont("Lato-Bold" if bold else "Lato",size);c.setFillColor(color(ink))
    if right:c.drawRightString(x,H-y-size,s)
    else:c.drawString(x,H-y-size,s)
def rect(c,x,y,w,h,fill=WHITE,stroke=None,r=8):
    c.setFillColor(color(fill));c.setStrokeColor(color(stroke or fill));c.setLineWidth(.8)
    c.roundRect(x,H-y-h,w,h,r,stroke=bool(stroke),fill=1)
def line(c,x,y,x2,ink=LINE):
    c.setStrokeColor(color(ink));c.setLineWidth(.8);c.line(x,H-y,x2,H-y)
def page_chrome(c,data,page,total,category=None):
    c.setFillColor(color(NAVY));c.rect(0,H-48,W,48,stroke=0,fill=1)
    txt(c,"MTM",M,9,22,True,WHITE);txt(c,"RECEIVING APPLICATION",M+65,16,11,True,WHITE)
    txt(c,f"VERSION {data['target_version']}  |  DRAFT",W-M,16,10,True,"#C9DFE7",True)
    line(c,M,745,W-M);txt(c,data["version_span"],M,754,10,False,SUB)
    txt(c,f"Page {page} of {total}",W-M,754,10,True,SUB,True)
    if category:
        txt(c,category.upper(),M,65,10.5,True,COL[category])
        txt(c,SECTION[category][0],M,81,25,True,NAVY)
        n=len(ordered(data,category));txt(c,f"{n} {'feature' if n==1 else 'features'} in this section",W-M,89,10.5,False,SUB,True)
        line(c,M,116,W-M,COL[category])
def feature_rows(f):
    entries=[("Before",f.get("before","")),("Now",f.get("after","")),("Impact" if f["category"]=="Removed" else "Benefit",f.get("benefit","")),("Find it",f.get("where",""))]
    action=f.get("action","").strip()
    if action and action not in {"No action required.","No action required"}:entries.append(("What to do",action))
    if f.get("limitations"):entries.append(("Note"," ".join(f["limitations"])))
    # Replacement is stated in the Now and What to do rows for the audited records.
    return [(k,v) for k,v in entries if v]
def card_layout(f):
    blocks=[]; y=PAD
    p,h=paragraph(f["title"],INNER,18,21,True);blocks.append(("text",p,PAD,y,h));y+=h+5
    # Role and module anchor the change without showing internal priority labels.
    meta=f"{f['module']}  |  {', '.join(f['audience'])}  |  {f['id']}"
    p,h=paragraph(meta,INNER,10,13,False,SUB);blocks.append(("text",p,PAD,y,h));y+=h+10
    for label,value in feature_rows(f):
        ink=COL[f["category"]] if label in ("Now","What to do") else SUB
        name=label
        content=f'<font color="{ink}"><b>{escape(name)}:</b></font> {escape(value)}'
        p,rh=paragraph(content,INNER,11.5,15.1,markup=True)
        if label=="What to do" and f.get("action_required"):
            blocks.append(("highlight",PAD-5,y-3,INNER+10,rh+6))
        blocks.append(("text",p,PAD,y,rh))
        y+=rh+5.5
    for v in f.get("visuals",[]):
        path=ROOT/v["file"]
        if not path.is_file():raise FileNotFoundError(path)
        with Image.open(path) as im: iw,ih=im.size
        h=INNER*ih/iw
        blocks.append(("image",path,PAD,y,INNER,h));y+=h+4
        note=visual_note(v)
        p,th=paragraph(note,INNER,10,12.5,False,SUB)
        blocks.append(("text",p,PAD,y,th));y+=th+5
    return blocks,y+PAD-5
def card_draw(c,f,x,y,layout):
    blocks,h=layout
    rect(c,x,y,CW,h,WHITE,LINE,9)
    rect(c,x,y,5,h,COL[f["category"]],None,2)
    for b in blocks:
        if b[0]=="text":
            _,p,bx,by,bh=b;draw_p(c,p,x+bx,y+by,bh)
        elif b[0]=="highlight":
            _,bx,by,bw,bh=b;rect(c,x+bx,y+by,bw,bh,TINT[f["category"]],None,5)
        elif b[0]=="image":
            _,path,bx,by,bw,bh=b;c.drawImage(str(path),x+bx,H-y-by-bh,width=bw,height=bh,mask="auto")
    return h
def plan(data):
    pages=[];starts={}; acts={}
    for cat in CATEGORIES:
        fs=ordered(data,cat)
        if not fs:continue
        starts[cat]=len(pages)+2
        items=[];height=TOP
        for f in fs:
            layout=card_layout(f);h=layout[1]
            if h>BOTTOM-TOP:raise ValueError(f"Feature {f['id']} is too tall: {h:.1f}. Revise wording or use a deliberate continuation.")
            if items and height+h>BOTTOM:
                pages.append((cat,items));items=[];height=TOP
            if f.get("action_required"):acts[f["id"]]=len(pages)+2
            items.append((f,layout));height+=h+GAP
        if items:pages.append((cat,items))
    return pages,starts,acts
def cover(c,data,starts,acts,total):
    page_chrome(c,data,1,total)
    c.bookmarkPage("overview");c.addOutlineEntry("Overview","overview",level=0)
    txt(c,"UPDATE CATALOG  |  DRAFT FOR REVIEW",M,72,11,True,COL["Updated"])
    y=99
    h=para(c,data["title"],M,y,CW,34,38,True,NAVY);y+=h+6
    y+=para(c,data["version_span"],M,y,CW,19,24,True,SUB)+15
    y+=para(c,data["summary"],M,y,CW,13,18,False,SUB)+14
    counts={cat:len(ordered(data,cat)) for cat in CATEGORIES}
    gap=10;width=(CW-2*gap)/3
    for i,cat in enumerate(CATEGORIES):
        x=M+i*(width+gap);rect(c,x,y,width,60,TINT[cat])
        txt(c,str(counts[cat]),x+13,y+9,25,True,COL[cat])
        txt(c,cat.upper(),x+13,y+39,10.5,True,COL[cat])
    y+=79
    txt(c,"Important workflow changes",M,y,19,True,NAVY);y+=31
    for f in ordered(data,"Removed"):
        action=f["action"]
        _,ah=paragraph(action,CW-36,11.5,15.3)
        _,th=paragraph(f["title"],CW-60,14,17,True)
        bh=16+th+6+ah+12
        rect(c,M,y,CW,bh,TINT["Removed"])
        para(c,f["title"],M+14,y+9,CW-60,14,17,True,COL["Removed"])
        pg=acts.get(f["id"])
        if pg:txt(c,f"p. {pg}",W-M-14,y+12,10.5,True,COL["Removed"],True)
        para(c,action,M+14,y+9+th+5,CW-28,11.5,15.3)
        c.linkRect("",f["id"],(M,H-y-bh,W-M,H-y),relative=0,thickness=0)
        y+=bh+8
    y+=8;txt(c,"Find a section",M,y,19,True,NAVY);y+=29
    for cat in CATEGORIES:
        if cat not in starts:continue
        txt(c,SECTION[cat][0],M+2,y+5,12,True,COL[cat])
        txt(c,f"Page {starts[cat]}",W-M-2,y+5,12,True,COL[cat],True)
        c.linkRect("",cat,(M,H-y-26,W-M,H-y),relative=0,thickness=0)
        y+=28;line(c,M,y-2,W-M)
    y+=9
    y+=para(c,"Review draft | "+data["date"],M,y,CW,10.5,13,True,SUB)+4
    y+=para(c,"Changes are based on source and test evidence. Visuals are cropped, annotated captures from the running 6.0.0 and 7.0.0 applications. Publication approval is pending.",M,y,CW,10.5,13.5,False,SUB)
    if y>734:raise ValueError(f"Cover overflows: {y}")
    c.showPage()
def build_pdf(data):
    pages,starts,acts=plan(data);total=len(pages)+1
    c=canvas.Canvas(str(PDF),pagesize=letter,pageCompression=1,invariant=True)
    c.setTitle(f"{data['app']} - {data['subtitle']} update catalog")
    c.setAuthor("MTM Receiving Application");c.setSubject("User-facing release catalog - review draft")
    cover(c,data,starts,acts,total)
    seen=set()
    for i,(cat,items) in enumerate(pages,2):
        page_chrome(c,data,i,total,cat)
        if cat not in seen:
            c.bookmarkPage(cat);c.addOutlineEntry(SECTION[cat][0],cat,level=0);seen.add(cat)
        y=TOP
        for f,layout in items:
            c.bookmarkHorizontalAbsolute(f["id"],H-y)
            c.addOutlineEntry(f["title"],f["id"],level=1)
            y+=card_draw(c,f,M,y,layout)+GAP
        c.showPage()
    c.save();return total,starts
def build_markdown(data):
    counts={cat:len(ordered(data,cat)) for cat in CATEGORIES}
    lines=[f"# {data['app']} - {data['title']}","",data["version_span"],f"**Draft for review | {data['date']}**","",data["summary"],"",
           f"**{counts['New']} new | {counts['Updated']} updated | {counts['Removed']} removed**","","## Important workflow changes",""]
    for f in ordered(data,"Removed"):lines.append(f"- **{f['title']}:** {f['action']}")
    lines+=["","Changes are based on source and test evidence. Visuals are cropped, annotated captures from the running 6.0.0 and 7.0.0 applications. Publication approval is pending.",""]
    for cat in CATEGORIES:
        items=ordered(data,cat)
        lines += [f"## {SECTION[cat][0]} ({len(items)})",""]
        for f in items:
            lines += [f"### {f['title']}","",f"{f['module']} | {', '.join(f['audience'])} | {f['id']}",""]
            for label,value in feature_rows(f):lines.append(f"- **{label}:** {value}")
            for v in f.get("visuals",[]):
                lines += ["",f"![{v['alt_text']}]({v['file']})","",visual_note(v)]
            lines+=[""]
    MD.write_text("\n".join(lines)+"\n",encoding="utf-8")
def ensure_illustrations(data):
    for f in data["features"]:
        for v in f.get("visuals",[]):
            path=ROOT/v["file"];path.parent.mkdir(parents=True,exist_ok=True)
            if v.get("kind")=="diagram":make_illustration(path,path.stem.removeprefix("illustration-"))
            elif not path.exists():raise FileNotFoundError(path)
def render_pdf_pages():
    RENDERS.mkdir(parents=True,exist_ok=True)
    for p in RENDERS.glob("page-*.png"):p.unlink()
    with fitz.open(PDF) as doc:
        for i,page in enumerate(doc,1):page.get_pixmap(dpi=144,alpha=False).save(str(RENDERS/f"page-{i:03d}.png"))
    pages=sorted(RENDERS.glob("page-*.png"))
    # Contact sheet is a reproducible thumbnail overview of the final pages.
    cols=4; tw=306;th=396;g=10;rows=(len(pages)+cols-1)//cols
    sheet=Image.new("RGB",(cols*(tw+g)+g,rows*(th+g)+g),"#D8E2E7")
    for i,p in enumerate(pages):
        with Image.open(p) as im:
            tile=im.convert("RGB").resize((tw,th),Image.Resampling.LANCZOS)
            sheet.paste(tile,(g+(i%cols)*(tw+g),g+(i//cols)*(th+g)))
    sheet.save(RENDERS/"contact-sheet.png")
    return len(pages)
def main():
    data=json.loads(DATA.read_text(encoding="utf-8"));ensure_illustrations(data)
    total,starts=build_pdf(data);build_markdown(data);renders=render_pdf_pages()
    assert renders==total
    print(f"Built {total} pages and renders; section starts: {starts}")
if __name__=="__main__":main()
