#!/usr/bin/env python3
"""Offline integrity check for action map, visual references, assets and Markdown links.
This does not run WinUI, render mockups, or validate printer geometry."""
from pathlib import Path
from html.parser import HTMLParser
from urllib.parse import urlsplit, unquote
import json,re,struct,sys
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'design/source'
entries=json.loads((SOURCE/'mockup-manifest.json').read_text())
actions=json.loads((ROOT/'design/action-map.json').read_text())
errors=[]
def fail(msg): errors.append(msg)
class Links(HTMLParser):
    def __init__(self): super().__init__(); self.links=[]
    def handle_starttag(self,tag,attrs):
        for k,v in attrs:
            if k in ('src','href') and v: self.links.append(v)
def resolve(owner,path):
    u=urlsplit(path)
    if u.scheme or u.netloc or not u.path: return
    p=(owner.parent/unquote(u.path)).resolve()
    if not p.exists(): fail(f'{owner.relative_to(ROOT)} -> missing {path}')
    elif ROOT not in p.parents and p!=ROOT: fail(f'{owner.relative_to(ROOT)} -> outside kit {path}')
mapped={(r['type'],r['key']) for r in entries}
if len(actions)!=14 or len({x['action'] for x in actions})!=14: fail('Expected exactly 14 actions')
if len(entries)!=38 or sum(e['type']=='ui' for e in entries)!=17 or sum(e['type']=='print' for e in entries)!=21: fail('Expected 17 UI and 21 print entries')
if len(mapped)!=len(entries): fail('Duplicate manifest keys')
for r in entries:
    if not (SOURCE/r['source']).is_file(): fail(f'Missing mockup source: {r}')
for a in actions:
    if ('ui',a['ui']) not in mapped: fail(f'Missing UI: {a}')
    for p in a['print']:
        if ('print',p) not in mapped: fail(f'Missing print: {a["action"]}: {p}')
    f=SOURCE/'assets'/f'{a["icon"]}.png'
    if not f.is_file(): fail(f'Missing icon: {f}')
    else:
        with f.open('rb') as z: header=z.read(24)
        if header[:8]!=b'\x89PNG\r\n\x1a\n': fail(f'Not PNG: {f}')
        elif len(header)==24:
            w,h=struct.unpack('>II',header[16:24])
            if w!=h: fail(f'Non-square art: {f.name} {w}×{h}')
for p in ROOT.rglob('*.html'):
    parser=Links(); parser.feed(p.read_text(encoding='utf8'))
    for path in parser.links: resolve(p,path)
for p in ROOT.rglob('*.md'):
    for path in re.findall(r'\[[^\]]*\]\(([^)]+)\)',p.read_text(encoding='utf8')):
        resolve(p,path)
# Required files
for n in ['README.md','AGENT-PROMPT.md','implementation/01-REPOSITORY-AUDIT.md','implementation/02-UI-REFACTOR.md','implementation/03-PRINT-REFACTOR.md','implementation/04-ACTION-SPECS.md','implementation/05-IMPLEMENTATION-ORDER.md','validation/QA-CHECKLIST.md','design/index.html']:
    if not (ROOT/n).is_file(): fail('Missing '+n)
if errors:
    print('\n'.join(errors)); sys.exit(1)
print(f'PASS: {len(actions)} action mappings; {len(entries)} mockups; local asset/link checks; required files present.')
