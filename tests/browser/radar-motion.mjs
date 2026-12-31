import assert from 'node:assert/strict';
import {readFile, writeFile, mkdir} from 'node:fs/promises';
import path from 'node:path';
import {chromium, firefox} from 'playwright';

const pkg=path.resolve(process.argv[2]??'src/BasicHud'),out=path.resolve(process.argv[3]??'artifacts/radar-motion');
const webroot=path.join(pkg,'wwwroot'),css=await readFile(path.join(webroot,'hud.css'),'utf8');
const motion=await readFile(path.join(webroot,'radar-motion.js'),'utf8');
await mkdir(out,{recursive:true});
const browserName=['firefox','edge'].includes(process.env.HUD_TEST_BROWSER)?process.env.HUD_TEST_BROWSER:'chromium';
const browser=await (browserName==='firefox'?firefox:chromium).launch({headless:true,
    ...(browserName==='edge'?{channel:'msedge'}:browserName==='chromium'&&process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE?{executablePath:process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE}:{})});
const report={browser:browserName,version:browser.version(),raster:[],cadence:[]},errors=[];
const marker=(x=20,y=20)=>`<div class="radar-player ct active carrier flashed" data-radar-x="${x}" data-radar-y="${y}"><div class="bolt-dot" style="transform:rotate(104.25deg) scale(.7) translate(-50%,-50%)"></div><div class="bolt-digit" style="--marker-scale:.7"><svg class="radar-digit"><use href="/assets/radar-digits.svg#digit-8" width="100%" height="100%"></use></svg><span class="radar-digit-text">8</span></div></div>`;
async function prepare(context,{size=422.4,script=false}={}){
    const page=await context.newPage();page.on('pageerror',error=>errors.push(error.message));
    await page.route('http://radar.test/**',async route=>{
        const url=new URL(route.request().url());
        if(url.pathname.startsWith('/assets/fonts/'))return route.fulfill({body:await readFile(path.join(webroot,url.pathname)),contentType:'font/ttf'});
        if(url.pathname==='/assets/radar-digits.svg')return route.fulfill({body:await readFile(path.join(webroot,'assets/radar-digits.svg')),contentType:'image/svg+xml'});
        if(url.pathname==='/motion.js')return route.fulfill({body:motion,contentType:'text/javascript'});
        return route.fulfill({contentType:'text/html',body:`<!doctype html><style>${css}
            body{margin:0;background:white}.radar-widget{position:absolute;left:0;top:0;width:${size}px;height:${size}px}
            .legacy .radar-player{filter:none;will-change:auto}.legacy .radar-digit{display:none}.legacy .radar-digit-text{display:block}
            .raster .bolt-dot{display:none}.raster .bolt-digit{text-shadow:none}
            </style><section class="radar-widget" data-radar-sample="0">${marker()}</section>${script?'<script src="/motion.js"></script>':''}`});
    });
    await page.goto('http://radar.test/');await page.evaluate(()=>document.fonts.load('700 24px \"sOU Arimo\"'));await page.evaluate(()=>document.fonts.ready);
    await page.waitForFunction(()=>document.querySelector('.radar-digit use')?.getBBox().width>0,{},{polling:10});
    if(script)await page.waitForFunction(()=>document.querySelector('.radar-player')?.style.visibility==='visible',{},{polling:10});
    return page;
}
async function ink(page,png){
    return page.evaluate(async data=>{
        const image=new Image();image.src='data:image/png;base64,'+data;await image.decode();
        const canvas=document.createElement('canvas');canvas.width=image.naturalWidth;canvas.height=image.naturalHeight;
        const context=canvas.getContext('2d');context.drawImage(image,0,0);
        const pixels=context.getImageData(0,0,canvas.width,canvas.height).data;
        let weight=0,x=0,y=0;
        for(let i=0;i<pixels.length;i+=4){const w=255-pixels[i];weight+=w;x+=(i/4%canvas.width)*w;y+=Math.floor(i/4/canvas.width)*w;}
        return {x:x/weight/devicePixelRatio,y:y/weight/devicePixelRatio};
    },png.toString('base64'));
}
try{
    // Measure rendered glyph pixels, not just DOM rectangles. The legacy layout is
    // recreated only here, with exactly the same font, scale and fractional targets.
    for(const [size,dpr]of [[288,1],[422.4,1],[691.2,1]]){
        const context=await browser.newContext({viewport:{width:800,height:800},deviceScaleFactor:dpr});
        const page=await prepare(context,{size});
        const methods={};
        for(const method of ['legacy','composited']){
            const frames=[];
            for(let i=0;i<20;i++){
                await page.evaluate(({method,p,size})=>{
                    document.body.className='raster '+method;
                    const e=document.querySelector('.radar-player');
                    e.style.left=method==='legacy'?p/size*100+'%':'0px';e.style.top=method==='legacy'?p/size*100+'%':'0px';
                    const layer=e;layer.style.visibility='visible';layer.style.transform=method==='legacy'?'none':`translate3d(${p}px,${p}px,0)`;
                },{method,p:120.2+i*.05,size});
                await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve))));
                const png=await page.screenshot({clip:{x:100,y:100,width:40,height:40}});
                if(i===0||i===19)await writeFile(path.join(out,`glyph-${size}-${dpr}-${method}-${i}.png`),png);
                frames.push(await ink(page,png));
            }
            const steps=frames.slice(1).map((frame,i)=>frame.y-frames[i].y);
            methods[method]={frames,unchangedY:steps.filter(step=>Math.abs(step)<.005).length,maxYStep:Math.max(...steps.map(Math.abs))};
        }
        const improved=methods.composited;methods.meta=await page.locator('.radar-player').evaluate(e=>{const s=getComputedStyle(e),d=getComputedStyle(e.querySelector('.bolt-digit'));return {filter:s.filter,willChange:s.willChange,font:d.font,fontReady:document.fonts.check(d.font),marker:s.transform,digit:d.transform,dpr:devicePixelRatio,mode:document.compatMode};});
        await writeFile(path.join(out,`raster-${size}-${dpr}.json`),JSON.stringify(methods,null,2));
        assert(improved.maxYStep<.2,`${browserName}/${size}/${dpr}: glyph must not jump a device-pixel row: ${improved.maxYStep}`);
        assert(improved.frames.at(-1).y-improved.frames[0].y>.7,'painted glyph follows the full fractional path');
        assert(improved.maxYStep<methods.legacy.maxYStep/2,'compositing improves actual glyph movement over layout positioning');
        report.raster.push({size,dpr,...methods});await context.close();
    }
    // At HiDPI, a settled text layer may be re-rasterized after motion stops.
    // Measure the actual running rAF path against the original CSS transition,
    // rather than pausing each target for a screenshot and testing idle hinting.
    const liveContext=await browser.newContext({viewport:{width:900,height:500},deviceScaleFactor:2,reducedMotion:'no-preference'});
    const live=await prepare(liveContext,{script:true});
    await live.addStyleTag({content:'.bolt-dot{display:none}.bolt-digit{text-shadow:none}.legacy .radar-player{visibility:visible;transition:left 50ms linear,top 50ms linear;transform:none!important;will-change:auto;filter:none}'});
    await live.evaluate(()=>{
        const widget=document.querySelector('.radar-widget');widget.classList.add('improved');
        const legacy=widget.cloneNode(true);legacy.classList.remove('improved');legacy.classList.add('legacy');legacy.style.left='450px';
        const old=legacy.querySelector('.radar-player');old.removeAttribute('data-radar-x');old.removeAttribute('data-radar-y');old.removeAttribute('style');document.body.append(legacy);
        const size=widget.getBoundingClientRect().width,player=widget.querySelector('.radar-player'),start=performance.now();let seq=0;
        window.radarInputTimer=setInterval(()=>{
            const value=(120.2+(performance.now()-start)*.003)/size*100;
            const target=Math.round(value*1000)/1000;
            old.style.left=target+'%';old.style.top=target+'%';
            player.dataset.radarX=target;player.dataset.radarY=target;widget.dataset.radarSample=String(++seq);
        },1000/30);
    });
    await live.waitForFunction(()=>[...document.querySelectorAll('.radar-player')].every(e=>e.getBoundingClientRect().y>120.6));
    const liveFrames=[];
    for(let i=0;i<32;i++){
        const before=await live.locator('.radar-player').evaluateAll(elements=>elements.map(e=>e.getBoundingClientRect().y));
        const png=await live.screenshot({clip:{x:100,y:100,width:490,height:40}});
        const after=await live.locator('.radar-player').evaluateAll(elements=>elements.map(e=>e.getBoundingClientRect().y));
        const centers=await live.evaluate(async data=>{
            const image=new Image();image.src='data:image/png;base64,'+data;await image.decode();
            const canvas=document.createElement('canvas');canvas.width=image.naturalWidth;canvas.height=image.naturalHeight;
            const ctx=canvas.getContext('2d');ctx.drawImage(image,0,0);const rgba=ctx.getImageData(0,0,canvas.width,canvas.height).data;
            return [0,450*devicePixelRatio].map(left=>{let weight=0,y=0;
                for(let row=0;row<canvas.height;row++)for(let col=left;col<left+40*devicePixelRatio;col++){const w=255-rgba[(row*canvas.width+col)*4];weight+=w;y+=row*w;}
                return y/weight/devicePixelRatio;});
        },png.toString('base64'));
        liveFrames.push({before,after,centers});
    }
    const rasterError=[0,1].map(index=>{
        const valid=liveFrames.filter(frame=>frame.after[index]-frame.before[index]<.3);
        const residuals=valid.map(frame=>frame.centers[index]-((frame.before[index]+frame.after[index])/2-100));
        const mean=residuals.reduce((sum,value)=>sum+value,0)/residuals.length;
        return {samples:valid.length,rms:Math.sqrt(residuals.reduce((sum,value)=>sum+(value-mean)**2,0)/residuals.length),
            flatFrames:liveFrames.slice(1).filter((frame,i)=>Math.abs(frame.centers[index]-liveFrames[i].centers[index])<.005).length};
    });
    report.liveRaster={dpr:2,improved:rasterError[0],legacy:rasterError[1],frames:liveFrames};
    await writeFile(path.join(out,'live-raster.json'),JSON.stringify(report.liveRaster,null,2));
    assert(rasterError[0].samples>=12&&rasterError[0].rms<.15&&rasterError[0].rms<rasterError[1].rms*.6,'running HiDPI glyph tracks subpixels instead of jumping between text raster rows');
    assert(rasterError[0].flatFrames<rasterError[1].flatFrames/2,'running HiDPI glyph does not hold while its DOM coordinates move');
    await liveContext.close();
    const context=await browser.newContext({viewport:{width:800,height:800},reducedMotion:'no-preference'});
    // A deterministic display clock lets the production rAF loop run at arbitrary
    // refresh rates without adding production hooks or relying on CI hardware Hz.
    await context.addInitScript(()=>{
        const clock={now:0,next:0,frames:new Map()};window.radarClock=clock;
        Object.defineProperty(performance,'now',{value:()=>clock.now});
        window.requestAnimationFrame=callback=>{const id=++clock.next;clock.frames.set(id,callback);return id;};
        window.cancelAnimationFrame=id=>clock.frames.delete(id);
    });
    const page=await prepare(context,{script:true});
    for(const hz of [30,60,100])for(const refresh of [30,60,120,144]){
        const result=await page.evaluate(async({hz,refresh,html})=>{
            const clock=window.radarClock;clock.now=0;
            document.querySelector('.radar-widget').innerHTML=html;
            const widget=document.querySelector('.radar-widget');widget.dataset.radarSample='0';
            await Promise.resolve();await Promise.resolve();
            const root=widget.querySelector('.radar-player'),layer=root;
            const originalRotation=root.querySelector('.bolt-dot').style.transform;
            const read=()=>{const m=new DOMMatrix(getComputedStyle(layer).transform),r=widget.getBoundingClientRect();return {x:m.m41/r.width*100,y:m.m42/r.height*100};};
            const events=[];
            for(let i=1;i<=Math.floor(600*hz/1000);i++)events.push({time:i*1000/hz,input:i});
            for(let i=0;i<Math.ceil(700*refresh/1000);i++)events.push({time:7+i*1000/refresh});
            events.sort((a,b)=>a.time-b.time||Number(Boolean(b.input))-Number(Boolean(a.input)));
            let latest={x:20,y:20},maxLag=0,overshoot=false;const frames=[];
            for(const event of events){
                clock.now=event.time;
                if(event.input){
                    const before=layer.style.transform;
                    latest={x:20+event.time*.0006,y:20+event.time*.0004};
                    // Target attributes must not overwrite the compositor-owned style.
                    root.dataset.radarX=latest.x;root.dataset.radarY=latest.y;
                    widget.dataset.radarSample=String(event.input);
                    await Promise.resolve();await Promise.resolve();
                    if(layer.style.transform!==before)throw Error('Target update overwrote the current painted position');
                }else{
                    const callbacks=[...clock.frames.values()];clock.frames.clear();callbacks.forEach(callback=>callback(event.time));
                    const position=read();overshoot||=position.x>latest.x+.0002||position.y>latest.y+.0002;
                    if(event.time>100&&event.time<550){frames.push(position);maxLag=Math.max(maxLag,(20+event.time*.0006-position.x)/.0006);}
                }
            }
            return {hz,refresh,maxLag,overshoot,frames,pending:clock.frames.size,endpoint:read(),latest,
                rotationPreserved:root.querySelector('.bolt-dot').style.transform===originalRotation,
                color:getComputedStyle(root).color,digit:root.querySelector('.bolt-digit').textContent};
        },{hz,refresh,html:marker()});
        assert(!result.overshoot,'interpolation never predicts positions beyond the newest target');
        assert(result.maxLag<=1000/30+.15,`bounded interpolation latency at ${hz}/${refresh}: ${result.maxLag}`);
        assert(result.frames.slice(1).every((p,i)=>p.x>result.frames[i].x&&p.y>result.frames[i].y),`continuous diagonal motion at ${hz} Hz input/${refresh} Hz display`);
        assert(result.rotationPreserved&&result.digit==='8'&&result.color==='rgb(255, 130, 0)','rotation, numeral and bomb-carrier color are preserved');
        assert.equal(result.pending,0,'no idle frame loop remains after reaching the final target');
        assert(Math.abs(result.endpoint.x-result.latest.x)<.0002&&Math.abs(result.endpoint.y-result.latest.y)<.0002,'settled endpoint retains the supplied coordinates');
        report.cadence.push(result);
    }
    // Both SVG objects use viewBox units. Exercise a separate, faster player clock
    // and unchanged snapshots without restarting the current object segment.
    const objects=await page.evaluate(async html=>{
        const clock=window.radarClock,widget=document.querySelector('.radar-widget');
        const settle=async()=>{await Promise.resolve();await Promise.resolve();};
        const tick=time=>{
            clock.now=time;
            const callbacks=[...clock.frames.values()];clock.frames.clear();
            if(callbacks.length>1)throw Error('more than one radar frame loop');
            callbacks.forEach(callback=>callback(time));
        };
        const svg=`<svg viewBox="0 0 100 100">
            <g class="radar-marker grenade" data-radar-x="20" data-radar-y="30"><circle r="2"/></g>
            <g class="radar-marker bomb" data-radar-x="20" data-radar-y="30"><foreignObject x="-2" y="-2" width="4" height="4"><div xmlns="http://www.w3.org/1999/xhtml">B</div></foreignObject></g>
            <g class="radar-marker smoke" transform="translate(40.12345 60)"><circle r="4"/></g>
        </svg>`;
        const read=node=>{
            const m=node.ownerSVGElement.getScreenCTM().inverse().multiply(node.getScreenCTM());
            return [m.e,m.f];
        };
        const move=(node,x,y)=>{node.dataset.radarX=x;node.dataset.radarY=y;};
        const results=[];
        for(const [hz,refresh] of [[20,120],[30,60],[30,144],[60,120],[100,240]]){
            clock.now=0;widget.innerHTML=svg+html;widget.dataset.radarSample='initial';await settle();
            const [grenade,bomb,smoke]=widget.querySelectorAll('g'),player=widget.querySelector('.radar-player');
            const events=[];
            for(let i=1;i<=12;i++)events.push({time:i*1000/hz,i});
            for(let i=1;i<12*refresh/hz+8;i++)events.push({time:i*1000/refresh});
            events.sort((a,b)=>a.time-b.time||Number(Boolean(b.i))-Number(Boolean(a.i)));
            let last=20,latest=20,maxError=0;
            for(const {time,i} of events){
                clock.now=time;
                if(i){
                    latest=20+time*.00371;
                    for(const node of [grenade,bomb])move(node,latest,30+time*.00412);
                    await settle();
                }else{
                    widget.dataset.radarSample=String(time);player.dataset.radarX=20+time*.0001;
                    await settle();tick(time);
                    const [x,y]=read(grenade),[bx,by]=read(bomb);
                    const elapsed=Math.max(0,Math.min(12000/hz,time-1000/hz));
                    maxError=Math.max(maxError,Math.abs(x-20-elapsed*.00371),Math.abs(y-30-elapsed*.00412),
                        Math.abs(bx-x),Math.abs(by-y),Math.abs(read(smoke)[0]-40.12345));
                    if(x>latest+.0001||x<last-.0001)throw Error('object overshoot or reverse motion');
                    last=x;
                }
            }
            tick(clock.now+200);
            results.push({hz,refresh,maxError,pending:clock.frames.size});
        }
        clock.now+=200;widget.innerHTML=svg;await settle();
        const [grenade,bomb]=widget.querySelectorAll('g');
        clock.now+=30;move(grenade,60,30);move(bomb,40,30);await settle();
        tick(clock.now+10);const first=read(grenade)[0];
        move(grenade,50,30);bomb.remove();await settle();tick(clock.now);
        const bounce=read(grenade)[0];tick(clock.now+5);const returning=read(grenade)[0];
        clock.now+=200;move(grenade,80,30);await settle();const gap=read(grenade)[0];
        clock.now+=16;move(grenade,85,30);await settle();
        const moving=clock.frames.size;grenade.remove();await settle();
        return {results,first,bounce,returning,gap,moving,pending:clock.frames.size};
    },marker());
    assert(objects.results.every(r=>r.maxError<.0001&&r.pending===0),'SVG flight cadence and endpoints: '+JSON.stringify(objects));
    assert(Math.abs(objects.first-100/3)<.0001&&Math.abs(objects.bounce-60)<.0001&&Math.abs(objects.returning-55)<.0001,
        'early ricochet passes through the confirmed contact point');
    assert(Math.abs(objects.gap-80)<.0001&&objects.moving===1&&objects.pending===0,'object gaps cut and removal cancels the last frame');
    report.objects=objects;
    // Missing samples and keyed discontinuities must snap instead of replaying old
    // trajectories. A removed radar must release its frame callbacks.
    const cuts=await page.evaluate(async html=>{
        const clock=window.radarClock,widget=document.querySelector('.radar-widget');
        const settle=async()=>{await Promise.resolve();await Promise.resolve();};
        const position=()=>new DOMMatrix(getComputedStyle(widget.querySelector('.radar-player')).transform).m41/widget.getBoundingClientRect().width*100;
        clock.now+=200;widget.innerHTML=html;widget.dataset.radarSample='new';await settle();const created=position();
        const root=widget.querySelector('.radar-player');clock.now+=16;root.dataset.radarX='81';widget.dataset.radarSample='moving';await settle();
        const interpolating=clock.frames.size>0;
        widget.innerHTML=html.replace('data-radar-x="80"','data-radar-x="10"');widget.dataset.radarSample='respawn';await settle();const replacement=position();
        clock.now+=200;widget.querySelector('.radar-player').dataset.radarX='40';widget.dataset.radarSample='after-gap';await settle();const afterGap=position();
        clock.now+=16;widget.querySelector('.radar-player').dataset.radarX='41';widget.dataset.radarSample='before-remove';await settle();widget.remove();await settle();
        return {created,interpolating,replacement,afterGap,pending:clock.frames.size};
    },marker(80,10));
    assert(Math.abs(cuts.created-80)<.0002&&Math.abs(cuts.replacement-10)<.0002&&Math.abs(cuts.afterGap-40)<.0002&&cuts.interpolating&&cuts.pending===0,'new marker, respawn, delivery gap and disposal cut old motion immediately: '+JSON.stringify(cuts));
    await page.emulateMedia({reducedMotion:'reduce'});
    await page.evaluate(html=>{document.body.innerHTML=`<section class="radar-widget" data-radar-sample="reduced">${html}</section>`;},marker());
    await page.waitForFunction(()=>document.querySelector('.radar-player')?.style.visibility==='visible',{},{polling:10});
    await page.evaluate(async()=>{await Promise.resolve();await Promise.resolve();const root=document.querySelector('.radar-player');root.dataset.radarX='60';document.querySelector('.radar-widget').dataset.radarSample='reduced-update';});
    assert(await page.evaluate(()=>{const widget=document.querySelector('.radar-widget'),m=new DOMMatrix(getComputedStyle(widget.querySelector('.radar-player')).transform);return Math.abs(m.m41/widget.getBoundingClientRect().width*100-60)<.0002&&window.radarClock.frames.size===0;}),'reduced motion applies targets immediately without a frame loop');
    await page.evaluate(()=>{const widget=document.querySelector('.radar-widget');widget.style.width='691.2px';widget.style.height='500px';widget.style.transform='scale(.75)';widget.style.transformOrigin='top left';});
    await page.waitForFunction(()=>{const widget=document.querySelector('.radar-widget'),s=getComputedStyle(widget),m=new DOMMatrix(getComputedStyle(widget.querySelector('.radar-player')).transform);return Math.abs(m.m41/parseFloat(s.width)*100-60)<.0002&&Math.abs(m.m42/parseFloat(s.height)*100-20)<.0002;},{},{polling:10});
    assert(await page.evaluate(()=>{const widget=document.querySelector('.radar-widget'),r=widget.getBoundingClientRect(),p=widget.querySelector('.radar-player').getBoundingClientRect();return Math.abs(p.x-r.x-r.width*.6)<.03&&Math.abs(p.y-r.y-r.height*.2)<.03;}),'ancestor scaling retains the correct screen point within DOM rectangle precision');
    assert.equal(await page.evaluate(()=>window.radarClock.frames.size),0,'resize and an ancestor scale preserve normalized coordinates without an idle frame loop');
    // Let the browser deliver the media change (including the controller reset)
    // before advancing the synthetic display clock for the next scenario.
    await page.evaluate(()=>{
        matchMedia('(prefers-reduced-motion: reduce)').addEventListener('change',event=>{
            window.motionRestored=!event.matches;
        },{once:true});
    });
    await page.emulateMedia({reducedMotion:'no-preference'});
    await page.waitForFunction(()=>window.motionRestored,{},{polling:10});
    const visibility=await page.evaluate(async()=>{
        const clock=window.radarClock,widget=document.querySelector('.radar-widget'),root=widget.querySelector('.radar-player');
        const settle=async()=>{await Promise.resolve();await Promise.resolve();};
        clock.now+=16;root.dataset.radarX='65';widget.dataset.radarSample='visibility-move';await settle();const moving=clock.frames.size>0;
        let hidden=true;Object.defineProperty(document,'hidden',{get:()=>hidden,configurable:true});
        document.dispatchEvent(new Event('visibilitychange'));root.dataset.radarX='70';widget.dataset.radarSample='hidden-update';await settle();
        hidden=false;document.dispatchEvent(new Event('visibilitychange'));
        const r=widget.getBoundingClientRect(),p=root.getBoundingClientRect();delete document.hidden;
        return {moving,pending:clock.frames.size,x:(p.x-r.x)/r.width*100};
    });
    assert(visibility.moving&&visibility.pending===0&&Math.abs(visibility.x-70)<.005,'hidden/resumed outputs discard old motion and display the latest supplied point: '+JSON.stringify(visibility));
    await context.close();assert.deepEqual(errors,[]);
    await writeFile(path.join(out,'result.json'),JSON.stringify({...report,passed:true},null,2));
    console.log('PASS player rasterization, SVG utility and C4, 20–100 Hz input, 30–240 Hz display, ricochets, cuts, idle cleanup and reduced motion: '+out);
}finally{await browser.close();}
