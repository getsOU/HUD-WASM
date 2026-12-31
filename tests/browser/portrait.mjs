import assert from 'node:assert/strict';
import {spawn, execFileSync} from 'node:child_process';
import {mkdtemp, mkdir, readFile, writeFile} from 'node:fs/promises';
import path from 'node:path';
import {chromium, firefox} from 'playwright';
import {sdkToolPath} from './sdk-tool.mjs';

const pkg=path.resolve(process.argv[2]),out=path.resolve(process.argv[3]??'artifacts/live-portrait');
await mkdir(out,{recursive:true});
const run=await mkdtemp(path.join(out,'run-')),file=path.join(run,'fixture.json');
execFileSync('dotnet',[sdkToolPath,'fixtures','create',file]);
const fixture=JSON.parse(await readFile(file,'utf8')),base=structuredClone(fixture.snapshots[0]);
base.managedMatch=JSON.parse(await readFile('tests/fixtures/recording-showcase.json','utf8')).snapshots[0].managedMatch;
const names=['ASTER','VALE','ORION','MIRA','NOVA','FLINT','CINDER','ASH','SABLE','ROOK'];
base.game.players.forEach((p,i)=>{
    p.name=names[i];p.side=i<5?'counterTerrorists':'terrorists';p.health=[100,5,87,0,45,100,0,87,5,26][i];p.money=3300+i*100;p.roundKills=i===0?5:i===7?1:i===3?2:0;
    p.stats={...p.stats,kills:17-i,deaths:8+i,mvps:0};
    p.defuseKit=i<5&&i!==2;p.armor=[100,100,0,100,0,100,100,100,0,50][i];p.helmet=![1,2,4,7].includes(i);
    const awp=i===1||i===9;
    p.weapons=[{slot:'primary',name:awp?'weapon_awp':i<5?'weapon_m4a1':'weapon_ak47',type:awp?'sniperRifle':'rifle',state:'active',paintKit:null,ammoClip:awp?7:23,ammoClipMax:awp?10:30,ammoReserve:60},
        ...['flashbang','smokegrenade',i<5?'incgrenade':'molotov'].map((name,n)=>({slot:'utility_'+n,name:'weapon_'+name,type:'grenade',state:'holstered',paintKit:null,ammoClip:null,ammoClipMax:null,ammoReserve:1}))];
    if(i===5||i===6)p.weapons.push({slot:'c4',name:'weapon_c4',type:'bomb',state:'holstered',paintKit:null,ammoClip:null,ammoClipMax:null,ammoReserve:null});
});
const match=base.managedMatch;
match.name='Championship final';match.bestOf=3;match.teamA.name='NORTHSTAR';match.teamB.name='EMBER';match.teamA.shortName='NTH';match.teamB.shortName='EMB';
match.teamA.logo='/cast-media/portrait-n.svg';match.teamB.logo='/cast-media/portrait-e.svg';match.teamA.seriesWins=1;match.teamB.seriesWins=0;
match.ct.teamId=match.teamA.id;match.t.teamId=match.teamB.id;
match.ct.teamAScore=match.t.teamAScore=11;match.ct.teamBScore=match.t.teamBScore=7;
match.maps=[{id:'nuke',name:'Nuke',gameName:'de_nuke',number:1,kind:'defuse',status:'completed',scoreA:13,scoreB:8,winnerTeamId:match.teamA.id},
    {...match.maps[0],id:'mirage',name:'Mirage',gameName:'de_mirage',number:2,scoreA:11,scoreB:7},
    {id:'dust2',name:'Dust II',gameName:'de_dust2',number:3,kind:'defuse',status:'pending',scoreA:null,scoreB:null,winnerTeamId:null}];
match.vetos=match.maps.map((m,i)=>({mapId:m.id,name:m.name,gameName:m.gameName,type:i===2?'decider':'pick',teamId:i===2?null:i===0?match.teamA.id:match.teamB.id,number:i+1,playNumber:i+1}));
match.competition={id:'league',name:'CHAMPIONSHIP',seasonId:null,seasonName:'2026',sections:[],round:'GRAND FINAL',logo:'/cast-media/portrait-league.svg',sponsors:[{id:'partner',name:'Partner',image:'/cast-media/portrait-partner.svg'}]};
base.game.managedMatch=match;base.game.roundNumber=19;base.game.roundPhase='live';base.game.phase='live';base.game.countdown={phase:'live',secondsRemaining:83};base.game.bomb=null;base.game.roundBomb=null;
base.game.ct.score=11;base.game.t.score=7;base.game.observedPlayer=structuredClone(base.game.players[0]);
const who=i=>({entityIndex:i+1,steamId:base.game.players[i].steamId,name:names[i],side:i<5?'counterTerrorists':'terrorists'});
base.game.killFeed=Array.from({length:6},(_,n)=>({id:n+1,connectionId:'11111111-1111-1111-1111-111111111111',epoch:1,gameTimeSeconds:100+n,killer:who(n%3===1?6:n%5),victim:who(n%3===1?4:5+n%5),assister:null,weapon:n%3===1?'weapon_awp':'weapon_ak47',weaponKind:n%3===1?'awp':'ak47',flashAssist:false,headshot:n%3===0,wallbang:n%3===2,attackerBlind:false,throughSmoke:n%3===2,noScope:n%3===1}));
const award=structuredClone(base);award.game.roundNumber=20;award.game.roundPhase='over';award.game.roundWinner='counterTerrorists';award.game.countdown={phase:'over',secondsRemaining:12};award.game.players[0].stats.mvps=1;award.game.players[0].roundDamage=200;award.game.observedPlayer=structuredClone(award.game.players[0]);
const refreshed=structuredClone(base);refreshed.game.players[0].roundKills=4;refreshed.game.observedPlayer=structuredClone(refreshed.game.players[0]);
const freeze=structuredClone(award);freeze.game.roundPhase='freezeTime';freeze.game.countdown={phase:'freezeTime',secondsRemaining:15};
const missing=structuredClone(base);missing.managedMatch.teamA.logo=null;missing.managedMatch.teamB.logo=null;missing.managedMatch.teamA.name='NORTHSTAR WITH AN EXTREMELY LONG TEAM NAME';missing.game.managedMatch=missing.managedMatch;
missing.game.players[0].name='ASTER_LONG_NAME_12345';missing.game.players[0].money=16000;missing.game.players[0].stats={...missing.game.players[0].stats,kills:28,deaths:12};missing.game.players[0].weapons[0].ammoClip=100;missing.game.players[0].weapons[0].ammoReserve=200;missing.game.observedPlayer=structuredClone(missing.game.players[0]);
const waiting=structuredClone(base);waiting.game=null;waiting.freshness='waiting';waiting.receivedAt=null;
const final=structuredClone(base);final.game.killFeed=final.game.killFeed.map(k=>({...k,id:k.id+100}));
const terrainMaps=['de_ancient','de_anubis','de_cache','de_dust2','de_inferno','de_mirage','de_nuke','de_overpass','de_train','de_vertigo','cs_office','cs_italy','de_cbble'];
const radarCatalog=JSON.parse(await readFile(path.join(pkg,'wwwroot/assets/radar/catalog.json'),'utf8'));
const compositeSamples={de_nuke:{x:550,y:505},de_vertigo:{x:523,y:512}};
const terrainLevels=[...terrainMaps.map(map=>({map,z:map==='de_vertigo'?11700:map==='de_train'?-51:0,suffix:''})),
    {map:'de_nuke',z:-496,suffix:'_lower'},{map:'de_vertigo',z:11699,suffix:'_lower'}];
