#!/usr/bin/env python3
"""Generate the four-page visual reference from sample-catalog.json."""
import json, pathlib
from reportlab.pdfgen import canvas
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph
from reportlab.lib.styles import ParagraphStyle
from xml.sax.saxutils import escape

ROOT=pathlib.Path(__file__).resolve().parents[1]
D=json.loads((ROOT/"mockup/sample-catalog.json").read_text())
for font, file in [("Lato","Lato_400Regular.ttf"),("Lato-Bold","Lato_700Bold.ttf")]:
    pdfmetrics.registerFont(TTFont(font,str(ROOT/"mockup/fonts"/file)))
pdfmetrics.registerFontFamily("Lato",normal="Lato",bold="Lato-Bold")
P=ROOT/"mockup/MTM_Receiving_Update_Catalog_MOCKUP.pdf"
c=canvas.Canvas(str(P),pagesize=(612,792),pageCompression=1)
c.setTitle("MTM Receiving Application - Update Catalog Design Preview")
c.setAuthor("MTM Update Catalog Design Kit")
W,H=612,792
M=42; CW=528
NAVY="#172C3B"; TEXT="#182A35"; SUB="#465B66"; LINE="#D8E2E7"; PALE="#F2F6F7"; WHITE="#FFFFFF"
COL={"New":"#176E57","Updated":"#215D9A","Removed":"#A4482D"}
TINT={"New":"#E9F5EF","Updated":"#EAF2FA","Removed":"#F8EFEA"}
def col(h): return colors.HexColor(h)
def box(x,y,w,h,fill=WHITE,stroke=None,r=9):
    c.setFillColor(col(fill)); c.setStrokeColor(col(stroke or fill)); c.setLineWidth(0.8)
    c.roundRect(x,H-y-h,w,h,r,stroke=bool(stroke),fill=1)
def txt(s,x,y,size=12,weight=False,color=TEXT):
    c.setFont("Lato-Bold" if weight else "Lato",size); c.setFillColor(col(color)); c.drawString(x,H-y-size,s)
def right(s,x,y,size=11,weight=False,color=TEXT):
    c.setFont("Lato-Bold" if weight else "Lato",size); c.setFillColor(col(color)); c.drawRightString(x,H-y-size,s)
def para(s,x,y,w=CW,size=12,leading=None,weight=False,color=TEXT,markup=False):
    st=ParagraphStyle("p",fontName="Lato-Bold" if weight else "Lato",fontSize=size,leading=leading or size*1.35,textColor=col(color),spaceAfter=0)
    p=Paragraph(s if markup else escape(s),st)
    _,h=p.wrap(w,1000)
    if y+h>750: raise RuntimeError(f"Overflow {s}")
    p.drawOn(c,x,H-y-h); return y+h
def line(x1,y1,x2,y2,shade=LINE):
    c.setStrokeColor(col(shade)); c.setLineWidth(0.8); c.line(x1,H-y1,x2,H-y2)
def dot(symbol,x,y,shade,size=29):
    c.setFillColor(col(shade)); c.circle(x+size/2,H-y-size/2,size/2,fill=1,stroke=0)
    c.setFont("Lato-Bold",size*0.55); c.setFillColor(col(WHITE)); c.drawCentredString(x+size/2,H-y-size*.70,symbol)
def top(page,section=None):
    c.setFillColor(col(NAVY)); c.rect(0,H-50,W,50,stroke=0,fill=1)
    txt("MTM",M,10,22,True,WHITE); txt("RECEIVING APPLICATION",106,16,12,True,WHITE)
    right("DESIGN PREVIEW",W-M,17,10,True,"#C9DFE7")
    line(M,744,W-M,744)
    txt("MOCKUP  |  Changes since 6.0.0",M,754,9,False,SUB)
    right(f"{page} / 4",W-M,754,10,True,SUB)
    if section:
        c.bookmarkPage(section); c.addOutlineEntry(section,section,level=0)
        box(M,72,112,26,TINT[section],r=7); txt(section.upper(),M+12,77,11,True,COL[section])
def bottom(): c.showPage()
def section_head(section,title,location,summary):
    top({"New":2,"Updated":3,"Removed":4}[section],section)
    y=para(title,M,112,CW,29,32,True)
    txt(location,M,y+10,11,True,COL[section])
    return para(summary,M,y+35,CW,13,18)
def mini_action(title,body,y,shade=NAVY,tint=PALE):
    box(M,y,CW,91,tint,r=9); txt(title,M+16,y+11,12,True,shade)
    para(body,M+16,y+34,CW-32,12,16)
def check(x,y,marked):
    c.setFillColor(col(COL["Updated"] if marked else WHITE)); c.setStrokeColor(col(COL["Updated"] if marked else SUB))
    c.roundRect(x,H-y-16,16,16,3,stroke=1,fill=1)
    if marked:
        c.setStrokeColor(col(WHITE)); c.setLineWidth(1.8)
        c.line(x+3,H-y-8,x+7,H-y-12); c.line(x+7,H-y-12,x+13,H-y-4)

