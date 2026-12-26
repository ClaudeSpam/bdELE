"""Draws the editor pictures (planned look, not a game screenshot) round the real shapes and the real calculated numbers."""
import json,subprocess,sys,os,concurrent.futures as cf
H='D:/KSP_Dev/procmissile'; J=lambda n:json.load(open(f'{H}/Preview/mesh/{n}.json')); ORDER=['Wasp','Pike','Lancer','Brick','Longbow','Heron','Shade','Flash','AnvilDrop']
def letter(uv,t): # painted lettering: its cut-out cannot be drawn as flat shapes
    u=sum(uv[2*i] for i in t)/3; v=sum(uv[2*i+1] for i in t)/3; return .13<v<.25 or (.255<v<.495 and u>.5)
def side(d,w,h,plan=False,cols=None,pad=4):
    """True outline from the mesh, nose left."""
    v=d['v']; a=1 if not plan else 0; zs=[p[2] for p in v]; ys=[p[a] for p in v]; z0,z1,y0,y1=min(zs),max(zs),min(ys),max(ys); k=min((w-2*pad)/(z1-z0),(h-2*pad)/(y1-y0)); X=lambda z:w/2-(z-(z0+z1)/2)*k; Y=lambda y:h/2-(y-(y0+y1)/2)*k; out=[]
    order=sorted(((max(v[t[i+j]][0 if not plan else 1] for j in range(3)),s,t[i:i+3]) for s,t in enumerate(d['tri']) for i in range(0,len(t),3) if not letter(d['uv'],t[i:i+3])),key=lambda q:q[0])
    cx=lambda c:'#%02x%02x%02x'%tuple(int(q*255) for q in c); lay=[]
    for _,s,t in order:
        p=' '.join(f'{X(v[i][2]):.1f},{Y(v[i][a]):.1f}' for i in t); c=cols or cx(d['colours'][s]); lay.append(f'<polygon points="{p}" fill="{c}" stroke="{c}" stroke-width=".5"/>')
    return ''.join(lay),X,Y
