// Headless behavior test using a minimal DOM stub. Run from the kit root.
const fs=require('node:fs'), vm=require('node:vm'), assert=require('node:assert/strict');
const html=fs.readFileSync('mockups/index.html','utf8');
const s={};for(const key of ['heading','message','tabs','note','popup','accept','screen','summary'])s[key]={};
s.popup.showModal=()=>s.open=true;s.popup.close=()=>s.open=false;
s.document={getElementById:id=>s[id],querySelector:()=>({checked:true}),querySelectorAll:()=>[{value:'Test title'}]};
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0],s);
for(const [i,expected] of ['What were','Main benefit','Latest update','Upvote','Save review','Show error'].entries()){
 s.go(i);assert.ok(s.screen.innerHTML.includes(expected),expected);
 if(i<2){s.review();assert.ok(s.summary.innerText.includes('Test title'));s.accept.onclick();assert.ok(s.note.textContent.includes('Nothing was sent'))}
}
assert.ok(s.open);s.accept.onclick();assert.ok(s.note.textContent.includes('ERR-0084'));
s.shot();s.accept.onclick();s.review();assert.ok(s.summary.innerText.includes('screenshot included'));
console.log('6 screens, review, error routing and screenshot toggle passed');
for(const key of ['logo','menu','theme','person','divider','chromeButtons','pageTitle'])s[key]={};
let dark=false;
s.document.body={classList:{toggle:()=>dark=!dark}};
s.document.querySelector=()=>({classList:{remove:()=>{}}});
const fields=[{type:'text',value:'Preserved title'},{type:'checkbox',checked:true}];
s.document.querySelectorAll=()=>fields;
s.init();s.toggleTheme();assert.ok(dark);s.toggleTheme();assert.ok(!dark);
s.go(0);fields[0].value='Preserved title';fields[1].checked=true;
s.go(3);fields[0].value='';fields[1].checked=false;s.go(0);
assert.equal(fields[0].value,'Preserved title');assert.ok(fields[1].checked);
assert.equal(s.pageTitle.textContent,'Report a problem');
assert.equal(s.tabs.innerHTML.match(/aria-pressed="true"/g).length,1);
assert.equal(s.tabs.innerHTML.match(/<svg/g).length,6);
console.log('Theme, navigation selection, icon count and in-memory draft checks passed');
for(const [route,count] of [[2,3],[3,2],[4,3]]){
 s.go(route);
 const cards=Array.from(s.screen.innerHTML.matchAll(/<article class="item( selected)?">([\s\S]*?)<\/article>/g));
 assert.equal(cards.length,count);
 assert.equal(cards.filter(x=>x[1]).length,route===3?0:1);
 for(const [, ,body] of cards){assert.ok(body.includes('class="tag '));assert.ok(body.includes('<h3>'));assert.ok(body.includes('<p>'))}
 if(route===3){
  assert.ok(cards[0][2].includes('I’m affected too')&&!cards[0][2].includes('Upvote'));
  assert.ok(cards[1][2].includes('Upvote')&&!cards[1][2].includes('I’m affected too'));
 }
}
console.log('8 separate cards, status labels, selected records and action placement passed');
