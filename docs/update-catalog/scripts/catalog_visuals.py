"""Source-informed schematic diagrams for the release catalog (not UI screenshots)."""
from pathlib import Path
from io import BytesIO
from xml.sax.saxutils import escape
import fitz
from reportlab.pdfgen import canvas
from reportlab.lib.colors import HexColor
from reportlab.platypus import Paragraph
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfbase import pdfmetrics

NAVY="#172C3B"; TEXT="#182A35"; SUB="#465B66"; LINE="#CBD9DF"; PALE="#F2F6F7"
WHITE="#FFFFFF"; GREEN="#176E57"; BLUE="#215D9A"; RED="#A4482D"
MINT="#E9F5EF"; SKY="#EAF2FA"; SAND="#F8EFEA"; GRAY="#EDF1F3"
WIDTH=498

class Diagram:
    def __init__(self,h):
        self.h=h; self.buf=BytesIO()
        self.c=canvas.Canvas(self.buf,pagesize=(WIDTH,h),pageCompression=1,invariant=True)
        self.rect(0,0,WIDTH,h,PALE,LINE,7)
    def rect(self,x,y,w,h,fill=WHITE,stroke=LINE,r=5):
        self.c.setFillColor(HexColor(fill)); self.c.setStrokeColor(HexColor(stroke)); self.c.setLineWidth(.8)
        self.c.roundRect(x,self.h-y-h,w,h,r,fill=1,stroke=1)
    def text(self,s,x,y,w,size=11,bold=False,color=TEXT,center=False):
        st=ParagraphStyle("diagram",fontName="Lato-Bold" if bold else "Lato",fontSize=size,leading=size*1.19,textColor=HexColor(color),alignment=1 if center else 0)
        p=Paragraph(escape(s),st); _,h=p.wrap(w,999)
        if x<0 or y<0 or x+w>WIDTH+.1 or y+h>self.h: raise ValueError(f"Diagram overflow {s}: {x},{y},{w},{h}")
        p.drawOn(self.c,x,self.h-y-h);return h
    def hline(self,x1,y,x2,color=LINE):
        self.c.setStrokeColor(HexColor(color));self.c.setLineWidth(.8);self.c.line(x1,self.h-y,x2,self.h-y)
    def arrow(self,x1,y,x2):
        self.c.setStrokeColor(HexColor(BLUE));self.c.setFillColor(HexColor(BLUE));self.c.setLineWidth(1.3)
        self.c.line(x1,self.h-y,x2-4,self.h-y)
        p=self.c.beginPath();p.moveTo(x2,self.h-y);p.lineTo(x2-5,self.h-y+3);p.lineTo(x2-5,self.h-y-3);p.close()
        self.c.drawPath(p,fill=1,stroke=0)
    def symbol(self,s,x,y,bg=BLUE):
        self.c.setFillColor(HexColor(bg)); self.c.circle(x+11,self.h-y-11,11,fill=1,stroke=0)
        self.text(s,x,y+3,22,12,True,WHITE,True)
    def flow(self,boxes,y=13,h=65):
        gap=22;w=(WIDTH-24-gap*(len(boxes)-1))/len(boxes)
        for i,(title,detail,fill,accent) in enumerate(boxes):
            x=12+i*(w+gap);self.rect(x,y,w,h,fill,LINE)
            th=self.text(title,x+8,y+8,w-16,11.5,True,accent)
            if detail:self.text(detail,x+8,y+13+th,w-16,10.5,color=SUB)
            if i<len(boxes)-1:self.arrow(x+w+3,y+h/2,x+w+gap-3)
    def save(self,path):
        self.c.showPage();self.c.save()
        with fitz.open(stream=self.buf.getvalue(),filetype="pdf") as pdf:
            pdf[0].get_pixmap(matrix=fitz.Matrix(3,3),alpha=False).save(str(path))