const terrains=terrainLevels.map(({map,z,suffix})=>{const state=structuredClone(final);state.game.map=map;state.game.radar=null;
    state.game.players.forEach(p=>{if(p.position)p.position.z=z;});
    if(compositeSamples[map]){
        const source=radarCatalog.maps.find(m=>m.map===map).layers[0],point=compositeSamples[map],split=source.minZ;
        state.game.players.forEach((p,i)=>{p.position={x:source.posX+point.x*source.scale,y:source.posY-point.y*source.scale,z:split+(i<5?16:-16)};});
    }
    state.game.observedPlayer=structuredClone(state.game.players[suffix?5:0]);return state;});
const seriesCounts=[0,1,5,9];
const seriesStates=seriesCounts.map(count=>{
    const state=structuredClone(final),m=state.managedMatch;
    const additions=terrainMaps.filter(name=>!m.maps.some(map=>map.gameName===name)).map((name,i)=>({id:name,name:name.slice(3).toUpperCase(),gameName:name,number:i+4,kind:'defuse',status:'pending',scoreA:null,scoreB:null,winnerTeamId:null}));
    m.maps=[...m.maps,...additions].slice(0,count);m.bestOf=count;
    m.vetos=m.maps.map((map,i)=>({mapId:map.id,name:map.name,gameName:map.gameName,type:i===count-1?'decider':'pick',teamId:i===count-1?null:i%2?m.teamB.id:m.teamA.id,number:i+1,playNumber:i+1}));
    if(count)state.game.map=m.maps[Math.min(1,count-1)].gameName;state.game.managedMatch=m;
    state.game.roundPhase='freezeTime';state.game.countdown={phase:'freezeTime',secondsRemaining:15};return state;
});
const motionFreeze=structuredClone(final);motionFreeze.game.roundPhase='freezeTime';motionFreeze.game.countdown={phase:'freezeTime',secondsRemaining:15};
const motionLive=structuredClone(final);
const motionPause=structuredClone(final);motionPause.game.countdown={phase:'paused',secondsRemaining:83};
const noBranding=structuredClone(final);noBranding.managedMatch.competition=null;noBranding.game.managedMatch=noBranding.managedMatch;
const competitionOnly=structuredClone(final);competitionOnly.managedMatch.competition.sponsors=[];competitionOnly.game.managedMatch=competitionOnly.managedMatch;
const sponsorsOnly=structuredClone(final);sponsorsOnly.managedMatch.competition.logo=null;sponsorsOnly.game.managedMatch=sponsorsOnly.managedMatch;
const brandingRestored=structuredClone(final);
const brandingStates=[noBranding,competitionOnly,sponsorsOnly,brandingRestored];
brandingStates.forEach((state,i)=>state.game.killFeed=state.game.killFeed.map(k=>({...k,id:k.id+300+i*100})));
fixture.snapshots=[base,refreshed,award,freeze,missing,waiting,final,...terrains,...seriesStates,motionFreeze,motionLive,motionFreeze,motionLive,motionPause,...brandingStates];fixture.intervalMilliseconds=5000;fixture.loop=false;
await writeFile(file,JSON.stringify(fixture));
const manifest=JSON.parse(await readFile(path.join(pkg,'hud.json'),'utf8'));
assert(manifest.subviews.some(v=>v.name==='Live Hochkant'&&v.route==='views/live-portrait'));
const host=spawn('dotnet',[sdkToolPath,'dev',pkg,'--port','0','--fixture',file],{stdio:['ignore','pipe','pipe']});
let log='',origin,browser,control;
host.stdout.on('data',v=>log+=v);host.stderr.on('data',v=>log+=v);
const until=async(fn,label)=>{const end=Date.now()+30000;while(!await fn()){if(host.exitCode!==null||Date.now()>end)throw Error('Timeout '+label+'\n'+log);await new Promise(r=>setTimeout(r,25));}};
const report=[];
// Minimum rendered text sizes relative to the actual video width, also checked at 390 px.
const readableText={'.roster .player-name':.041,'.roster .card-health':.052,'.observed .player-name':.048,'.observed .ammo':.04,'.observed-health':.06,'.scoreboard .score':.085,'.scoreboard .clock strong':.056,'.scoreboard .caption':.036,'.scoreboard .clock-label':.036,'.kill-event':.03};
try{
    await until(()=>/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/.test(log),'SDK host');origin=log.match(/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/)[1];
    const type=process.env.HUD_TEST_BROWSER==='firefox'?firefox:chromium;
    browser=await type.launch({headless:true,...(type===chromium?{executablePath:process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE}:{})});
    const context=await browser.newContext({viewport:{width:1080,height:1920},reducedMotion:'reduce'});
    await context.route('**/cast-media/portrait-*.svg',route=>{
        const key=route.request().url().match(/portrait-(\w+)\.svg/)[1],team=key==='n'||key==='e',label=team?key.toUpperCase():key.toUpperCase();
        return route.fulfill({contentType:'image/svg+xml',body:`<svg xmlns="http://www.w3.org/2000/svg" width="${team?100:230}" height="100"><path d="${team?'M50 4 94 28 84 78 50 96 16 78 6 28Z':'M0 0h230v100H0Z'}" fill="${team?(key==='n'?'#b6def5':'#eee1a0'):'#071c50'}"/><text x="50%" y="60%" text-anchor="middle" font-family="sans-serif" font-size="${team?52:30}" font-weight="bold" fill="${team?'#102137':'#fff'}">${label}</text></svg>`});
    });
    let backdrop;try{backdrop=await readFile('artifacts/cs2-mirage-background.jpg');}catch(e){if(e.code!=='ENOENT')throw e;}
    await context.route('**/__portrait-background.jpg',route=>route.fulfill(backdrop?{contentType:'image/jpeg',body:backdrop}:{contentType:'image/svg+xml',body:'<svg xmlns="http://www.w3.org/2000/svg" width="1080" height="1920"><path fill="#243040" d="M0 0h1080v1920H0z"/></svg>'}));
    const css=await readFile('src/BasicHud/wwwroot/hud.css','utf8');await context.route('**/hud.css',route=>route.fulfill({contentType:'text/css',body:css}));
    const camera='https://getsou.cam/playercams/view#'+'1'.repeat(32)+':'+'2'.repeat(64);
    await context.route('https://getsou.cam/playercams/view*',route=>route.fulfill({contentType:'text/html',body:'<!doctype html><html style="background:transparent"><body style="background:transparent"></body></html>'}));
    control=await context.newPage();await control.goto(origin);
    const command=async data=>{const r=await control.request.post(new URL('__dev/command',origin).href,{headers:{'X-SOU-DEV':'1'},data});assert(r.ok(),await r.text());};
    await command({kind:'pause'});await control.locator('#hud').evaluate(e=>e.remove());
    const page=await context.newPage(),errors=[];page.on('pageerror',e=>errors.push(e.message));const root=new URL(`hud-packages/${manifest.id}/${manifest.version}/`,origin).href;
    await page.goto(root+'views/live-portrait');await page.locator('.scene-live-portrait .live-player').nth(9).waitFor();await page.evaluate(()=>document.fonts.ready);
    await page.locator('.kill-event').last().waitFor();
    assert.deepEqual(await page.locator('.kill-event:visible').evaluateAll(rows=>rows.map(r=>Number(r.dataset.eventId))),[5,6],'only the two newest killfeed entries occupy portrait space');
    assert.equal(await page.locator('.roster .card-stats:visible,.roster .card-equipment:visible,.roster .card-portrait:visible,.roster .card-money:visible').count(),0,'narrow portrait cards omit K/D, equipment, portraits and money');
    assert.equal(await page.locator('.roster .card-armament .weapon-cell:visible').count(),8,'living players retain carried weapons');
    assert.equal(await page.locator('.observed-stats:visible').count(),0,'portrait observer prioritizes the single-row player, weapon, ammunition and HP display');
    await page.locator('.live-map-series article').nth(2).waitFor({state:'attached'});
    assert(await page.locator('.live-map-series').evaluate(e=>e.getAttribute('aria-hidden')==='true'&&getComputedStyle(e).opacity==='0'&&getComputedStyle(e).visibility==='hidden'),'live map series remains mounted but is hidden without motion under reduced-motion preference');
    assert(await page.locator('.radar-widget').evaluate(e=>Math.abs(e.getBoundingClientRect().width-e.closest('.hud').getBoundingClientRect().width*.64)<1),'Mirage retains its established radar size for the three-map layout');
    const equipment=[['kit','helmet'],['kit','armor'],[],[],['kit'],['bomb','helmet'],[],['armor'],[],['helmet']];
    for(let i=0;i<equipment.length;i++)assert.deepEqual(await page.locator('.roster .live-player').nth(i).locator('.card-slot-equipment .hud-ui-icon:visible').evaluateAll(icons=>icons.map(e=>e.dataset.uiIcon)),equipment[i],'slot equipment follows kit/bomb, armor/helmet, absent and dead states: '+i);
    // Preview only: production keeps this window transparent for the OBS game capture below it.
    await page.evaluate(()=>{const game=document.createElement('div');game.className='portrait-preview-game';game.style.cssText='position:absolute;left:0;top:var(--portrait-game-top);width:100%;height:var(--portrait-game-height);background:#243040 url(/__portrait-background.jpg) center/cover no-repeat;z-index:-1;pointer-events:none';document.querySelector('.hud').prepend(game);});
    const check=async label=>{const g=await page.evaluate(selectors=>{
        const rect=e=>{const r=e.getBoundingClientRect();return {left:r.left,top:r.top,right:r.right,bottom:r.bottom,width:r.width,height:r.height};};
        const hud=document.querySelector('.hud');return {canvas:rect(hud),game:rect(hud.querySelector('.portrait-preview-game')),terrainBottomFraction:Number(getComputedStyle(hud).getPropertyValue('--portrait-radar-art-bottom')),overflow:[hud.scrollWidth-hud.clientWidth,hud.scrollHeight-hud.clientHeight],matchbarContent:[...hud.querySelectorAll('.scoreboard .caption,.scoreboard .score-strip,.scoreboard .caption-brand,.scoreboard .team-logo,.scoreboard .score,.scoreboard .clock')].map(e=>({class:e.className,...rect(e)})),observerContent:[...hud.querySelectorAll('.observed-hero,.observed-summary')].map(e=>({class:e.className,...rect(e)})),typeSizes:Object.fromEntries(selectors.filter(selector=>hud.querySelector(selector)).map(selector=>[selector,parseFloat(getComputedStyle(hud.querySelector(selector)).fontSize)])),elements:[...hud.querySelectorAll('.scoreboard,.radar-widget,.roster,.roster-heading,.observed,.killfeed,.live-map-series,.live-branding,.round-mvp,.round-history')].map(e=>({class:e.className,...rect(e)})).filter(e=>e.width>0&&e.height>0)};
    },Object.keys(readableText));
        const upper=g.elements.filter(e=>/scoreboard|radar-widget|killfeed|live-branding|round-mvp|round-history/.test(e.class));
        const lower=g.elements.filter(e=>/(^|\s)(roster|roster-heading|observed)(\s|$)/.test(e.class));
        const matchbar=g.elements.find(e=>e.class==='scoreboard');
        assert(Math.abs(matchbar.left-g.canvas.left)<1&&Math.abs(matchbar.right-g.canvas.right)<1&&Math.abs(matchbar.top-g.canvas.top)<1,`${label}: matchbar background reaches the top and both canvas sides`);
        for(const e of g.matchbarContent)assert(e.left>=g.canvas.left+g.canvas.width*.03-1&&e.right<=g.canvas.right-g.canvas.width*.03+1&&e.top>=g.canvas.top+g.canvas.width*.02-1,`${label}: ${e.class} stays inside the content safe area`);
        const mvp=g.elements.find(e=>/(^|\s)round-mvp(\s|$)/.test(e.class));
        if(mvp)assert(mvp.top>=g.game.top-1&&mvp.bottom<=g.game.bottom+1&&Math.abs((mvp.top+mvp.bottom)-(g.game.top+g.game.bottom))<2&&Math.abs((mvp.left+mvp.right)-(g.game.left+g.game.right))<2&&Math.abs(mvp.width-g.canvas.width*.94)<1,`${label}: large MVP is centered inside the game with equal side insets`);
        const observer=g.elements.find(e=>/(^|\s)observed(\s|$)/.test(e.class));
        const radar=g.elements.find(e=>e.class.includes('radar-widget')),ct=g.elements.find(e=>e.class==='roster ct'),t=g.elements.find(e=>e.class==='roster t');
        assert(radar&&radar.width<=g.canvas.width*.64+1&&radar.width>=g.canvas.width*.4,`${label}: radar fits the footer without exceeding its established width`);
        const series=g.elements.find(e=>e.class==='live-map-series'),branding=g.elements.find(e=>e.class==='live-branding');
        if(series){assert(series.top>=g.game.bottom&&radar.top>=series.bottom+g.canvas.width*.01-1,`${label}: reserved map-series strip sits above the radar`);assert(series.left>=g.canvas.left+g.canvas.width*.24&&series.right<=g.canvas.right-g.canvas.width*.24,`${label}: map cells stay between the player cards`);}
        if(branding)assert(Math.abs(branding.top-(g.game.top+g.canvas.width*.01))<1&&Math.abs(branding.right-(g.game.right-g.canvas.width*.03))<1,`${label}: competition and rotating sponsors overlay the upper-right game corner`);
        if(ct&&t)assert(Math.abs(ct.left-g.canvas.left)<1&&Math.abs(t.right-g.canvas.right)<1&&Math.abs(ct.top-t.top)<1&&Math.abs(ct.width-g.canvas.width*.24)<1&&Math.abs(t.width-g.canvas.width*.24)<1,`${label}: edge-aligned team columns preserve their horizontal positions and widths`);
        for(const roster of [ct,t].filter(Boolean)){
            const heading=g.elements.find(e=>e.class==='roster-heading'&&e.left>=roster.left-1&&e.right<=roster.right+1);
            assert(Math.abs((Math.min(heading?.top??roster.top,roster.top)+roster.bottom)/2-(g.game.bottom+g.canvas.bottom)/2)<1,`${label}: each complete player-card block including its heading is vertically centered below the game`);
            if(heading)assert(Math.abs(roster.top-heading.bottom-g.canvas.width*.012)<1,`${label}: team heading has a clear gap before the first card`);
        }
        assert(await page.locator('.roster').evaluateAll(rows=>rows.every(row=>{
            const r=row.getBoundingClientRect(),width=row.closest('.hud').getBoundingClientRect().width,heading=row.querySelector('.roster-team-name').getBoundingClientRect(),cards=[...row.querySelectorAll('.live-player')].map(e=>e.getBoundingClientRect());
            const labelInward=row.classList.contains('ct')?Math.abs(heading.right-r.right)<1:Math.abs(heading.left-r.left)<1;
            return labelInward&&cards.every((card,i)=>!i||Math.abs(card.top-cards[i-1].bottom-width*.018)<1);
        })),`${label}: team names face the center and cards have consistent breathing room`);
        if(observer){
            assert(Math.abs((observer.left+observer.right)-(g.game.left+g.game.right))<2&&Math.abs(observer.width-g.canvas.width*.64)<1&&Math.abs(observer.bottom-(g.game.bottom-g.canvas.width*.03))<1,`${label}: narrow observer is centered over the lower game with a safe bottom gap`);
            for(const e of g.observerContent)assert(e.left>=observer.left-1&&e.right<=observer.right+1&&e.top>=observer.top-1&&e.bottom<=observer.bottom+1,`${label}: ${e.class} stays inside the floating observer`);
            for(const e of g.elements.filter(e=>/(^|\s)(roster|roster-heading|radar-widget)(\s|$)/.test(e.class)))assert(e.top>=g.game.bottom-1,`${label}: ${e.class} starts below the game without reserving the former observer strip`);
        }
        assert(g.game.height>g.canvas.width*.75&&Math.abs(g.game.height/g.game.width-930/1080)<.001&&Math.abs(g.game.width-g.canvas.width)<1,`${label}: expanded full-width 1080x930 game area`);
        for(const e of g.elements){
            if(/(^|\s)(killfeed|round-history|round-mvp|observed|live-branding)(\s|$)/.test(e.class))assert(e.left>=g.game.left-1&&e.right<=g.game.right+1&&e.top>=g.game.top-1&&e.bottom<=g.game.bottom+1,`${label}: ${e.class} overlays only the game`);
            else assert(e.bottom<=g.game.top+1||e.top>=g.game.bottom-1,`${label}: ${e.class} stays outside the game`);
        }
        const feed=g.elements.find(e=>e.class==='killfeed'),history=g.elements.find(e=>e.class==='round-history');
        for(const e of [feed,history].filter(Boolean))assert(Math.abs(e.top-((branding?.bottom??g.game.top)+g.canvas.width*.01))<1,`${label}: ${e.class} sits directly below branding, or at the game top when logos are absent`);
        if(feed)assert(Math.abs(feed.right-(g.game.right-g.canvas.width*.03))<1,`${label}: killfeed shares the branding's right safety inset`);
        for(const [selector,minimum] of Object.entries(readableText))if(selector in g.typeSizes)assert(g.typeSizes[selector]>=g.canvas.width*minimum-.1,`${label}: readable ${selector}`);
        const cardFailures=await page.locator('.roster .live-player').evaluateAll(cards=>cards.flatMap((card,index)=>{
            const r=card.getBoundingClientRect(),hud=card.closest('.hud').getBoundingClientRect(),width=hud.width;
            const failures=[];
            if(Math.abs(r.width-width*(card.classList.contains('is-dead')?.23:.24))>1||r.height>width*.106+1)failures.push({reason:'card size',width:r.width,height:r.height});
            if(card.classList.contains('ct')?Math.abs(r.left-hud.left)>1:Math.abs(r.right-hud.right)>1)failures.push({reason:'card does not reach outer edge'});
            const parts=['.player-name','.card-health','.card-death','.weapon-cell'].map(s=>card.querySelector(s)).filter(Boolean);
            for(const e of parts){const b=e.getBoundingClientRect();if(!(b.left>=r.left-1&&b.right<=r.right+1&&b.top>=r.top-1&&b.bottom<=r.bottom+1))failures.push({reason:'outside card',part:e.className,bounds:b.toJSON(),card:r.toJSON()});}
            for(const e of parts){const b=e.getBoundingClientRect();if(b.left<hud.left+width*.03-1||b.right>hud.right-width*.03+1)failures.push({reason:'content leaves safe inset',part:e.className});}
            if(!card.classList.contains('is-dead')){const range=document.createRange();range.selectNodeContents(card.querySelector('.card-slot-number'));const digit=range.getBoundingClientRect();if(digit.left<hud.left+width*.03-1||digit.right>hud.right-width*.03+1)failures.push({reason:'slot digit leaves safe inset'});}
            const indicator=card.querySelector('.round-kill-indicator')?.getBoundingClientRect();
            const health=card.querySelector('.card-health');
            if(health&&health.scrollWidth>health.clientWidth+1)failures.push({reason:'HP clipped',scroll:health.scrollWidth,client:health.clientWidth});
            const money=card.querySelector('.card-money');
            if(money.scrollWidth>money.clientWidth+1)failures.push({reason:'money clipped'});
            if(health){const fill=getComputedStyle(card,'::before'),slot=card.querySelector('.card-slot').getBoundingClientRect(),value=parseFloat(card.style.getPropertyValue('--player-health'));if(Math.abs(parseFloat(fill.height)-r.height)>1||Math.abs(parseFloat(fill.width)-(r.width-slot.width)*value/100)>1)failures.push({reason:'health fill',height:fill.height,width:fill.width,expected:(r.width-slot.width)*value/100});}
            if(indicator&&indicator.height>r.height+1)failures.push({reason:'kill stack clipped',height:indicator.height,cardHeight:r.height});
            return failures.map(f=>({index,...f}));
        }));
        assert.deepEqual(cardFailures,[],`${label}: compact cards keep names, HP, weapons, death state and a five-kill stack within their allotted dimensions`);
        assert(await page.locator('.roster .live-player:not(.is-dead)').evaluateAll(cards=>cards.every(card=>{
            const [name,weapon,hp]=['.player-name','.weapon-cell','.card-health'].map(s=>card.querySelector(s).getBoundingClientRect());
            const slot=card.querySelector('.card-slot').getBoundingClientRect(),r=card.getBoundingClientRect();
            return name.bottom<=Math.min(weapon.top,hp.top)+1&&Math.abs((weapon.top+weapon.bottom)-(hp.top+hp.bottom))<2&&Math.abs(slot.height-r.height)<1;
        })),`${label}: original name header, shared weapon/HP row and full-height slot strip are restored`);
        assert(await page.locator('.roster .live-player:not(.is-dead)').evaluateAll(cards=>cards.every(card=>{
            const digit=card.querySelector('.card-slot-number'),number=digit.getBoundingClientRect(),slot=card.querySelector('.card-slot').getBoundingClientRect();
            const icons=[...card.querySelectorAll('.card-slot-equipment .hud-ui-icon')],color=getComputedStyle(digit).color;
            return icons.every((e,i)=>{const r=e.getBoundingClientRect(),previous=i?icons[i-1].getBoundingClientRect():number;return r.top>=previous.bottom-1&&r.bottom<=slot.bottom+1&&r.left>=slot.left-1&&r.right<=slot.right+1&&Math.abs((r.left+r.right)-(number.left+number.right))<2&&getComputedStyle(e).color===color;});
        })),`${label}: slot equipment stacks below the digit and inherits its color on both sides`);
        assert(await page.locator('.roster .card-health').evaluateAll(fields=>fields.every(field=>{
            const s=getComputedStyle(field),card=field.closest('.live-player'),canvas=document.createElement('canvas');canvas.width=canvas.height=1;
            const ctx=canvas.getContext('2d');ctx.fillStyle=s.backgroundColor;ctx.fillRect(0,0,1,1);
            const transparentLayers=[getComputedStyle(card).backgroundColor,getComputedStyle(card,'::before').backgroundColor].every(color=>{ctx.clearRect(0,0,1,1);ctx.fillStyle=color;ctx.fillRect(0,0,1,1);return ctx.getImageData(0,0,1,1).data[3]<128;});
            return Number(s.opacity)===1&&Number(getComputedStyle(card).opacity)===1&&transparentLayers&&s.color==='rgb(255, 255, 255)';
        })),`${label}: card background and health-fill layers reveal the radar while text stays opaque white`);
        report.push({label,...g});assert(Math.abs(g.canvas.width/g.canvas.height-9/16)<.001,'actual portrait canvas is 9:16');assert(g.overflow.every(v=>v<=1),'no scroll overflow');for(const e of g.elements)assert(e.left>=g.canvas.left-1&&e.right<=g.canvas.right+1&&e.top>=g.canvas.top-1&&e.bottom<=g.canvas.bottom+1,`${label}: ${e.class} stays inside the canvas`);};
    for(const[w,h]of [[1080,1920],[720,1280],[540,960],[390,694],[320,568],[1920,1080]]){
        await page.setViewportSize({width:w,height:h});await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));await check(`${w}x${h}`);
        if(w===1080||w===540||w===390||w===320)await page.screenshot({path:path.join(out,`live-portrait-${w}x${h}.png`)});
        if(w===390){await page.locator('.scoreboard').screenshot({path:path.join(out,'matchbar-phone-390.png')});await page.locator('.observed').screenshot({path:path.join(out,'observer-phone-390.png')});}
    }
    await page.setViewportSize({width:1080,height:1920});
    const wide=await context.newPage();await wide.setViewportSize({width:1920,height:1080});await wide.goto(root);await wide.locator('.scene-live .scoreboard').waitFor();
    assert(await wide.locator('.hud').evaluate(e=>Math.abs(e.getBoundingClientRect().width/e.getBoundingClientRect().height-16/9)<.001),'landscape stays 16:9');
    await wide.locator('.roster .card-portrait:visible').nth(9).waitFor();
    assert.equal(await wide.locator('.roster .card-portrait:visible').count(),10,'landscape keeps all ten player portraits');
    assert.equal(await wide.locator('.roster .card-stats:visible,.roster .card-money:visible').count(),20,'landscape keeps full K/D and money');
    assert.equal(await wide.locator('.card-slot-equipment:visible').count(),0,'landscape retains its existing equipment layout');
    assert(await wide.locator('.live-map-series').evaluate(e=>getComputedStyle(e).opacity==='1'&&getComputedStyle(e).visibility==='visible'&&!e.hasAttribute('aria-hidden')),'landscape map series stays visible during live play');
    const cardTreatment=async output=>output.locator('.hud').evaluate(hud=>Object.fromEntries(['ct','t'].map(side=>{
        const live=hud.querySelector(`.roster.${side} .live-player:not(.is-dead):not(.is-observed)`),dead=hud.querySelector(`.roster.${side} .live-player.is-dead`);
        const surface=e=>{const s=getComputedStyle(e);return {background:s.backgroundColor,color:s.color,filter:s.filter,opacity:s.opacity,border:s.borderStyle};};
        const style=getComputedStyle(live),deadSurface=surface(dead);delete deadSurface.background;return [side,{dead:deadSurface,sideColor:surface(live.querySelector('.card-slot')).background,fill:style.getPropertyValue('--card-fill'),empty:style.getPropertyValue('--card-empty'),text:style.color}];
    })));
    assert.deepEqual(await cardTreatment(page),await cardTreatment(wide),'portrait reuses the landscape card palette, side colors and dead-player colors');
    await command({kind:'panel',values:{display:{horizontalPlayercards:true,scene:'prematch'}}});await wide.locator('.prematch-scene').waitFor();
    assert.equal(await page.locator('.scene-live-portrait').count(),1,'fixed portrait URL overrides the shared main scene');assert.equal(await page.locator('.rosters-horizontal').count(),0,'portrait card layout is independent of the landscape option');
    await command({kind:'panel',values:{display:{horizontalPlayercards:false,scene:'live'}}});await wide.close();
    const rosterPositions=await page.locator('.roster').evaluateAll(rows=>rows.map(e=>{const r=e.getBoundingClientRect();return [r.left,r.top,r.width,r.height];}));
    await command({kind:'panel',values:{display:{hideObservedPlayer:true,scene:'live'}}});await page.locator('.observed').waitFor({state:'detached'});await check('observer hidden');
    assert.deepEqual(await page.locator('.roster').evaluateAll(rows=>rows.map(e=>{const r=e.getBoundingClientRect();return [r.left,r.top,r.width,r.height];})),rosterPositions,'hiding the observer preserves the fixed game, radar and team composition');
    await command({kind:'panel',values:{display:{hideObservedPlayer:false,scene:'live'}}});await page.locator('.observed').waitFor();await check('observer restored');
    await command({kind:'options',options:{players:{[base.game.players[0].steamId]:{camera}},match:{left:{id:match.teamA.id,steamIds:base.game.players.slice(0,5).map(p=>p.steamId)},right:{id:match.teamB.id,steamIds:base.game.players.slice(5).map(p=>p.steamId)}}}});
    await page.locator('.playercam-receiver.is-active[data-positioned="true"]').waitFor();
    assert(await page.locator('.playercam-receiver.is-active').evaluate(e=>{const a=e.getBoundingClientRect(),b=document.querySelector('.observed-hero').getBoundingClientRect();return Math.abs(a.left-b.left)<1&&Math.abs(a.top-b.top)<1&&Math.abs(a.width-b.width)<1&&Math.abs(a.height-b.height)<1;}),'authorized camera follows the portrait observer');
    await command({kind:'options',options:{}});
    // Viewport/camera checks can outlast the simulator's freshness window. Restore a
    // confirmed live baseline before delivering the MVP-counter increment.
    await command({kind:'step'});await until(async()=>await page.locator('.roster.ct .live-player').first().locator('.round-kill-item').count()===4,'fresh live baseline before award');
    await command({kind:'step'});await page.locator('.round-mvp').waitFor();await check('MVP');await page.screenshot({path:path.join(out,'live-portrait-mvp-1080x1920.png')});
    await page.setViewportSize({width:390,height:694});await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));await check('phone centered MVP');await page.screenshot({path:path.join(out,'live-portrait-mvp-390x694.png')});await page.setViewportSize({width:1080,height:1920});
    const mvpStyles=await page.evaluate(()=>{const h=document.querySelector('.hud'),m=document.querySelector('.round-mvp');return [h.style.getPropertyValue('--mvp-reveal'),m.style.getPropertyValue('--mvp-progress')];});
    for(const progress of [0,.25,.5,.75,1]){
        await page.evaluate(p=>{document.querySelector('.hud').style.setProperty('--mvp-reveal',p);document.querySelector('.round-mvp').style.setProperty('--mvp-progress',p);},String(progress));
        await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));
        if(progress>0)assert(await page.evaluate(p=>{const m=document.querySelector('.round-mvp').getBoundingClientRect(),game=document.querySelector('.portrait-preview-game').getBoundingClientRect();return m.top>=game.top-1&&m.top+m.height*p<=game.bottom+1&&Math.abs(m.top+m.height*p/2-(game.top+game.height/2))<1&&[...document.querySelectorAll('.observed,.roster,.radar-widget')].every(e=>e.getBoundingClientRect().top>=m.top+m.height*p-1);},progress),'MVP reveal remains centered over the game without covering the observer, radar or cards');
    }
    await page.evaluate(([h,m])=>{const hud=document.querySelector('.hud'),mvp=document.querySelector('.round-mvp');h?hud.style.setProperty('--mvp-reveal',h):hud.style.removeProperty('--mvp-reveal');m?mvp.style.setProperty('--mvp-progress',m):mvp.style.removeProperty('--mvp-progress');},mvpStyles);
    await command({kind:'step'});await until(async()=>await page.locator('.round-mvp').count()===0,'freeze dismisses MVP');await check('freeze');
    assert(await page.locator('.live-map-series').evaluate(e=>getComputedStyle(e).opacity==='1'&&!e.hasAttribute('aria-hidden')),'freeze shows the map series');
    await command({kind:'step'});await until(async()=>await page.locator('.scoreboard .team-logo').count()===0,'logo fallback');await check('long team name and no logos');
    await page.setViewportSize({width:390,height:694});await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));await check('phone long names, no logos and three-digit ammo');
    assert(await page.locator('.observed').evaluate(e=>{const parts=['.player-name','.observed-vitals','.observed-loadout > .weapon-cell','.ammo-cell'].map(s=>e.querySelector(s)).filter(Boolean);return parts.every((a,i)=>parts.slice(i+1).every(b=>{const x=a.getBoundingClientRect(),y=b.getBoundingClientRect();return Math.min(x.right,y.right)-Math.max(x.left,y.left)<1||Math.min(x.bottom,y.bottom)-Math.max(x.top,y.top)<1;}));}),'phone observer name, health, weapon and ammunition do not overlap');
    await page.screenshot({path:path.join(out,'phone-missing-logos-390x694.png')});await page.setViewportSize({width:1080,height:1920});
    await command({kind:'step'});await page.locator('.waiting').waitFor();await check('no game');
    await command({kind:'step'});await page.locator('.roster .live-player').first().waitFor();await check('restored live');
    await page.screenshot({path:path.join(out,'live-portrait-1080x1920.png')});assert.deepEqual(errors,[]);
    const combinedPositions=new Map();
    for(const {map,suffix} of terrainLevels){
        const composite=!!compositeSamples[map],filename=map+(composite?'_combined':suffix)+'.svg';
        await command({kind:'step'});await until(async()=>await page.locator('.radar-widget svg > image').first().getAttribute('href')?.then(href=>href?.endsWith('/assets/radar/'+filename)),'terrain '+map+suffix);
        await check('terrain '+map+suffix);
        if(map==='de_nuke')assert.deepEqual(await page.locator('.radar-site').allTextContents(),['A','B'],'both Nuke sites remain visible on their floor');
        if(map==='de_vertigo')assert.equal(await page.locator('.radar-site').count(),2,'Vertigo sites remain on the upper part of the shared canvas');
        if(composite){
            const aligned=await page.locator('.radar-widget').evaluate(async(radar,point)=>{
                const source=await(await fetch(radar.querySelector('svg > image').getAttribute('href'))).text();
                const doc=new DOMParser().parseFromString(source,'image/svg+xml');
                return ['main','lower'].map((floor,i)=>{
                    const matrix=doc.querySelector(`[data-floor="${floor}"]`).transform.baseVal.consolidate().matrix;
                    const actual=new DOMPoint(point.x,point.y).matrixTransform(matrix);
                    const marker=[...radar.querySelectorAll('.radar-player')].find(e=>e.querySelector('.radar-digit-text')?.textContent===(i?'6':'1'));
                    return {x:Number(marker.dataset.radarX),y:Number(marker.dataset.radarY),expectedX:actual.x/1024*100,expectedY:actual.y/1024*100};
                });
            },compositeSamples[map]);
            assert(aligned.every(p=>Math.abs(p.x-p.expectedX)<.0011&&Math.abs(p.y-p.expectedY)<.0011),'actual WASM player targets align with both embedded SVG floor transforms: '+map);
            assert(aligned[0].x===aligned[1].x&&aligned[0].y<50&&aligned[1].y>50,'identical XY positions remain separate on upper and lower: '+map);
            const positions=aligned.map(({x,y})=>({x,y}));
            if(suffix)assert.deepEqual(positions,combinedPositions.get(map),'observer switching floors never moves either player or changes the shared drawing');
            else combinedPositions.set(map,positions);
            await page.screenshot({path:path.join(out,'combined-'+map+(suffix?'-observing-lower':'-observing-upper')+'.png')});
        }
        const fit=await page.locator('.radar-widget').evaluate(async radar=>{
            const image=new Image();image.src=radar.querySelector('svg > image').getAttribute('href');await image.decode();
            const canvas=document.createElement('canvas');canvas.width=image.naturalWidth;canvas.height=image.naturalHeight;
            const ctx=canvas.getContext('2d',{willReadFrequently:true});ctx.drawImage(image,0,0);
            const rgba=ctx.getImageData(0,0,canvas.width,canvas.height).data;
            const painted=y=>{for(let x=0;x<canvas.width;x++)if(rgba[(y*canvas.width+x)*4+3])return true;return false;};
            let first=0,last=canvas.height-1;while(!painted(first))first++;while(!painted(last))last--;
            const r=radar.getBoundingClientRect(),series=document.querySelector('.live-map-series').getBoundingClientRect(),hud=document.querySelector('.hud').getBoundingClientRect();
            return {top:r.top+r.height*first/canvas.height,bottom:r.top+r.height*(last+1)/canvas.height,allowedTop:series.bottom,allowedBottom:hud.bottom-hud.width*.03};
        });
        assert(fit.top>=fit.allowedTop-1&&fit.bottom<=fit.allowedBottom+1,map+': actual radar terrain fits completely below the game without cropping');
    }
    for(const count of seriesCounts){
        await command({kind:'step'});await until(async()=>await page.locator('.live-map-series article').count()===count,'series '+count);
        await check('series '+count);
        if(count)assert(await page.locator('.live-map-series').evaluate(e=>{const box=e.getBoundingClientRect();return [...e.querySelectorAll('article')].every(cell=>{const r=cell.getBoundingClientRect();return r.left>=box.left-1&&r.right<=box.right+1&&r.top>=box.top-1&&r.bottom<=box.bottom+1;});}),'all '+count+' maps fit without hidden cells');
        else assert.equal(await page.locator('.live-map-series').count(),0,'absent map metadata leaves no empty series strip');
        await page.screenshot({path:path.join(out,'series-'+count+'-1080x1920.png')});
    }
    // Exercise actual CSS transitions and reverse a half-finished exit using only
    // source phase updates. Layout rectangles and the section identity must persist.
    await command({kind:'step'});await until(async()=>await page.locator('.live-map-series article').count()===3,'three-map freeze before motion');
    await page.setViewportSize({width:390,height:694});await page.emulateMedia({reducedMotion:'no-preference'});
    const seriesGeometry=()=>page.locator('.live-map-series,.radar-widget,.live-branding,.roster').evaluateAll(nodes=>nodes.map(e=>{const r=e.getBoundingClientRect();return [e.className,r.x,r.y,r.width,r.height];}));
    const reservedGeometry=await seriesGeometry();
    await page.locator('.live-map-series').evaluate(e=>window.portraitSeriesNode=e);
    const seekSeries=progress=>page.locator('.live-map-series').evaluate((e,p)=>{
        const animations=e.getAnimations({subtree:true});
        if(!animations.some(a=>a.transitionProperty==='opacity'))throw Error('Missing map-series opacity transition');
        for(const a of animations){a.pause();a.currentTime=Number(a.effect.getTiming().duration)*p;}
        return {opacity:Number(getComputedStyle(e).opacity),visibility:getComputedStyle(e).visibility};
    },progress);
    await command({kind:'step'});await page.waitForFunction(()=>document.querySelector('.live-map-series')?.dataset.seriesHidden==='true'&&document.querySelector('.live-map-series').getAnimations().some(a=>a.transitionProperty==='opacity'));
    const exiting=await seekSeries(.5);
    assert(exiting.opacity>0&&exiting.opacity<1&&exiting.visibility==='visible','exit fades rather than instantly hiding the map series');
    assert.deepEqual(await seriesGeometry(),reservedGeometry,'exit preserves all reserved geometry');
    await page.screenshot({path:path.join(out,'map-series-exit-half-390x694.png')});
    await command({kind:'step'});await page.waitForFunction(()=>document.querySelector('.live-map-series')?.dataset.seriesHidden==='false'&&document.querySelector('.live-map-series').getAnimations().some(a=>a.transitionProperty==='opacity'));
    const entering=await seekSeries(.5);
    assert(entering.opacity>exiting.opacity&&entering.opacity<1,'interrupted exit reverses toward visible from its current opacity');
    assert(await page.locator('.live-map-series').evaluate(e=>e===window.portraitSeriesNode),'phase changes reuse the existing map-series section');
    assert.deepEqual(await seriesGeometry(),reservedGeometry,'reversed entry preserves reserved geometry');
    await page.screenshot({path:path.join(out,'map-series-enter-half-390x694.png')});
    await page.locator('.live-map-series').evaluate(e=>e.getAnimations({subtree:true}).forEach(a=>a.finish()));
    await page.screenshot({path:path.join(out,'freeze-portrait-390x694.png')});
    await command({kind:'step'});await page.waitForFunction(()=>{const e=document.querySelector('.live-map-series'),s=e&&getComputedStyle(e);return e?.dataset.seriesHidden==='true'&&s.opacity==='0'&&s.visibility==='hidden';});
    assert.deepEqual(await seriesGeometry(),reservedGeometry,'completed exit keeps the radar, logos and player blocks stationary');
    await page.screenshot({path:path.join(out,'live-portrait-390x694.png')});
    await page.emulateMedia({reducedMotion:'reduce'});await command({kind:'step'});await page.waitForFunction(()=>document.querySelector('.live-map-series')?.dataset.seriesHidden==='false');
    assert(await page.locator('.live-map-series').evaluate(e=>getComputedStyle(e).opacity==='1'&&getComputedStyle(e).visibility==='visible'&&e.getAnimations({subtree:true}).length===0),'pause restores the series immediately with reduced motion');
    assert.deepEqual(await seriesGeometry(),reservedGeometry,'pause retains the same reserved space');
    await page.setViewportSize({width:1080,height:1920});await check('pause after interrupted series animation');
    const radarGeometry=()=>page.locator('.radar-widget').evaluate(e=>{const r=e.getBoundingClientRect();return [r.x,r.y,r.width,r.height];});
    const beforeBranding=await radarGeometry();
    for(const [label,competition,sponsors]of [['no branding',0,0],['competition only',1,0],['sponsors only',0,1],['both logos restored',1,1]]){
        await command({kind:'step'});await until(async()=>await page.locator('.live-competition-logo').count()===competition&&await page.locator('.sponsor-rotation').count()===sponsors,label);
        await page.locator('.kill-event').last().waitFor();
        await check(label);assert.deepEqual(await radarGeometry(),beforeBranding,'branding visibility does not resize or move the radar');
    }
    await writeFile(path.join(out,'result.json'),JSON.stringify({passed:true,report,errors},null,2));
    console.log('PASS 9:16 composition, viewport scaling, simultaneous landscape output, fixed route, shared panel isolation, player camera, MVP/freeze and missing data: '+out);
}finally{
    if(origin&&control)try{await control.request.post(new URL('__dev/command',origin).href,{headers:{'X-SOU-DEV':'1'},data:{kind:'stop'},timeout:2000});}catch{}
    await browser?.close();if(host.exitCode===null)host.kill();await writeFile(path.join(out,'host.log'),log);
}
