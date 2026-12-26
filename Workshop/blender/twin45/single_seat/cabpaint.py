import sys,json; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender']; from paintkit import *; pl=sys.argv[1]; H=f'D:/KSP_Dev/blender/{pl}/'; J=json.load(open(H+'cockpit.json')); TW=pl=='twin45'
B=dict(tub=((98,106,112),.12,.3),dash=((42,44,48),.10,.3),panel=((62,66,70),.15,.4)) if TW else dict(tub=((92,122,122),.12,.35),dash=((46,54,56),.10,.35),panel=((40,43,46),.15,.4))
PAL=dict(**B,floor=((50,52,55),.15,.5),frame=((34,35,38),.12,.25),deck=((24,24,26),.04,.05),seat=((64,70,52),.06,.10),shell=((74,78,82),.25,.5),belt=((150,140,104),.08,.2),hazard=((222,176,44),.18,.4),metal=((158,161,165),.55,.4),metal2=((84,88,92),.4,.45),steel=((150,153,158),.5,.35),orange=((206,96,38),.2,.35),red=((176,40,30),.2,.3),black=((26,27,29),.2,.3),key=((54,58,62),.2,.4),cream=((220,214,196),.1,.1),rubber=((32,33,35),.1,.15),button=((52,55,59),.25,.35),dial=((12,14,16),.8,0),lamp=((252,246,226),.4,0),lampA=((232,150,30),.4,0),lampG=((70,190,90),.4,0),dark=((30,31,33),.2,.1),hudglass=((74,104,96),.95,0),cut=((40,40,42),.1,0))
P=Paint(H+'cockpit_maps.npz',PAL); x,y,z=P.x,P.y,P.z; I=(230,226,208); st=P.is_('seat'); P.c[st]*=(1+P.noise(70,4)*.4)[st][:,None]; fl=P.is_('floor'); P.line=np.maximum(P.line,(fl&(((x+y)*11%1<.12)^((x-y)*11%1<.12))).astype(np.float32)*.5); hz=P.is_('hazard'); P.fill(hz&(((x+y+z)*26%1)<.5),(30,30,32))
N=dict(engine='ENGINE',gear='GEAR',brake='BRAKE',light='LIGHT',sas='SAS',auto='PILOT',guard='MASTER ARM',radar='RADAR',flaps='FLAPS',fuel='REFUEL',exit='CLIMB OUT'); pn=P.is_('panel')
for k,(c,u,v) in J['lab'].items(): P.text(N[k],c,u,v,min(.0115,.062/len(N[k])),I,pn,glow=.7)
tb=P.is_('tub'); sy,sz=J['seat'][1:]; [P.seam(1,sy+q,tb,.003) for q in(-.8,-.4,0,.4,.8)]; P.seam(2,sz+.30,tb,.003)
d=P.is_('dial'); n,u,v=[np.array(J[k]) for k in 'nuv']; p=P.p
for c,r,k in J['gauge']:
    e=p-np.array(c,np.float32); a=e@u; b=e@v; h=np.hypot(a,b); near=d&(h<r*1.02)&(np.abs(e@n)<.03); t=np.arctan2(b,a)
    if k==0:                                  # horizon ball
        P.fill(near,(58,104,150)); P.fill(near&(b<a*.08),(110,74,44)); P.fill(near&(np.abs(b-a*.08)<r*.03),(236,236,226)); P.fill(near&(np.abs(b)<r*.045)&(np.abs(a)>r*.25)&(np.abs(a)<r*.7),(236,170,40)); continue
    P.fill(near&(h>r*.74)&(h<r*.93)&(np.abs(((t/(np.pi/6))%1)-.5)>.40),(232,232,222)); P.fill(near&(h>r*.86)&(h<r*.93)&(np.abs(((t/(np.pi/30))%1)-.5)>.36),(200,200,192)); w=(2.3,.9,-.5,3.6,1.6,.3,2.0,4.1)[k%8]
    P.fill(near&(h<r*.80)&(np.abs(np.sin(t-w))*h<r*.045)&(np.cos(t-w)>-.1),(244,150,46) if k%3 else (238,238,228)); P.fill(near&(h<r*.12),(60,62,64))
    if k%4==2: P.fill(near&(h>r*.80)&(h<r*.93)&(np.abs(t+.6)<.35),(190,44,34))
P.glow[d]=np.maximum(P.glow[d],P.c[d]*.30); P.glow[P.is_('lamp')]=(1,.95,.82); P.glow[P.is_('lampA')]=(.5,.28,.03); P.glow[P.is_('lampG')]=(.08,.42,.14); P.glow=np.maximum(P.glow,P.c*.17*np.clip(P.ao,0,1)[...,None]); P.done(H+'cab',ao=.7,brush=.02); print('CABPAINT ok')
