import assert from 'node:assert/strict';
import {spawn, execFileSync} from 'node:child_process';
import {readFile, writeFile, mkdir, mkdtemp} from 'node:fs/promises';
import path from 'node:path';
import {chromium, firefox} from 'playwright';
import {sdkToolPath} from './sdk-tool.mjs';

const pkg = path.resolve(process.argv[2]);
const out = path.resolve(process.argv[3] ?? 'artifacts/matchbar-killfeed-preview');
const before = process.argv.includes('--before');
await mkdir(out, {recursive: true});
const run = await mkdtemp(path.join(out, 'run-'));
const fixturePath = path.join(run, 'fixture.json');
execFileSync('dotnet', [sdkToolPath, 'fixtures', 'create', fixturePath]);
const source = JSON.parse(await readFile(fixturePath, 'utf8'));
const base = source.snapshots[0];
const logo = '/cast-media/matchbar-demo.svg';
base.managedMatch = {
    id: 'matchbar-layout', name: 'Matchbar layout', bestOf: 3,
    teamA: {id: 'A', name: 'TROPA DO CAFÉ', shortName: 'TROPA', logo: null, seriesWins: 0},
    teamB: {id: 'B', name: 'ALRA ESPORTS', shortName: 'ALRA', logo, seriesWins: 1},
    ct: {side: 'counterTerrorists', status: 'manual', teamId: 'A', teamAScore: 2, teamBScore: 0},
    t: {side: 'terrorists', status: 'manual', teamId: 'B', teamAScore: 2, teamBScore: 0},
    competition: {id: 'league', name: 'LIGA GAMERS CLUB', seasonId: null, seasonName: '2026', sections: [], round: 'SÉRIE A · DEZEMBRO'}
};
base.game.managedMatch = base.managedMatch;
base.game.map = 'de_mirage';
base.game.roundPhase = 'live';
base.game.countdown = {phase: 'paused', secondsRemaining: 0};
base.game.ct.score = 2;
base.game.t.score = 0;
base.game.bomb = null;
base.game.roundBomb = null;
const participant = (i, name) => ({entityIndex: i + 1, steamId: base.game.players[i].steamId, name, side: i < 5 ? 'counterTerrorists' : 'terrorists'});
const kills = [
    {killer: participant(0, 'ASTER'), victim: participant(5, 'FLINT'), headshot: true},
    {killer: participant(6, 'CINDER'), victim: participant(1, 'VALE'), throughSmoke: true, wallbang: true},
    {killer: participant(2, 'ORION'), victim: participant(7, 'ASH'), assister: participant(3, 'MIRA'), flashAssist: true},
    {killer: participant(8, 'SABLE'), victim: participant(4, 'NOVA'), weapon: 'weapon_awp', weaponKind: 'awp', noScope: true, attackerBlind: true, headshot: true}
].map((k, i) => ({id: i + 1, connectionId: '11111111-1111-1111-1111-111111111111', epoch: 1,
    gameTimeSeconds: 100 + i, killer: null, victim: null, assister: null, weapon: 'weapon_ak47', weaponKind: 'ak47',
    flashAssist: false, headshot: false, wallbang: false, attackerBlind: false, throughSmoke: false, noScope: false, ...k}));