CSS='''*{box-sizing:border-box;margin:0}body{width:1920px;height:1080px;font:15px/1.3 "Segoe UI",sans-serif;color:#dfe3e6;overflow:hidden;position:relative;background:#30353a}
.win{position:absolute;background:#2b3035;border:1px solid #11161a;border-radius:7px;box-shadow:0 0 0 1px #59626a inset,0 14px 40px #0008}.hd{height:42px;padding:0 14px;display:flex;align-items:center;gap:10px;background:#3a4147;border-radius:7px 7px 0 0;border-bottom:1px solid #171c20;margin:1px}.hd b{font-size:17px;color:#fff}.hd span{color:#a9b2b9}.sp{flex:1}
.b{display:inline-flex;align-items:center;justify-content:center;height:30px;padding:0 13px;background:#4a535b;border:1px solid #171c20;border-radius:4px;box-shadow:0 1px 0 #6d777f inset;color:#eef1f3;white-space:nowrap}.on{background:#b9d532;color:#1c2208;box-shadow:0 1px 0 #dcf06a inset;font-weight:600}.go{background:#e08a2e;color:#1e1204;font-weight:600;box-shadow:0 1px 0 #f6b269 inset}
.pad{padding:14px}.row{display:flex;align-items:center;gap:10px;height:35px}.row label{width:118px;color:#c3cad0}.row .val{width:78px;text-align:right;background:#1b2024;border:1px solid #11161a;border-radius:3px;padding:3px 8px;color:#fff;font-variant-numeric:tabular-nums}.sl{flex:1;height:6px;background:#171c20;border-radius:3px;position:relative}.sl i{position:absolute;left:0;top:0;bottom:0;background:#b9d532;border-radius:3px}.sl u{position:absolute;top:-6px;width:12px;height:18px;margin-left:-6px;background:#d9dee2;border-radius:3px;border:1px solid #14191c}
h4{font-size:14px;color:#fff;font-weight:600;margin:12px 0 4px}.dim{color:#9aa4ab}.tabs{display:flex;gap:4px;margin:12px 0 6px}.tabs .b{flex:1;padding:0 4px}'''
def slider(n,f,v): return f'<div class=row><label>{n}</label><div class=sl><i style="width:{f*100:.0f}%"></i><u style="left:{f*100:.0f}%"></u></div><div class=val>{v}</div></div>'
def editor():
    d=J('Shade'); q=d['phys']; pts=json.load(open(H+'/shots/editor_pts.json')); w,h=528,120; g,X,Y=side(d,w,h,cols='#77838c'); zs=[0,d['motor'],d['motor']+d['warhead'],d['motor']+d['warhead']+d['seeker'],d['length']]; nm=['Motor and fuel','Warhead','Seeker','Nose']; cl=['#8fa3b0','#d9772b','#5fa8c9','#6b747b']
    clip=''.join(f'<clipPath id=c{i}><rect x="{X(zs[i+1]):.1f}" y=0 width="{X(zs[i])-X(zs[i+1])+(9 if i==0 else 0):.1f}" height={h} /></clipPath>' for i in range(4))
    body=''.join(f'<g clip-path="url(#c{i})">{side(d,w,h,cols=cl[i])[0]}</g>' for i in range(4)); lines=''.join(f'<line x1="{X(z):.1f}" x2="{X(z):.1f}" y1=6 y2={h-4} stroke="#fff" stroke-width=1.5 /><rect x="{X(z)-5:.1f}" y={h/2-11} width=10 height=22 rx=3 fill="#fff" stroke="#14191c"/>' for z in zs[1:4])
    lab=''.join(f'<div style="position:absolute;left:{X(zs[i+1]):.0f}px;width:{X(zs[i])-X(zs[i+1]):.0f}px;text-align:center"><div style="color:{["#b7c6d0","#f0a05e","#8dcbe6","#a9b2b9"][i]}">{nm[i]}</div><div class=dim>{zs[i+1]-zs[i]:.2f} m</div></div>' for i in range(4))
    com,col=q['com'],q['col']; bal=f'<svg width=300 height=74 style="display:block;margin:2px auto">{side(d,300,56,cols="#59646c")[0]}'; _,x2,y2=side(d,300,56); bal+=f'<line x1="{x2(com):.0f}" x2="{x2(com):.0f}" y1=8 y2=52 stroke="#ffd23f" stroke-width=3 /><line x1="{x2(col):.0f}" x2="{x2(col):.0f}" y1=8 y2=52 stroke="#56b6e8" stroke-width=3 /><text x="{x2(com)-4:.0f}" y=69 text-anchor=end fill="#ffd23f" font-size=13>weight</text><text x="{x2(col)+4:.0f}" y=69 fill="#56b6e8" font-size=13>lift</text></svg>'
    use=[p for p in pts if p['t']!=.44]; path='M'+' L'.join(f"{p['mid'][0]:.0f} {p['mid'][1]:.0f}" for p in pts); ov=f'<path d="{path}" stroke="#b9d532" stroke-width=2 stroke-dasharray="7 6" fill=none opacity=.8 />'
    for p in use:
        sel=p['t']==.7; m=p['mid']
        if sel:
            for e,(dx,dy) in(('top',(0,-34)),('bottom',(0,34)),('side',(38,14))):
                a=p[e]; ov+=f'<line x1="{m[0]:.0f}" y1="{m[1]:.0f}" x2="{a[0]+dx:.0f}" y2="{a[1]+dy:.0f}" stroke="#fff" stroke-width=2.5 /><circle cx="{a[0]+dx:.0f}" cy="{a[1]+dy:.0f}" r=10 fill="{"#b9d532" if e!="side" else "#e08a2e"}" stroke="#14191c" stroke-width=2 />'
        ov+=f'<circle cx="{m[0]:.0f}" cy="{m[1]:.0f}" r="{12 if sel else 9}" fill="{"#fff" if sel else "#b9d532"}" stroke="#14191c" stroke-width=2.5 />'
    s=next(p for p in pts if p['t']==.7); a=next(p for p in pts if p['t']==.44)['mid']; ov+=f'<circle cx="{a[0]:.0f}" cy="{a[1]:.0f}" r=11 fill="#2b3035" stroke="#b9d532" stroke-width=2 /><path d="M{a[0]-5:.0f} {a[1]:.0f}h10M{a[0]:.0f} {a[1]-5:.0f}v10" stroke="#b9d532" stroke-width=2.5 />'
    st=lambda n,v:f'<div style="display:flex;justify-content:space-between;height:27px"><span class=dim>{n}</span><b style="color:#fff;font-weight:600">{v}</b></div>'
    return f'''<style>{CSS}</style><img src="file:///{H}/shots/editor_bg.png" style="position:absolute;left:0;top:0"><svg width=1920 height=1080 style="position:absolute;left:0;top:0">{ov}</svg>
<div style="position:absolute;left:{s['top'][0]-36:.0f}px;top:{s['top'][1]-78:.0f}px;background:#1b2024e8;padding:4px 10px;border-radius:4px">Height 0.44 m</div>
<div class=win style="left:26px;top:60px;width:560px;height:715px"><div class=hd><b>Missile Foundry</b><span>Shade</span><div class=sp></div><div class=b>Undo</div><div class=b>Designs</div></div><div class=pad>
<div style="background:#1b2024;border-radius:5px;padding:4px 1px 48px;position:relative"><svg width={w} height={h}><defs>{clip}</defs>{body}{lines}</svg><div style="position:absolute;left:1px;right:0;top:124px;font-size:13px">{lab}</div></div>
<div class=tabs><div class="b on">Body</div><div class=b>Nose</div><div class=b>Fins</div><div class=b>Motor</div><div class=b>Warhead</div><div class=b>Seeker</div><div class=b>Paint</div></div>
<h4>Whole body</h4>{slider('Length',.55,'4.45 m')}{slider('Diameter',.52,'0.56 m')}
<h4 style="display:flex;align-items:center;margin-top:16px">Shape point 3 of 4<span class=sp></span><span class=b style="margin-right:6px">Add point</span><span class=b>Remove</span></h4>{slider('Position',.70,'70 %')}{slider('Width',.54,'0.76 m')}{slider('Height',.31,'0.44 m')}{slider('Up / down',.5,'0.00 m')}{slider('Square corners',.62,'62 %')}{slider('Wider at bottom',.61,'22 %')}
<div style="display:flex;gap:8px;margin-top:16px"><div class="b on">Left and right match</div><div class=b>Copy to all points</div><div class=b>Make round</div></div></div></div>
<div class=win style="right:26px;top:60px;width:340px;height:272px"><div class=hd><b>How it will fly</b></div><div class=pad style="padding-top:8px">{st('Weight',f"{q['mass']/1000:.2f} t")}{st('Cruise speed',f"{q['speed']:.0f} m/s")}{st('Range, estimated',f"{q['range']/1000:.0f} km")}{st('Explosive',f"{q['warhead']:.0f} kg")}{bal}<div style="color:#b9d532;text-align:center">Stable: flies nose first</div></div></div>
<div class=win style="right:26px;bottom:44px;width:470px;padding:12px;display:flex;gap:10px;align-items:center"><span class=dim style="flex:1">BDArmory cruise guidance, GPS</span><div class=b>Done</div><div class="b go">Save as...</div></div>'''
def menus():
    cards=''; R=dict(Wasp='Heat seeking, close air',Pike='Radar, medium air',Lancer='Radar, long air (ramjet)',Brick='Laser, ground',Longbow='Radar, launched from ground',Heron='GPS cruise, ground',Shade='GPS cruise, low and flat',Flash='Very fast, ground',AnvilDrop='Guided bomb, no motor')
    for n in ORDER:
        d=J(n); q=d['phys']; g=side(d,330,92,pad=6)[0]; r=f"{q['range']/1000:.0f} km" if q['range'] else 'glides'; sel=n=='Flash'
        cards+=f'<div style="background:#1b2024;border-radius:5px;padding:8px 10px;border:2px solid {"#b9d532" if sel else "#1b2024"}"><svg width=330 height=92>{g}</svg><div style="display:flex;justify-content:space-between"><b style="color:#fff;font-size:16px">{n.replace("AnvilDrop","Anvil Drop")}</b><span class=dim>{q["mass"]:.0f} kg, {r}</span></div><div class=dim>{R[n]}</div></div>'
    ch=lambda t,s,on:f'<div style="display:flex;gap:12px;padding:12px;background:{"#3c4526" if on else "#1b2024"};border:2px solid {"#b9d532" if on else "#1b2024"};border-radius:5px;margin-top:8px"><div style="width:18px;height:18px;border-radius:9px;border:2px solid {"#b9d532" if on else "#77838c"};background:{"radial-gradient(#b9d532 45%,transparent 50%)" if on else "none"};margin-top:2px;flex:none"></div><div><b style="color:#fff">{t}</b><div class=dim>{s}</div></div></div>'
    d=J('Flash')
    return f'''<style>{CSS}</style><div style="position:absolute;inset:0;background:linear-gradient(#49525a,#2c3237)"></div>
<div class=win style="left:40px;top:60px;width:1160px;height:634px"><div class=hd><b>Designs</b><div class=sp></div><div class="b on">Ready made</div><div class=b>My designs</div></div><div class=pad style="display:grid;grid-template-columns:repeat(3,1fr);gap:12px">{cards}</div><div style="position:absolute;right:16px;bottom:16px;display:flex;gap:8px"><div class=b>Cancel</div><div class="b go">Use this one</div></div></div>
<div class=win style="left:1250px;top:60px;width:630px;height:634px"><div class=hd><b>Save as</b></div><div class=pad><svg width=600 height=112>{side(d,600,112,pad=8)[0]}</svg>
<div class=row style="margin-top:4px"><label>Name</label><div class=val style="flex:1;text-align:left;padding:6px 10px">Flash Mk2</div></div>
<h4>How do you want to keep it?</h4>{ch('Its own part','One solid part in the VAB and SPH parts list. Shape is locked.',True)}{ch('A design to edit later','Stays in My designs and opens in this editor again.',False)}{ch('Both','A finished part, plus a copy you can keep changing.',False)}
<h4 style="margin-top:18px">Where should the part go in BDArmory?</h4><div style="display:flex;gap:8px;margin-top:8px"><div class="b on" style="flex:1">Missiles</div><div class=b style="flex:1">Bombs</div><div class=b style="flex:1">Torpedoes</div></div></div>
<div style="position:absolute;right:16px;bottom:16px;display:flex;gap:8px"><div class=b>Cancel</div><div class="b go">Save</div></div></div>'''
def go(a):
    n,f,h=a; open(f'{H}/Preview/{n}.html','w',encoding='utf8').write('<!doctype html><meta charset=utf8>'+f()); out=f'{H}/shots/{n}.png'
    subprocess.run(['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe','--headless=new','--disable-gpu','--hide-scrollbars','--no-first-run','--allow-file-access-from-files',f'--user-data-dir={os.environ["TEMP"]}/mf_{n}',f'--window-size=2000,{h+140}',f'--screenshot={out}',f'file:///{H}/Preview/{n}.html'],timeout=50,capture_output=True); from PIL import Image; im=Image.open(out).convert('RGB').crop((0,0,1920,h)); im.load(); im.save(out); return n,os.path.getsize(out)
with cf.ThreadPoolExecutor(2) as ex: print(list(ex.map(go,[('ui_editor',editor,1080),('ui_menus',menus,750)])))
