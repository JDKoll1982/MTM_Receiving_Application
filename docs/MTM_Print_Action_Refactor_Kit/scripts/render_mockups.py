#!/usr/bin/env python3
"""Optional mockup regeneration: Python Playwright and local Chromium required.
No network, production app, or database access at runtime. HTML/CSS source only."""
import json,os
from pathlib import Path
from playwright.sync_api import sync_playwright
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'design/source'
entries=json.loads((SRC/'mockup-manifest.json').read_text())
with sync_playwright() as p:
    opts={'headless':True,'args':['--no-sandbox']}
    chrome=os.environ.get('CHROMIUM_PATH')
    if chrome: opts['executable_path']=chrome
    browser=p.chromium.launch(**opts)
    for kind in ['print','ui']:
        (ROOT/'design'/kind).mkdir(parents=True,exist_ok=True)
        for item in [s for s in entries if s['type']==kind]:
            page=browser.new_page(viewport={'width':1440 if kind=='ui' else 1200,'height':900 if kind=='ui' else 1160},device_scale_factor=1)
            page.goto((SRC/item['source']).as_uri(),wait_until='load')
            page.evaluate("document.fonts.ready")
            page.wait_for_timeout(60)
            loc=page.locator('.scene' if kind=='ui' else '.paper')
            if kind=='print':
                # Check all content fits inside page; footer may be absolutely positioned.
                overflow=page.locator('.paper').evaluate("el => ({scroll:el.scrollHeight, client:el.clientHeight, sw:el.scrollWidth,cw:el.clientWidth})")
                if overflow['scroll']>overflow['client']+2 or overflow['sw']>overflow['cw']+2:
                    print('OVERFLOW',item['key'],overflow)
            out=ROOT/'design'/kind/(item['key']+'.png')
            loc.screenshot(path=str(out),animations='disabled')
            page.close()
            print(out.relative_to(ROOT))
    browser.close()