const cases = [
    {name: 'left-missing', left: null, right: logo},
    {name: 'right-missing', left: logo, right: null},
    {name: 'both-missing', left: null, right: null},
    {name: 'both-logos', left: logo, right: logo},
    {name: 'failed-logo', left: '/cast-media/broken-team-logo.svg', right: logo},
    {name: 'unbroken-names', left: null, right: null, long: true},
    {name: 'series-hidden', left: null, right: null, series: false},
    {name: 'long-killfeed', left: null, right: logo, longKills: true},
    {name: 'empty-killfeed', left: null, right: logo, emptyKills: true},
    {name: 'live-preview', left: null, right: logo}
];
source.snapshots = cases.map((c, i) => {
    const s = structuredClone(base), match = s.managedMatch;
    match.teamA.logo = c.left;
    match.teamB.logo = c.right;
    if (c.long) {
        match.teamA.name = 'TROPA_DO_CAFE_COM_NOME_MUITO_LONGO_SEM_ESPACOS';
        match.teamB.name = 'ALRA_ESPORTS_COM_NOME_MUITO_LONGO_SEM_ESPACOS';
    }
    s.game.managedMatch = match;
    s.game.killFeed = kills.map(k => ({...k, id: k.id + i * 10}));
    if (c.longKills) {
        s.game.killFeed = s.game.killFeed.map(k => ({...k,
            killer: {...k.killer, name: 'KILLER_WITH_A_VERY_LONG_UNBROKEN_NAME'},
            victim: {...k.victim, name: 'VICTIM_WITH_A_VERY_LONG_UNBROKEN_NAME'},
            assister: participant(3, 'ASSISTANT_WITH_A_VERY_LONG_UNBROKEN_NAME'),
            headshot: true, throughSmoke: true, wallbang: true, noScope: true, attackerBlind: true
        }));
    }
    if (c.emptyKills) s.game.killFeed = [];
    return s;
});
source.loop = false;
source.intervalMilliseconds = 5000;
await writeFile(fixturePath, JSON.stringify(source));
const manifest = JSON.parse(await readFile(path.join(pkg, 'hud.json'), 'utf8'));
const host = spawn('dotnet', [sdkToolPath, 'dev', pkg, '--port', '0', '--fixture', fixturePath], {stdio: ['ignore', 'pipe', 'pipe']});
let hostLog = '', origin, browser, control;
host.stdout.on('data', v => { hostLog += v; });
host.stderr.on('data', v => { hostLog += v; });
const until = async (fn, label, timeout = 30000) => {
    const end = Date.now() + timeout;
    while (!await fn()) {
        if (host.exitCode !== null) throw new Error('SDK host exited: ' + hostLog);
        if (Date.now() > end) throw new Error('Timeout: ' + label + '\n' + hostLog);
        await new Promise(resolve => setTimeout(resolve, 30));
    }
};
const report = [];
try {
    await until(() => /Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/.test(hostLog), 'SDK host');
    origin = hostLog.match(/Development preview: (http:\/\/127\.0\.0\.1:\d+\/)/)[1];
    const type = process.env.HUD_TEST_BROWSER === 'firefox' ? firefox : chromium;
    browser = await type.launch({headless: true, ...(type === chromium ? {executablePath: process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE} : {})});
    const context = await browser.newContext({viewport: {width: 1920, height: 1080}});
    const page = await context.newPage();
    control = page;
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    await context.route('**/cast-media/matchbar-demo.svg', route => route.fulfill({contentType: 'image/svg+xml', body:
        '<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100" viewBox="0 0 100 100"><path d="M50 4 91 23 84 73 50 96 16 73 9 23Z" fill="#d88424" stroke="#fff" stroke-width="3"/><path d="m50 17 26 17-8 29H32L24 34Z" fill="#122953"/><path d="m35 40 15-15 15 15-5 18H40Z" fill="#fff"/><text x="50" y="80" text-anchor="middle" fill="#fff" font-family="sans-serif" font-size="17" font-weight="bold">ALRA</text></svg>'}));
    await context.route('**/cast-media/broken-team-logo.svg', route => route.fulfill({status: 404, body: ''}));
    const styles = await readFile(before ? path.join(out, 'before.css') : 'src/BasicHud/wwwroot/hud.css', 'utf8');
    await context.route('**/hud.css', route => route.fulfill({contentType: 'text/css', body: styles}));
    let backdrop;
    try {backdrop = await readFile('artifacts/cs2-mirage-background.jpg');}
    catch (error) {if (error.code !== 'ENOENT') throw error;}
    await context.route('**/__matchbar-background.jpg', route => route.fulfill(backdrop
        ? {contentType: 'image/jpeg', body: backdrop}
        : {contentType: 'image/svg+xml', body: '<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080"><path fill="#242c33" d="M0 0h1920v1080H0z"/></svg>'}));
    await page.goto(origin);
    const command = async data => {
        const r = await page.request.post(new URL('__dev/command', origin).href, {headers: {'X-SOU-DEV': '1'}, data});
        assert(r.ok(), await r.text());
    };
    await command({kind: 'pause'});
    // Close the development control iframe and use the actual packaged HUD directly.
    await page.locator('#hud').evaluate(e => e.remove());
    const hud = await context.newPage();
    hud.on('pageerror', e => errors.push(e.message));
    await hud.goto(new URL(`hud-packages/${manifest.id}/${manifest.version}/`, origin).href);
    await hud.locator('.scoreboard').waitFor({timeout: 30000});
    await hud.evaluate(() => document.fonts.ready);
    await hud.addStyleTag({content: 'body{background:#242c33 url(/__matchbar-background.jpg) center/cover no-repeat}'});
    for (let i = 0; i < cases.length; ++i) {
        const c = cases[i];
        if (i) await command({kind: 'step'});
        await command({kind: 'panel', values: {display: {hideSeries: c.series === false}}});
        const expected = source.snapshots[i].managedMatch;
        await until(async () => await hud.locator('.team-heading.ct .team-name').getAttribute('title') === expected.teamA.name
            && await hud.locator('.team-heading.ct .team-logo').count() === (c.left && c.name !== 'failed-logo' ? 1 : 0)
            && await hud.locator('.team-heading.t .team-logo').count() === (c.right ? 1 : 0), c.name);
        for (const width of [1920, 1280]) {
            await hud.setViewportSize({width, height: width * 9 / 16});
            await hud.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
            const geometry = await hud.evaluate(() => {
                const rect = e => {const r = e.getBoundingClientRect(); return {left:r.left, right:r.right, top:r.top, bottom:r.bottom, width:r.width, height:r.height, cy:(r.top+r.bottom)/2};};
                const strip = document.querySelector('.score-strip');
                const teams = [...document.querySelectorAll('.team-heading')].map(e => {
                    const name = e.querySelector('.team-name'), series = e.querySelector('.series-wins');
                    return {team:rect(e), logo:!!e.querySelector('.team-logo'), name:rect(name), title:name.title,
                        series:series ? rect(series) : null, nameFont:parseFloat(getComputedStyle(name).fontSize)};
                });
                const rows = [...document.querySelectorAll('.kill-event')].map(e => ({...rect(e), font:parseFloat(getComputedStyle(e).fontSize),
                    icons:[...e.querySelectorAll('.kill-weapon,.kill-modifier')].map(rect)}));
                return {strip:rect(strip), teams, scores:[...document.querySelectorAll('.score-strip > .score')].map(rect), clock:rect(document.querySelector('.score-strip > .clock')), rows};
            });
            if (!before) {
                for (const t of geometry.teams) {
                    if (!t.logo) {
                        assert(t.name.left >= t.team.left - 1 && t.name.right <= t.team.right + 1, `${c.name}: name stays inside its team column`);
                        assert(Math.abs(t.name.cy - t.team.cy) < 1, `${c.name}: name stays centered beside the series marks`);
                    }
                    if (t.series) assert(Math.abs(t.series.cy - t.team.cy) < 1, `${c.name}: series marks stay centered toward the score`);
                }
                assert.equal(geometry.scores.length, 2);
                assert(Math.abs(geometry.scores[0].width - width * .028) < 1 && Math.abs(geometry.scores[1].width - width * .028) < 1, 'scores retain their column widths');
                assert(Math.abs(geometry.clock.width - width * .044) < 1, 'clock retains its column width');
                for (const row of geometry.rows) {
                    assert(row.font >= width * .0094, 'killfeed uses the enlarged text size');
                    assert(row.left >= 0 && row.right <= width, 'killfeed stays inside the canvas');
                    assert(row.height >= width * .02, 'killfeed rows are comfortably sized');
                }
            }
            report.push({case:c.name, width, ...geometry});
            if (width === 1920) {
                await hud.locator('.scoreboard').screenshot({path:path.join(out, `${before?'before':'after'}-${c.name}-matchbar.png`)});
                if (c.name === 'left-missing' || c.name === 'live-preview') {
                    await hud.screenshot({path:path.join(out, `${before?'before':'after'}-${c.name}-1920x1080.png`)});
                    if (await hud.locator('.kill-event').count()) await hud.locator('.killfeed').screenshot({path:path.join(out, `${before?'before':'after'}-${c.name}-killfeed.png`)});
                }
            }
        }
        console.log(`${before?'RECORDED':'PASS'} ${c.name}: matchbar and killfeed at 1920/1280`);
    }
    assert.deepEqual(errors, []);
    if (!before) assert(report.some(r => r.rows.length >= 4), 'preview includes four actual killfeed events');
    await writeFile(path.join(out, before ? 'before-report.json' : 'report.json'), JSON.stringify({before, browser:type.name(), errors, states:report}, null, 2));
    console.log('Evidence: '+out);
} finally {
    if (origin && control) try {await control.request.post(new URL('__dev/command', origin).href, {headers:{'X-SOU-DEV':'1'}, data:{kind:'stop'}, timeout:2000});} catch {}
    await browser?.close();
    if (host.exitCode === null) host.kill();
    await writeFile(path.join(out, 'host.log'), hostLog);
}
