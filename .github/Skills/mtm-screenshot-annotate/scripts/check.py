"""Strict authoring profile for schema 1. Python 3.10+, no dependencies."""
import argparse,json,struct,math,hashlib
from pathlib import Path
def need(ok,msg):
    if not ok: raise ValueError(msg)
def xy(a,n=4):
    if isinstance(a,dict): a=[a[k] for k in ('x','y','width','height')[:n]]
    need(len(a)==n and all(type(v) in (float,int) and math.isfinite(v) for v in a),'bad geometry')
    if n==4: need(min(a[2:])>0,'empty box')
    return list(a)
def inside(r,c):
    x,y,w,h=c
    a,b,u,v=r
    need(x<=a and y<=b and a+u<=x+w and b+v<=y+h,f'{r} outside {c}')
def overlap(r,s):
    return all(r[i]<s[i]+s[i+2] and s[i]<r[i]+r[i+2] for i in (0,1))
def check(folder,path,index=None):
    spec=json.loads(path.read_text(encoding='utf-8-sig'))
    need(spec['schemaVersion']==1 and spec['workflow']==folder.name and spec['images'],'wrong version, folder or empty spec')
    manifest=json.loads((folder/(folder.name+'.json')).read_text(encoding='utf-8-sig'))
    need(manifest['workflowName']==folder.name,'wrong manifest')
    files=[s['fileName'] for s in manifest['steps']]
    need(len(files)==len(set(files)) and set(files)=={p.name for p in (folder/'raw').glob('*.png')},'reconcile raw files and manifest')
    seen=set()
    for im in spec['images']:
        name=im['source']
        need(name in files and '/' not in name and chr(92) not in name and name.lower().endswith('.png'),'unknown source')
        print(name)
        for tag,f in [('in',name),('out',im.get('output') or name)]:
            key=(tag,f.casefold())
            need(key not in seen and f.lower().endswith('.png') and not any(c in f for c in '/:<>|?*"'+chr(92)),'duplicate or invalid filename')
            seen.add(key)
        raw=(folder/'raw'/name).read_bytes()
        if index:
            rows=json.loads(index.read_text())
            need(any(r['spec']==path.name and r['source']==name and r['sha256']==hashlib.sha256(raw).hexdigest() for r in rows),'capture changed, remeasure')
        need(raw[:8]==bytes.fromhex('89504e470d0a1a0a'),'bad PNG')
        frame=[0,0,*struct.unpack('>II',raw[16:24])]
        crop=xy(im.get('crop',frame))
        inside(crop,frame)
        masks=[]
        for k in ('redactions','highlights','callouts'):
            for m in im.get(k,[]):
                r=xy(m['box'])
                inside(r,crop)
                if k=='redactions':
                    need(m.get('mode')=='solid','use solid masks')
                    masks.append(r)
        calls=im.get('callouts',[])
        need([m['number'] for m in calls]==list(range(1,len(calls)+1)) and len(calls)<=3,'split or renumber')
        badges=[]
        for m in calls:
            b=xy(m['badge'],2)+[30,30]
            inside(b,crop)
            need(not any(overlap(b,r) for r in badges+[xy(c['box']) for c in calls]),'badge collision')
            badges.append(b)
        for z in im.get('zooms',[]):
            src,tgt=xy(z['source']),xy(z['target'])
            inside(src,crop);inside(tgt,crop)
            need(not any(overlap(r,src) or overlap(r,tgt) for r in masks),'zoom conflicts with redaction')
        for a in im.get('arrows',[]):
            for k in ('from','to','labelPosition'):
                if k in a: inside(xy(a[k],2)+[1,1],crop)
            need(xy(a['from'],2)!=xy(a['to'],2),'zero arrow')
        for c in im.get('captions',[]):
            if 'position' in c: inside(xy(c['position'],2)+[1,1],crop)
    print('Profile passed. Inspect text, targets, privacy and final size manually.')
if __name__=='__main__':
    p=argparse.ArgumentParser()
    for k in ['folder','spec','--index']: p.add_argument(k,type=Path)
    a=p.parse_args()
    try: check(a.folder,a.spec,a.index)
    except (OSError,ValueError,KeyError,TypeError,IndexError,struct.error) as e: p.error(str(e))
