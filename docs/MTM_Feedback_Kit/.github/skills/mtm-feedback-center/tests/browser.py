from playwright.sync_api import sync_playwright
from pathlib import Path
with sync_playwright() as p:
 b=p.chromium.launch()
 t=b.new_page(); errors=[];t.on('pageerror',lambda e:errors.append(str(e)))
 t.goto(Path('mockups/index.html').resolve().as_uri())
 for w in [1280,768,360]:
  t.set_viewport_size({'width':w,'height':960})
  for i in range(6):
   t.locator('nav button').nth(i).click(timeout=1500)
   if i==5:t.locator('#accept').click()
   assert t.evaluate('document.documentElement.scrollWidth<=innerWidth && document.querySelector("main").scrollWidth<=document.querySelector("main").clientWidth'),(w,i)
   if i<2:
    t.get_by_role('button',name='Review submission').click(timeout=1500)
    t.locator('#accept').click()
   if i==0:
    t.get_by_text('Preview screenshot').click();t.locator('#accept').click()
  t.get_by_role('button',name='Switch theme').click()
 print(errors);assert not errors
 b.close()
