const {chromium}=require(process.env.PLAYWRIGHT_HOME || 'playwright');
const path=require("node:path"),url=require("node:url"),fs=require("node:fs");
const [folder,out]=process.argv.slice(2)
fs.mkdirSync(out,{recursive:true})
async function main(){
const browser=await chromium.launch({headless:true,executablePath:process.env.EDGE_BIN,args:['--disable-background-networking','--disable-sync','--disable-default-apps','--no-first-run','--disable-extensions','--no-default-browser-check','--disable-component-update','--metrics-recording-only','--disable-gpu']})
try{
const page=await browser.newPage({viewport:{width:1440,height:1000},deviceScaleFactor:1,locale:"zh-CN",offline:true})
const errors=[]
page.on('pageerror',error=>errors.push(error.toString()))
page.on('request',r=>{if(!r.url().startsWith("file:")&&!r.url().startsWith("data:")) errors.push("Nonlocal request "+r.url().slice(0,90))})
async function local(file){await page.goto(url.pathToFileURL(path.join(folder,file)).toString(),{waitUntil:'load'});await page.evaluate(()=>document.fonts.ready)}
async function pic(file){await page.screenshot({path:path.join(out,file+'.png'),animations:'disabled'})}

const assert=require('node:assert/strict')
const select=x=>page.locator(x).first()
const click=x=>select(x).click({timeout:2400})
async function fit(stage){
  const r=await page.evaluate(()=>{
    const d=document.documentElement
    const labels=Array.from(document.querySelectorAll("body button,#name,#personalTitle,#honors span,.facts dd,.record dt,.leader,.numbers>div,.tabs button,.intro,.info,.summary,.series"))
    return {w:d.clientWidth,doc:d.scrollWidth,clip:labels.filter(a=>a.offsetWidth&&a.scrollWidth>a.clientWidth+3).slice(0,5).map(a=>[a.id||a.className,a.textContent.slice(0,18),a.scrollWidth-a.clientWidth])}
  })
  if(r.w!==r.doc || r.clip.length)errors.push([stage,r])
}
for(const [width,height] of [[1440,1000],[390,844],[320,730],[768,930],[1024,768],[1920,1080]]){
    await page.setViewportSize({width,height})
    await local("sample.html")
    await fit("people")
    if(width===1440||width===390)await pic(width===1440?'export':'mobile')
    await click('#rows button')
    assert.equal((await select('#name').textContent()).trim(),'曹且')
    assert.equal((await select('#personalTitle').textContent()).trim(),'白马先锋')
    assert.equal((await select('#totalKills').textContent()).trim(),'43')
    assert((await select('#honors').textContent()).includes('初破强敌'))
    await fit('details')
    await click('#totalKills')
    assert(await select('#personKills').isVisible())
    assert.match(await select('#personKills').textContent(),/虎豹骑/)
    assert.match(await select('#personKills').textContent(),/兵种未详/)
    await fit('kill breakdown')
    await click('#totalKills')
    assert(!(await select('#personKills').isVisible()))
    if(width===390)await pic('mobile-details')
    await click('#lookUp')
    assert(await select('#chronicle').isVisible())
    await fit('battle filter')
    if(await select('#battleList button').isVisible())await click('#battleList button')
    await fit("battle person")
    await click('#armyRows button')
    assert(await select('#details').isVisible())
    await click('#returnWar')
    assert(await select('#warTitle').isVisible())
    await click('#openLedger')
    if(width<=900&&await select('#back').isVisible())await click('#back')
    await select('#query').fill('虎牢卫士')
    assert.equal(await page.locator('#rows button').count(),1)
    await click('#rows button')
    assert.equal(await select('#name').textContent(),'申进')
    assert.equal(await select('#personalTitle').textContent(),'虎牢卫士')
    await fit('companion')
    if(width<=900&&await select('#back').isVisible())await click('#back')
    await select('#query').fill('无此将士')
    assert(await select('#empty').isVisible())
    await click('#reset')
    if(await select('#next').isEnabled()){
        await click('#next')
        await click('#prev')
    }
    await click('#openWar')
    await select('#battleSearch').fill('虎牢关')
    await click('#battleList button')
    assert((await select('#warTitle').textContent()).includes('虎牢关'))
    await fit("war")
    if(width===1440)await pic("war")
    if(width===1440||width===390){
        await page.evaluate(()=>{
            const r=data.reports.find(b=>b.rows.length).rows[0]
            r[6]=["敌将甲","敌将乙"]
        })
        if(await select('#backWar').isVisible())await click('#backWar')
        await select('#battleSearch').fill("敌将乙",{timeout:3000})
        assert.equal(await page.locator('#battleList button').count(),1)
        await click('#battleList button')
        await page.selectOption('#role','officers')
        assert.equal(await page.locator('#armyRows button').count(),1)
        assert((await select('#armyRows').textContent()).includes('击败敌将 敌将甲、敌将乙'))
        await fit("officer victories")
    }
    await click('#openStats')
    await fit('summary')
    if(width===1440)await pic("stats")
    for(const type of ["kills","force","elites","loss"]){
        await click('[data-metric="'+type+'"]')
        await click('#byWar')
        assert(await select('#trend').isVisible())
        await fit('trend '+type)
        await click('#byYear')
    }
    await click('#leaders button')
    assert(await select('#details').isVisible())
    console.log("person, honors, battle, filter, timeline, chart & ranking: "+width)
}
await local("origins.html")
assert((await page.locator('body').textContent()).includes("酒馆"))
assert((await page.content()).includes("收留官渡败卒"))
assert(!(await page.content()).includes("随机事件"))
console.log("origins loaded")

await page.setViewportSize({width:1440,height:930})
await local("compare.html")
const opts=await page.locator('#pick option').evaluateAll(choices=>choices.map(x=>x.value))
assert.equal(opts.length,173)
assert.equal(new Set(opts).size,opts.length)
assert(['personal-post','hall-duty','pick-person','hall-start','hall-plan','hall-general','lessons','specialty','trait-guide','merits','colours','old-guard','battle-drill','hall-gear','hall-grant'].every(k=>opts.includes(k)))
assert(['page-jump','dispatch-leaders','personal-reports','officer-rank'].every(k=>opts.includes(k)))
assert(opts.includes("dispatch-sides") && opts.includes("dispatch-rivals") && opts.includes("officer-battle") && opts.includes("posting") && opts.includes("posting-return"))
assert(opts.includes("history-expanded") && opts.includes("kill-fights") && opts.includes("kill-legacy") && opts.includes("sort-menu") && opts.includes("filter-menu"))
assert.equal(await page.locator('#pick').inputValue(),'v55-order')
assert(!(await page.locator('#skill-note').isVisible()))
assert.match(await page.locator('#after').textContent(),/5\.5\.0/)
for(const key of ['v55-order','v55-sites','v55-reply','v55-major','v55-key','v54-orders','v54-march','v54-retreat','v53-letter','v53-inbox','v53-rule','v53-relief','v53-intel','v52-bounty','v51-courses','v51-merit','v51-rank','v51-office','v51-heir','v51-tree','reunion51','deputy-candidates','lessons','officer','trait-guide','merits','colours','livery','camp-orders','memorial50','specialty','atlas','atlas-pass','attributes','grade-edit','grade-prompt','silver-morale','service-summary','pick-person','hall-start','hall-plan','hall-general','generals','camp-teams','pick-multi','kit-name','hall-duty','personal-post']){
    await click('[data-key="'+key+'"]')
    assert.equal(await page.locator('#pick').inputValue(),key)
    assert.equal(await page.locator('#skill-note').isVisible(),['attributes','lessons','specialty','v51-courses'].includes(key))
    assert.equal(await page.locator('#direct').getAttribute('href'),'previews/'+key+'.webp')
    assert.equal(await page.locator('#modern').getAttribute('src'),'previews/'+key+'.webp')
    assert(await page.isDisabled('#compare'))
}
await click('[data-key="officer"]')
assert.equal(await page.locator('#pick').inputValue(),'officer')
assert(await page.isDisabled('#compare'))
let old=0
for(const value of opts){
    await page.selectOption('#pick',value)
    await page.evaluate(()=>document.querySelector('#modern').decode())
    assert.equal(await page.locator('#modern').evaluate(i=>i.naturalWidth),1860)
    if(!(await page.isDisabled('#compare'))){
        old++
        await page.evaluate(()=>document.querySelector('#legacy').decode())
        assert.equal(await page.locator('#legacy').evaluate(i=>i.naturalWidth),1780)
    }
}
assert.equal(old,31)
await click('[data-key="layout"]')
await click('#compare')
await page.locator('#position').fill('39')
assert.equal(await page.locator('#frame').evaluate(d=>d.style.getPropertyValue('--amount')),'39%')
await page.evaluate(()=>Promise.all([...document.images].map(i=>i.decode())))
await pic('gallery')
await click('#before')
assert(await page.locator('#mask').isVisible())
await click('#after')
assert(!(await page.locator('#mask').isVisible()))
await click('#zoom')
assert(await page.locator('#frame').evaluate(x=>x.offsetWidth===1860))
await click('#zoom')
await click('#next');assert.equal(await page.locator('#pick').inputValue(),'home')
assert(await page.isDisabled('#compare'))
await click('#prev')
await page.setViewportSize({width:345,height:712});await fit("comparison")
console.log('173 local previews, 31 baseline matches, appointment and hall shortcuts, version toggles, slider, zoom and narrow layout passed')

if(errors.length)console.log(JSON.stringify(errors.slice(0,7)))

if(errors.length)throw Error(errors.join('\n'))
}finally{await browser.close()}
}
main().catch(e=>{console.error(e.stack);process.exitCode=1})
