from __future__ import annotations

import argparse
from pathlib import Path
import fitz
from PIL import Image, ImageOps, ImageDraw


def main():
    parser=argparse.ArgumentParser(description="Render every PDF page to PNG and create a review contact sheet")
    parser.add_argument("--pdf",required=True,type=Path)
    parser.add_argument("--out-dir",required=True,type=Path)
    parser.add_argument("--dpi",type=int,default=180)
    args=parser.parse_args()
    if args.dpi < 100 or args.dpi > 400:
        parser.error("--dpi must be between 100 and 400")
    args.out_dir.mkdir(parents=True,exist_ok=True)
    doc=fitz.open(args.pdf)
    images=[]
    zoom=args.dpi/72
    matrix=fitz.Matrix(zoom,zoom)
    for i,page in enumerate(doc, start=1):
        pix=page.get_pixmap(matrix=matrix,alpha=False)
        path=args.out_dir/f"page-{i:02d}.png"
        pix.save(path)
        img=Image.open(path).convert("RGB")
        images.append(img)
        print(f"Rendered {path} ({img.width}x{img.height})")
    if not images:
        raise SystemExit("PDF has no pages")
    thumb_w=340
    thumbs=[]
    for i,img in enumerate(images,start=1):
        ratio=thumb_w/img.width
        thumb=img.resize((thumb_w,int(img.height*ratio)))
        canvas=Image.new("RGB",(thumb_w+24,thumb.height+48),"#e9edf0")
        canvas.paste(thumb,(12,32))
        ImageDraw.Draw(canvas).text((12,10),f"PAGE {i}",fill="#152a42")
        thumbs.append(canvas)
    cols=2 if len(thumbs)>1 else 1
    rows=(len(thumbs)+cols-1)//cols
    cell_w=max(x.width for x in thumbs); cell_h=max(x.height for x in thumbs)
    sheet=Image.new("RGB",(cols*cell_w+24,(rows)*cell_h+24),"#d9e1e7")
    for idx,img in enumerate(thumbs):
        x=12+(idx%cols)*cell_w; y=12+(idx//cols)*cell_h
        sheet.paste(img,(x,y))
    contact=args.out_dir/"contact-sheet.png"
    sheet.save(contact)
    print(f"Contact sheet: {contact}")
    print("Review every full-size page PNG; the contact sheet is not a substitute.")

if __name__=="__main__":
    main()