def make_illustration(path: Path,kind: str):
    if kind=="label-printing":
        d=Diagram(94)
        d.flow([("Print action","Workflow Print menu",WHITE,BLUE),("Print Preview","Review the label",SKY,BLUE),("Printer + tray","Saved per print type",MINT,GREEN)],13,68)
    elif kind=="print-labels-hub":
        d=Diagram(149)
        for i,(label,detail) in enumerate([
          ("Location Labels","Rack, Home and Die"),("Saved & Reprint","Saved labels, master labels, reprint"),("Reporting","Reports and printable documents"),("Analysis","Stock & Supply reports"),("Utilities","Message, Raffle and Mini Part labels")]):
            y=9+i*26;d.rect(10,y,155,23,WHITE,LINE,4);d.text(label,18,y+4,139,11,True,BLUE)
            d.text(detail,176,y+4,310,10.5)
    elif kind=="receiving-batch":
        d=Diagram(121)
        d.rect(10,11,135,99,WHITE,LINE);d.text("Selected loads",18,19,119,11,True)
        for i in range(3):
            y=39+i*20;d.rect(20,y,12,12,SKY,BLUE,2);d.text("X",20,y,12,10,True,BLUE,True);d.text(f"Example load {i+1}",39,y-1,100,10.5)
        d.arrow(148,60,172)
        d.rect(175,11,152,99,SKY,LINE);d.text("Review batch edit",184,19,134,11,True,BLUE)
        d.text("Change one field across selected rows.",184,39,134,10.5)
        d.text("Review before saving.",184,79,134,10.5,True)
        d.arrow(330,60,354);d.rect(357,11,131,99,MINT,LINE)
        d.text("Save changes",365,19,115,11,True,GREEN);d.text("Printed record of the changes",365,40,115,10.5)
    elif kind=="cache-source":
        d=Diagram(118)
        for i,(symbol,label,detail,accent) in enumerate([("V","Live database","Infor Visual is responding.",GREEN),("C","Saved copy","Results may be older.",BLUE),("?","Checking","Connection check in progress.",SUB),("!","Unavailable","Neither source can be read.",RED)]):
            x=10+(i%2)*244;y=10+(i//2)*52;d.rect(x,y,234,46,WHITE,LINE,5);d.symbol(symbol,x+9,y+10,accent);d.text(label,x+39,y+6,185,11,True,accent);d.text(detail,x+39,y+23,185,10.5)
    elif kind=="titlebar-status":
        d=Diagram(106)
        for i,(title,detail,fill,accent,version) in enumerate([("Version matches","Running and required versions match.",MINT,GREEN,"v7.0.0"),("Version differs","Startup warns; report the mismatch.",SAND,RED,"v7.0.0")]):
            x=10+i*244;d.rect(x,10,234,86,WHITE,LINE)
            d.text(title,x+10,17,214,11,True,accent)
            d.rect(x+10,35,68,23,fill,accent);d.text(version,x+13,40,62,11,True,accent,True)
            d.symbol("V",x+87,35,GREEN);d.text("Source",x+116,40,107,10.5,color=SUB)
            d.text(detail,x+10,65,214,10.5,color=SUB)
    elif kind=="load-entry":
        d=Diagram(145)
        d.rect(10,10,478,125,WHITE,LINE);d.text("Example part  |  Example PO",20,18,321,11,True)
        d.rect(338,15,140,20,MINT,GREEN);d.text("Qty Remaining: 100",341,19,134,10.5,True,GREEN,True)
        d.hline(20,43,478)
        for i,(label,value) in enumerate([("Number of Labels","1"),("Location (Optional)","Example A")]):
            x=20+i*232;d.text(label,x,49,216,10.5,True);d.rect(x,65,216,23,WHITE,LINE);d.text(value,x+7,69,202,11)
        d.text("Recommended Locations",20,94,457,10.5,True)
        for i,(label,qty) in enumerate([("Example A","50"),("Example B","25"),("Example C","10")]):
            x=20+i*154;d.rect(x,111,148,17,SKY,LINE,3);d.text(label+"  |  "+qty,x+3,112,142,10.5,False,BLUE,True)
    elif kind=="dunnage-cards":
        d=Diagram(108)
        d.rect(10,10,145,88,WHITE,LINE);d.rect(19,18,127,46,GRAY,LINE);d.text("Part image",24,33,117,11,color=SUB,center=True);d.text("Example part",19,72,127,11,True)
        d.arrow(160,53,191)
        d.rect(195,10,293,88,NAVY,NAVY);d.rect(205,19,273,45,WHITE,LINE);d.text("Enlarged part image",210,34,263,11,color=SUB,center=True)
        d.text("Example part  |  Example category",205,73,273,10.5,True,WHITE)
    elif kind=="reconciliation":
        d=Diagram(111)
        d.flow([("Receipt location","Start with the received quantity.",WHITE,BLUE),("Related transfers","Follow material in time order.",SKY,BLUE),("Destination","Identify where material arrived.",MINT,GREEN)],10,74)
        d.text("Transfers counted for this group cannot exceed its received quantity for the day.",14,89,470,10.5,False,SUB)
    elif kind=="reporting":
        d=Diagram(132)
        d.rect(10,10,172,112,WHITE,LINE);d.text("REPORT",20,18,148,11,True,NAVY)
        for i in range(3):d.rect(20+i*50,37,45,17,SKY,LINE,2)
        for y in [62,72,82,92]:d.hline(20,y,172)
        d.rect(20,99,43,15,GRAY,LINE,2);d.rect(68,99,43,15,GRAY,LINE,2)
        d.text("Portrait format",201,16,274,12,True,BLUE)
        for i,t in enumerate(["Summary totals","Individual detail rows","Dunnage image cards","Save to PDF"]):
            d.rect(202,40+i*20,6,6,BLUE,BLUE,1);d.text(t,216,36+i*20,259,10.5)
    elif kind=="clear-label":
        d=Diagram(135);d.rect(10,10,478,115,WHITE,LINE)
        d.text("Clear Label Data - review queued rows",20,18,455,12,True,NAVY)
        xs=[20,105,161,255,374];ws=[80,52,88,113,101]
        d.rect(18,40,462,20,SKY,LINE,3)
        for x,w,t in zip(xs,ws,["Item","Quantity","Owner","Entered","Age"]):d.text(t,x+3,43,w-3,10.5,True)
        for i,row in enumerate([["Example A","12","Operator A","Today, 8:00 AM","20 min"],["Example B","4","Operator A","Today, 8:15 AM","5 min"]]):
            y=64+i*20
            for x,w,t in zip(xs,ws,row):d.text(t,x+3,y,w-3,10.5)
            d.hline(20,y+15,478)
        d.text("Confirm only after reviewing the rows and the clear scope.",20,105,457,10.5,True,RED)
    elif kind=="print-preview":
        d=Diagram(119)
        for i,(label,ctrl,note,fill,accent) in enumerate([("Loading","Print unavailable","Wait until the page is ready.",GRAY,SUB),("Ready","Print available","Review page, printer and tray.",MINT,GREEN)]):
            x=10+i*244;d.rect(x,10,234,99,WHITE,LINE);d.text(label,x+10,18,214,11.5,True,accent)
            d.rect(x+10,38,54,59,PALE,LINE)
            for yy in [49,57,65]:d.hline(x+18,yy,x+56)
            d.rect(x+75,40,149,25,fill,LINE);d.text(ctrl,x+80,46,139,10.5,True,accent,True)
            d.text(note,x+75,71,146,10.5)
    elif kind=="scanner-controls":
        d=Diagram(133)
        d.rect(10,10,232,113,WHITE,LINE);d.text("Workbench",19,17,214,12,True,BLUE)
        d.text("The active edit row is highlighted.",19,35,214,10.5,color=SUB)
        for i in range(3):
            y=57+i*20;d.rect(19,y,214,17,SKY if i==1 else PALE,BLUE if i==1 else LINE,3)
            d.text("Example row "+str(i+1)+(" - active" if i==1 else ""),25,y+1,200,10.5,i==1,BLUE if i==1 else TEXT)
        d.rect(254,10,234,113,WHITE,LINE);d.text("Stock-location picker",263,17,215,12,True,BLUE)
        d.rect(263,38,103,22,SKY,LINE);d.text("Select All",267,42,95,10.5,True,BLUE,True)
        d.rect(372,38,107,22,GRAY,LINE);d.text("Select None",376,42,99,10.5,True,SUB,True)
        for i,label in enumerate(["Example location A","Example location B"]):
            y=70+i*20;d.rect(263,y,14,14,SKY,BLUE,2);d.text("X",263,y,14,10.5,True,BLUE,True);d.text(label,284,y,193,10.5)
        d.text("Quantity entry accepts calculations.",263,108,216,10.5,False,SUB)
    elif kind=="scanner-nav-removed":
        d=Diagram(99)
        for i,(tag,labels) in enumerate([("Before",["Workbench","History","Settings"]),("Now",["Workbench","Settings"])]):
            y=10+i*43;d.text(tag,12,y+10,58,11,True,SUB)
            for j,t in enumerate(labels):
                x=74+j*137;removed=t=="History";d.rect(x,y,128,32,SAND if removed else WHITE,RED if removed else LINE)
                d.text(t,x+7,y+8,114,11.5,True,RED if removed else TEXT,True)
                if removed:d.hline(x+29,y+17,x+99,RED)
    elif kind=="label-overlay-removed":
        d=Diagram(105);d.flow([("Before: Label Overlay","Tags, cut-out cards and separate setup",SAND,RED),("Now: Print actions","Print Label, Saved Labels and lot-code cards",WHITE,BLUE),("Shared preview","Printer and tray settings",MINT,GREEN)],10,84)
    else:
        raise ValueError(f"Unsupported illustration: {kind}")
    d.save(path)
