import assert from 'node:assert/strict';
import {spawn, execFileSync} from 'node:child_process';
import {mkdtemp, readFile, writeFile} from 'node:fs/promises';
import path from 'node:path';
import {chromium} from 'playwright';
import {sdkToolPath, sdkVersion} from './sdk-tool.mjs';

const pkg=path.resolve(process.argv[2]);
const scratch=await mkdtemp(path.resolve('artifacts/visibility-hud-browser-'));
const fixturePath=path.join(scratch,'fixture.json');
execFileSync('dotnet',[sdkToolPath,'fixtures','create',fixturePath]);
const fixture=JSON.parse(await readFile(fixturePath,'utf8')),base=fixture.snapshots[0];
base.managedMatch={id:'visibility-synthetic',name:'Synthetic visibility test',bestOf:1,
    teamA:{id:'A',name:'Alpha',shortName:'A',logo:null,seriesWins:0},teamB:{id:'B',name:'Bravo',shortName:'B',logo:null,seriesWins:0},
    ct:{side:'counterTerrorists',status:'manual',teamId:'A',teamAScore:0,teamBScore:0},t:{side:'terrorists',status:'manual',teamId:'B',teamAScore:0,teamBScore:0}};
base.game.managedMatch=base.managedMatch;base.game.roundPhase='live';base.game.countdown={phase:'live',secondsRemaining:600};base.game.bomb=null;base.game.roundBomb=null;
base.game.observedPlayer=structuredClone(base.game.players[0]);
const ids=base.game.players.map(p=>p.steamId),map=structuredClone(base);map.game.map='de_inferno';
const match=structuredClone(map);match.managedMatch={...match.managedMatch,id:'new-synthetic-match',teamA:{...match.managedMatch.teamA,id:'C'},teamB:{...match.managedMatch.teamB,id:'D'},ct:{...match.managedMatch.ct,teamId:'C'},t:{...match.managedMatch.t,teamId:'D'}};match.game.managedMatch=match.managedMatch;
fixture.intervalMilliseconds=5000;fixture.loop=false;fixture.snapshots=[base,map,match];await writeFile(fixturePath,JSON.stringify(fixture));
const hostAssets=path.resolve('artifacts/visibility-host-assets-2026-11-19');
const clockScript=await readFile(path.join(hostAssets,'lhm-clock.js'),'utf8');
const managerScript=await readFile(path.join(hostAssets,'hud-manager-bridge.js'),'utf8');
const manifest=JSON.parse(await readFile(path.join(pkg,'hud.json'),'utf8'));
assert.equal(manifest.sdkVersion,sdkVersion);
assert.equal((await readFile(path.join(pkg,'wwwroot/sou-hud-sdk.version'),'utf8')).trim(),sdkVersion);
const viewer=n=>'https://getsou.cam/playercams/view#'+n.toString(16).padStart(32,'0')+':'+(n+100).toString(16).padStart(64,'0');
const host=spawn('dotnet',[sdkToolPath,'dev',pkg,'--port','0','--fixture',fixturePath],{stdio:['ignore','pipe','pipe']});
let output='',origin,browser,control,releaseClock,debugPage;
const diagnostic={console:[],responses:[],websockets:[]};
host.stdout.on('data',v=>output+=v);host.stderr.on('data',v=>output+=v);
const until=async(fn,label='condition')=>{const end=Date.now()+30000;while(!await fn()){if(Date.now()>end)throw Error('Timeout '+label);await new Promise(r=>setTimeout(r,25));}};
try {
    await until(()=>/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/.test(output),'host');origin=output.match(/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/)[1];
    browser=await chromium.launch({headless:true,executablePath:process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE});
    const context=await browser.newContext({viewport:{width:1920,height:1080},reducedMotion:'reduce'});
    // Fulfilled HTML has no network address-space metadata; grant loopback access
    // only in this isolated synthetic test profile, not in the HUD or user browser.
    await context.grantPermissions(['local-network-access'],{origin:new URL(origin).origin});
    const receiverNavigations=[],unexpected=[],errors=[],sockets=new Set();
    let websocketStarts=0,documentLoads=0,clockRequests=0,holdClock=false;
    let clockBarrier=Promise.resolve();
    await context.route('**/*',async route=>{
        const u=new URL(route.request().url());
        if(u.origin==='https://getsou.cam'&&u.pathname==='/playercams/view'){
            receiverNavigations.push(u.pathname);
            return route.fulfill({contentType:'text/html',body:'<!doctype html><html style="background:transparent"><body style="margin:0;background:transparent"><video autoplay muted playsinline style="width:100vw;height:100vh;object-fit:cover"></video><script>window.instance=crypto.randomUUID();const c=document.createElement("canvas");c.width=320;c.height=180;let n=0;setInterval(()=>{const x=c.getContext("2d");x.fillStyle=n++%2?"#14354c":"#26513c";x.fillRect(0,0,320,180)},100);document.querySelector("video").srcObject=c.captureStream(10);</script></body></html>'});
        }
        if(u.origin!==new URL(origin).origin){unexpected.push(u.origin+u.pathname);return route.abort();}
        if(u.pathname==='/__visibility/clock.js')return route.fulfill({contentType:'text/javascript',body:clockScript});
        if(u.pathname==='/__visibility/manager.js')return route.fulfill({contentType:'text/javascript',body:managerScript});
        if(u.pathname==='/hud-browser/clock'){
            clockRequests++;
            if(holdClock)await clockBarrier;
            return route.continue();
        }
        if(u.pathname.startsWith('/hud-packages/')&&route.request().isNavigationRequest()){
            const response=await route.fetch();
            if(!(response.headers()['content-type']??'').includes('text/html'))return route.fulfill({response});
            documentLoads++;
            let html=await response.text();
            html=html.replace(/<script\b[^>]*src=['"]\/hud-browser\/sdk-bootstrap\.js['"][^>]*><\/script>/gi,'');
            const h=s=>s.replaceAll('&','&amp;').replaceAll('"','&quot;');
            const bridge=`<script src="/__visibility/manager.js" data-hud-id="${h(manifest.id)}" data-hud-version="${h(manifest.version)}" data-hud-root="/hud-packages/${h(manifest.id)}/${h(manifest.version)}/" data-hud-routes="${h(JSON.stringify(['',...manifest.subviews.map(v=>v.route)]))}"></script>`;
            html=html.replace(/<head\b[^>]*>/i,m=>m+bridge);
            const payload=JSON.stringify(html).replaceAll('<','\\u003c');
            return route.fulfill({response,body:`<!doctype html><html><head><script defer src="/__visibility/clock.js"></script></head><body><script id="sou-hud-document" type="application/json" data-sou-hud-api="3">${payload}</script></body></html>`});
        }
        return route.continue();
    });
    control=await context.newPage();await control.goto(origin);
    const command=async data=>{const r=await control.request.post(new URL('__dev/command',origin).href,{headers:{'X-SOU-DEV':'1'},data});assert(r.ok(),await r.text());};
    await command({kind:'pause'});await control.locator('#hud').evaluate(e=>e.remove());
    const page=await context.newPage();debugPage=page;
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(['error','warning','warn'].includes(m.type()))diagnostic.console.push(m.text().slice(0,1500));});
    page.on('response',r=>{if(r.status()>=400)diagnostic.responses.push({path:new URL(r.url()).pathname,status:r.status()});});
    page.on('websocket',s=>{diagnostic.websockets.push(new URL(s.url()).pathname);websocketStarts++;sockets.add(s);s.on('close',()=>sockets.delete(s));});
    const url=new URL(`hud-packages/${manifest.id}/${manifest.version}/`,origin).href;
    await page.goto(url);await page.locator('.scoreboard .clock strong').waitFor();
    let options={players:Object.fromEntries(ids.map((id,i)=>[id,{name:'Synthetic '+(i+1),camera:viewer(i+1)}])),match:{left:{id:'A',steamIds:ids.slice(0,5)},right:{id:'B',steamIds:ids.slice(5)}}};
    await command({kind:'options',options});
    const pool=page.locator('.playercam-receiver');
    await until(async()=>await pool.count()===10,'ten receivers');
    const capture=async()=>{const result=new Map();for(const e of await pool.elementHandles()){const id=await e.getAttribute('data-playercam-player'),frame=await e.contentFrame();await frame.waitForFunction(()=>!!window.instance);result.set(id,{e,frame,instance:await frame.evaluate(()=>window.instance)});}return result;};
    const kept=async saved=>{for(const {e,frame,instance}of saved.values()){assert(await e.evaluate(n=>n.isConnected));assert(!frame.isDetached());assert.equal(await frame.evaluate(()=>window.instance),instance);}};
    const gone=async saved=>{for(const {frame}of saved.values())await until(()=>frame.isDetached(),'old receiver removed');};
    const hidden=async value=>page.evaluate(v=>{window.__visibilityFixture=v?'hidden':'visible';Object.defineProperty(document,'visibilityState',{configurable:true,get:()=>window.__visibilityFixture});document.dispatchEvent(new Event('visibilitychange'));},value);
    const ready=()=>page.evaluate(()=>souHudClock.isReady());
    const timer=()=>page.locator('.scoreboard .clock strong').textContent();
    const seconds=t=>{const [m,s]=t.split(':').map(Number);return m*60+s;};
    await until(async()=>sockets.size===1,'one SDK session');
    const saved=await capture(),root=await page.locator('.hud').elementHandle();
    const navs=receiverNavigations.length,starts=websocketStarts,loads=documentLoads;
    await hidden(true);await until(async()=>!await ready(),'clock suspended');
    const held=await timer();console.log('CHECK long background started: 100 seconds');
    const began=performance.now();
    for(let quarter=1;quarter<=4;quarter++){
        await new Promise(r=>setTimeout(r,25000));
        await kept(saved);assert(await root.evaluate(e=>e.isConnected));assert.equal(await timer(),held);
        assert.equal(websocketStarts,starts);assert.equal(sockets.size,1);assert.equal(receiverNavigations.length,navs);assert.equal(documentLoads,loads);
        await command({kind:'panel',values:{display:{caption:'Hidden data update '+quarter}}});
        await until(async()=>(await page.locator('.competition-heading-left').textContent())==='Hidden data update '+quarter,'hidden data update');
        assert.equal(await timer(),held,'data updates during suspension retain the last displayed time');
        console.log('CHECK retained background '+quarter*25+' seconds');
    }
    const backgroundMilliseconds=performance.now()-began;assert(backgroundMilliseconds>=100000);
    holdClock=true;clockBarrier=new Promise(r=>releaseClock=r);const samples=clockRequests;
    await hidden(false);await until(()=>clockRequests>samples,'fresh clock request');
    assert.equal(await ready(),false);assert.equal(await timer(),held);await kept(saved);
    holdClock=false;releaseClock();await until(ready,'fresh server sample accepted');
    await until(async()=>seconds(await timer())<seconds(held)-95,'countdown resumes from fresh server time');
    await kept(saved);assert.equal(websocketStarts,starts);assert.equal(receiverNavigations.length,navs);assert.equal(documentLoads,loads);
    // Several more visibility/clock transitions must preserve the same document.
    for(let i=0;i<3;i++){
        await hidden(true);await until(async()=>!await ready());const frozen=await timer();
        await command({kind:'panel',values:{display:{caption:'Short hidden '+i}}});
        await until(async()=>(await page.locator('.competition-heading-left').textContent())==='Short hidden '+i);
        assert.equal(await timer(),frozen);await kept(saved);
        await hidden(false);await until(ready);await kept(saved);
    }
    assert.equal(websocketStarts,starts);assert.equal(receiverNavigations.length,navs);assert.equal(documentLoads,loads);
    // Cached pagehide is suspension, not actual disposal.
    await page.evaluate(()=>window.dispatchEvent(new PageTransitionEvent('pagehide',{persisted:true})));
    await until(async()=>!await ready());await kept(saved);
    await page.evaluate(()=>window.dispatchEvent(new PageTransitionEvent('pageshow',{persisted:true})));
    await until(ready);await kept(saved);assert.equal(websocketStarts,starts);
    // Permission revocation still applies while the clock is suspended.
    await hidden(true);options={...options,players:{...options.players,[ids[0]]:{name:'Revoked synthetic player'}}};
    await command({kind:'options',options});await until(async()=>await pool.count()===9);await gone(new Map([[ids[0],saved.get(ids[0])]]));await kept(new Map([...saved].filter(([id])=>id!==ids[0])));
    await hidden(false);await until(ready);
    const beforeMap=await capture();await command({kind:'step'});await gone(beforeMap);await until(async()=>await pool.count()===9);
    const beforeMatch=await capture();await command({kind:'step'});await gone(beforeMatch);await until(async()=>await pool.count()===0);
    options={...options,match:{left:{id:'C',steamIds:ids.slice(0,5)},right:{id:'D',steamIds:ids.slice(5)}}};await command({kind:'options',options});await until(async()=>await pool.count()===9);
    console.log('CHECK resynchronization, repeated visibility, revocation and context changes passed');
    const closing=await capture();await page.close();assert(page.isClosed());
    // Playwright does not consistently mark cached Frame handles detached after
    // page.close; the destroyed execution context is the reliable close boundary.
    for(const {frame} of closing.values())await assert.rejects(()=>frame.evaluate(()=>window.instance));
    assert.deepEqual(errors,[]);assert.deepEqual(unexpected,[]);
    const result={passed:true,sdkVersion,package:pkg,hostVersion:'0.3.47-hud-visibility-local',hostClockScriptFromPublishedLocalBinary:true,visibility:'synthetic visibility events in isolated Edge profile',backgroundMilliseconds,retainedReceivers:10,extraSdkConnectionsDuringVisibility:0,extraReceiverNavigationsDuringVisibility:0,extraDocumentLoadsDuringVisibility:0,hiddenDataUpdatesHoldTime:true,freshServerResynchronization:true,repeatedCycles:4,persistedPagehide:true,permissionRevocation:true,mapChange:true,matchChange:true,actualClose:true,nativeDesktopStarted:false,realObs:false,realCameras:false,errors,unexpected};
    await writeFile(path.join(scratch,'result.json'),JSON.stringify(result,null,2));
    console.log('PASS visibility retention, 100-second background, held countdown, resynchronization, revocation, context changes and close; evidence: '+scratch);
} catch(error) {
    if(debugPage&&!debugPage.isClosed()) {
        const state=await debugPage.evaluate(()=>({text:document.body.innerText.slice(0,1200),receivers:document.querySelectorAll('.playercam-receiver').length,players:document.querySelectorAll('.live-player').length,clockReady:window.souHudClock?.isReady(),clockBridge:!!window.souHudClock,managerBridge:!!window.souHudManager,documentState:document.readyState}));
        await writeFile(path.join(scratch,'failure.json'),JSON.stringify({message:error.message,state,diagnostic},null,2));
        console.log('Failure evidence: '+scratch);console.log(JSON.stringify(state));
    }
    throw error;
} finally {
    releaseClock?.();
    if(origin&&control)try{await control.request.post(new URL('__dev/command',origin).href,{headers:{'X-SOU-DEV':'1'},data:{kind:'stop'},timeout:2000});}catch{}
    await browser?.close();if(host.exitCode===null)host.kill();await writeFile(path.join(scratch,'host.log'),output);
}