# Overview
top(1); c.bookmarkPage("Overview"); c.addOutlineEntry("Overview","Overview",0)
txt("UPDATE CATALOG",M,77,12,True,COL["Updated"])
txt(D["title"],M,101,40,True,NAVY); txt(D["subtitle"],M,151,28,True,NAVY)
para(D["description"],M,198,CW,15,21,color=SUB)
box(M,255,CW,105,TINT["Removed"],r=10)
txt("PAY ATTENTION TO",M+16,267,10,True,COL["Removed"])
txt("Scanner History is no longer in the navigation",M+16,286,17,True,NAVY)
para("For previous-session information, confirm the approved process. The Workbench and Settings tabs remain.",M+16,314,CW-32,12,16)
txt("Explore the example changes",M,382,21,True)
for i,item in enumerate(D["highlights"]):
    y=421+i*75
    box(M,y,CW,65,WHITE,LINE,r=8)
    cat=item["category"]; box(M+10,y+10,94,43,TINT[cat],r=7)
    txt(cat.upper(),M+20,y+24,11,True,COL[cat])
    txt(item["title"],M+118,y+10,14,True)
    para(item["description"],M+118,y+31,CW-165,10.5,13,color=SUB)
    right(str(item["page"]),W-M-14,y+24,13,True,COL[cat])
    c.linkRect("",cat,(M,H-y-65,W-M,H-y),relative=0,thickness=0)
line(M,660,W-M,660)
txt(D["label"],M,673,11,True,SUB)
para(D["notice"],M,693,CW,10.5,14,color=SUB)
bottom()

# New
d=D["new"]; y=section_head("New",d["title"],d["location"],d["summary"])
visual_y=252
box(M,visual_y,CW,292,PALE,LINE)
txt("Indicator location",M+16,visual_y+12,12,True)
box(M+16,visual_y+41,CW-32,48,WHITE,LINE,r=6)
txt("MTM Receiving Application",M+29,visual_y+55,12,True)
box(M+294,visual_y+49,146,32,PALE,LINE,r=6); txt("Search",M+307,visual_y+57,11,color=SUB)
dot("V",M+456,visual_y+50,COL["New"],30)
txt("Illustration, not a screenshot",M+16,visual_y+98,9.5,color=SUB)
for i,state in enumerate(d["states"]):
    yy=visual_y+123+i*38
    shade=[COL["New"],COL["Updated"],"#596B76",COL["Removed"]][i]
    dot(state["symbol"],M+19,yy,shade,25)
    txt(state["label"],M+56,yy-1,12,True)
    para(state["detail"],M+56,yy+15,CW-72,10.5,12,color=SUB)
txt("Why it matters",M,565,15,True)
para(d["why"],M,587,CW,12,16)
mini_action("What to do",d["action"],636,COL["New"],TINT["New"])
bottom()

# Updated
d=D["updated"]; section_head("Updated",d["title"],d["location"],d["summary"])
yy=236; w=257
for i,(label,marked,detail) in enumerate([("Before",False,d["before"]),("Now",True,d["after"])]):
    x=M+i*(w+14)
    box(x,yy,w,211,PALE,LINE,r=8)
    txt(label.upper(),x+14,yy+12,11,True,COL["Updated"] if marked else SUB)
    box(x+13,yy+38,w-26,119,WHITE,LINE,r=6)
    check(x+25,yy+51,marked); txt("Label group",x+49,yy+48,12,True)
    line(x+24,yy+75,x+w-25,yy+75)
    for j in range(3):
        check(x+32,yy+83+j*22,marked); txt(f"Label {j+1}",x+56,yy+82+j*22,10.5)
    para(detail,x+14,yy+167,w-28,11,14,color=SUB)
txt("Illustration, not a screenshot",M,455,9.5,color=SUB)
txt("Why it matters",M,481,15,True); para(d["why"],M,503,CW,12,16)
mini_action("What to do",d["action"],540,COL["Updated"],TINT["Updated"])
box(M,656,CW,70,WHITE,LINE,r=8)
txt("ALSO UPDATED",M+14,664,10,True,COL["Updated"]); txt(d["additional_title"],M+14,681,14,True)
para(d["additional_detail"],M+14,703,CW-28,10.5,12,color=SUB)
bottom()

# Removed
d=D["removed"]; section_head("Removed",d["title"],d["location"],d["summary"])
box(M,234,CW,216,PALE,LINE)
for i,(label,tabs) in enumerate([("PREVIOUS NAVIGATION",d["before_tabs"]),("CURRENT NAVIGATION",d["after_tabs"])]):
    y=250+i*83
    txt(label,M+16,y,11,True,SUB)
    box(M+16,y+25,CW-32,43,WHITE,LINE,r=6)
    for j,t in enumerate(tabs):
        x=M+28+j*145
        fill=TINT["Removed"] if t=="History" else (TINT["Updated"] if t=="Workbench" else PALE)
        box(x,y+33,133,27,fill,r=5)
        txt(t,x+12,y+38,11,True,COL["Removed"] if t=="History" else TEXT)
        if t=="History":
            c.setStrokeColor(col(COL["Removed"])); c.setLineWidth(1.3); c.line(x+11,H-y-47,x+68,H-y-47)
txt("Illustration, not a screenshot",M,458,9.5,color=SUB)
txt("Why it matters",M,481,15,True); para(d["why"],M,504,CW,12,16)
mini_action("What to do",d["action"],549,COL["Removed"],TINT["Removed"])
txt("Important distinction",M,660,12,True,COL["Removed"])
para(d["limitation"],M,681,CW,11,15,color=SUB)
bottom()
c.save()
print(P)
