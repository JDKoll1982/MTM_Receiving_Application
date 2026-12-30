"""Check a dedicated render directory. Python 3.10+."""
from pathlib import Path
import json,struct,sys
def size(p):
    with p.open('rb') as f: b=f.read(24)
    if b[:8]!=bytes.fromhex('89504e470d0a1a0a') or b[12:16]!=b'IHDR':raise ValueError(p)
    return struct.unpack('>II',b[16:])
def review(folder,spec,stage):
    rows=json.loads(spec.read_text(encoding='utf-8-sig'))['images']
    expected=[r.get('output') or r['source'] for r in rows]
    if not rows or len(set(s.casefold() for s in expected))!=len(rows) or set(expected)!={p.name for p in stage.iterdir()}:
        raise ValueError('Missing, extra or duplicate output')
    for r,out in zip(rows,expected):
        src=r['source']
        if any('/' in s or chr(92) in s or ':' in s for s in (src,out)): raise ValueError('Use leaf names')
        w,h=size(folder/'raw'/src)
        crop=r.get('crop')
        if crop:
            w,h=(crop['width'],crop['height']) if isinstance(crop,dict) else crop[2:]
        if not float(w).is_integer() or not float(h).is_integer():raise ValueError('Use integer crop dimensions for review')
        title=r.get('titleBar') or {}
        if (title.get('text') or '').strip():
            band=title.get('height',64)
            h+=min(200,max(32,band if band>0 else 64))
        if size(stage/out)!=(w,h): raise ValueError(f'{out} expected {w} x {h}')
    print(len(rows),'headers match. Inspect all images.')
if __name__=='__main__':
    if len(sys.argv)!=4:raise SystemExit('review.py WORKFLOW SPEC STAGE')
    review(*map(Path,sys.argv[1:]))
