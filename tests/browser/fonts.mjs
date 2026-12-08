import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {spawn} from 'node:child_process';
import {mkdtemp, readFile, writeFile, mkdir} from 'node:fs/promises';
import path from 'node:path';
import {chromium} from 'playwright';
import {sdkToolPath} from './sdk-tool.mjs';

// Exercise the published WASM package in isolated Edge and stock Firefox profiles.
const pkg = path.resolve(process.argv[2]);
const out = await mkdtemp(path.resolve('artifacts/fonts-browser-'));
const manifest = JSON.parse(await readFile(path.join(pkg, 'hud.json'), 'utf8'));
const inventory = JSON.parse(await readFile(path.join(pkg, 'LICENSES/fonts.json'), 'utf8'));
for (const font of inventory.fonts) {
    const data = await readFile(path.join(pkg, 'wwwroot/assets/fonts', font.file));
    assert.equal(createHash('sha256').update(data).digest('hex'), font.sha256);
    const tags = Array.from({length: data.readUInt16BE(4)}, (_, i) => data.toString('ascii', 12 + i * 16, 16 + i * 16));
    assert(!tags.includes('fvar'), `${font.file} must be static`);
}
const css = await readFile(path.join(pkg, 'wwwroot/hud.css'), 'utf8');
assert(!/local\(|Bahnschrift|Segoe UI|Arial|Helvetica|Impact/.test(css));
const source = JSON.parse(await readFile('tests/fixtures/recording-showcase.json', 'utf8'));
for (const snap of source.snapshots) {
    for (const match of [snap.managedMatch, snap.game?.managedMatch].filter(Boolean)) {
        match.teamA.logo = null; match.teamB.logo = null;
    }
}
const fixture = path.join(out, 'fixture.json');
await writeFile(fixture, JSON.stringify(source));
const host = spawn('dotnet', [sdkToolPath, 'dev', pkg, '--port', '0', '--fixture', fixture], {stdio: ['ignore', 'pipe', 'pipe']});
let log = '', edge, firefox, ws, origin, cookie;
host.stdout.on('data', b => log += b); host.stderr.on('data', b => log += b);
const until = async fn => {
    const end = Date.now() + 40000;
    while (!await fn()) {
        if (Date.now() > end) throw Error('Timed out waiting for isolated font test');
        await new Promise(r => setTimeout(r, 50));
    }
};
const probe = async fonts => {
    const sample = "CATGIRL TOILETSPLAY HBSN Wank'ePEW Ü ä é 0123456789 $25,400";
    const results = [];
    const holder = document.createElement('div'); holder.id = 'font-proof';
    holder.style.cssText = 'position:fixed;left:0;bottom:0;background:#101b30;color:white;z-index:99999;pointer-events:none';
    for (const f of fonts) {
        const family = `sOU ${f.family}`;
        const spec = `${f.weight} 24px "${family}"`;
        const loaded = await document.fonts.load(spec, sample);
        const canvas = document.createElement('canvas'); const c = canvas.getContext('2d');
        c.font = spec;
        const row = document.createElement('div'); row.id = `font-${f.family}-${f.weight}`;
        row.style.font = spec; row.textContent = sample; holder.append(row);
        results.push({family, weight: f.weight, loaded: loaded.length, width: c.measureText(sample).width});
    }
    document.body.append(holder);
    await document.fonts.ready;
    const roles = ['.player-name', '.card-health', '.clock', '.roster-heading', '.recording-title', '.chart-round', '.radar-slot'];
    return {results, roles: roles.flatMap(selector => [...document.querySelectorAll(selector)].slice(0, 2).map(el => ({selector, family: getComputedStyle(el).fontFamily}))), resources: performance.getEntriesByType('resource').filter(e => e.name.includes('/assets/fonts/')).map(e => e.name)};
};
const report = {staticFiles: inventory.fonts.length, browsers: []};
try {
    await until(() => /Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/.test(log));
    origin = log.match(/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/)[1];
    const boot = await fetch(origin);
    cookie = boot.headers.getSetCookie().map(s => s.split(';')[0]).join('; ');
    const response = await fetch(new URL('__dev/command', origin), {method: 'POST', headers: {'Content-Type':'application/json', 'X-SOU-DEV':'1', Cookie:cookie}, body:JSON.stringify({kind:'pause'})});
    assert(response.ok);
    const url = new URL(`hud-packages/${manifest.id}/${manifest.version}/`, origin).href;
    edge = await chromium.launch({executablePath: process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE, headless: true});
    const page = await edge.newPage({viewport:{width:1920,height:1080}});
    await page.goto(url); await page.locator('.live-player').first().waitFor();
    const edgeProof = await page.evaluate(probe, inventory.fonts);
    const cdp = await page.context().newCDPSession(page);
    await cdp.send('DOM.enable'); await cdp.send('CSS.enable');
    const {root} = await cdp.send('DOM.getDocument');
    const used = [];
    for (const f of inventory.fonts) {
        const {nodeId} = await cdp.send('DOM.querySelector', {nodeId:root.nodeId, selector:`#font-${f.family}-${f.weight}`});
        const {fonts} = await cdp.send('CSS.getPlatformFontsForNode', {nodeId});
        assert(fonts.length && fonts.every(x => x.isCustomFont), `${f.file}: installed font used`);
        used.push({file:f.file, fonts});
    }
    await page.locator('#font-proof').evaluate(e => e.remove());
    await page.screenshot({path:path.join(out, 'edge-live.png')});
    report.browsers.push({name:'Edge',version:edge.version(), ...edgeProof, used});

    const profile = path.join(out, 'firefox-profile'); await mkdir(profile);
    firefox = spawn('C:/Program Files/Mozilla Firefox/firefox.exe', ['--headless','--no-remote','--profile',profile,'--remote-debugging-port','0'], {stdio:['ignore','pipe','pipe']});
    let ffLog = ''; firefox.stderr.on('data', b => ffLog += b); firefox.stdout.on('data', b => ffLog += b);
    await until(() => /WebDriver BiDi listening on (ws:\/\/127\.0\.0\.1:\d+)/.test(ffLog));
    ws = new WebSocket(ffLog.match(/WebDriver BiDi listening on (ws:\/\/127\.0\.0\.1:\d+)/)[1] + '/session');
    await new Promise((r,j) => {ws.onopen=r;ws.onerror=j;});
    let seq = 0; const pending = new Map();
    ws.onmessage = e => {const d=JSON.parse(e.data); if(pending.has(d.id)){const {r,j}=pending.get(d.id);pending.delete(d.id);d.type==='error'?j(Error(JSON.stringify(d))):r(d.result);}};
    const call = (method,params={}) => new Promise((r,j) => {const id=++seq;pending.set(id,{r,j});ws.send(JSON.stringify({id,method,params}));});
    const session = await call('session.new',{capabilities:{}});
    const tab = await call('browsingContext.create',{type:'tab'});
    await call('browsingContext.setViewport',{context:tab.context,viewport:{width:1920,height:1080},devicePixelRatio:1});
    await call('browsingContext.navigate',{context:tab.context,url,wait:'complete'});
    const evaluate = async expression => {
        const r = await call('script.evaluate',{expression,target:{context:tab.context},awaitPromise:true});
        assert.equal(r.type, 'success', JSON.stringify(r)); return r.result.value;
    };
    await until(() => evaluate('!!document.querySelector(".live-player")'));
    const ffProof = JSON.parse(await evaluate(`(async()=>JSON.stringify(await (${probe.toString()})(${JSON.stringify(inventory.fonts)})))()`));
    await evaluate('document.getElementById("font-proof").remove(); true');
    const shot = await call('browsingContext.captureScreenshot',{context:tab.context,origin:'viewport'});
    await writeFile(path.join(out, 'firefox-live.png'), Buffer.from(shot.data, 'base64'));
    report.browsers.push({name:'Firefox',version:session.capabilities.browserVersion,...ffProof});
    for (const [i,f] of inventory.fonts.entries()) {
        const a=edgeProof.results[i], b=ffProof.results[i];
        assert(a.loaded > 0 && b.loaded > 0, `${f.file} failed to load`);
        // Firefox rounds advances to app units; allow subpixel accumulation over this long sample.
        assert(Math.abs(a.width-b.width)<0.5, `${f.file}: differing text width ${a.width}/${b.width}`);
        for (const proof of [edgeProof,ffProof]) assert(proof.resources.some(url=>url.endsWith('/'+f.file)), `${f.file} not served from package`);
    }
    for (const proof of [edgeProof,ffProof]) for (const role of proof.roles) assert(/^"?sOU /.test(role.family), JSON.stringify(role));
    await call('session.end');
    report.passed = true;
    await writeFile(path.join(out,'result.json'),JSON.stringify(report,null,2));
    console.log(`PASS: ${inventory.fonts.length} bundled static faces, custom-font proof in Edge, matching text widths in Firefox. Evidence: ${out}`);
} finally {
    ws?.close(); if(firefox?.exitCode===null)firefox.kill(); await edge?.close();
    if(origin)try{await fetch(new URL('__dev/command',origin),{method:'POST',headers:{'Content-Type':'application/json','X-SOU-DEV':'1',Cookie:cookie},body:JSON.stringify({kind:'stop'})});}catch{}
    if(host.exitCode===null)host.kill();
    await writeFile(path.join(out,'host.log'),log);
}
