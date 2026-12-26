"""Finished swept-wing fighter: runs the approved grey build, then adds folding gear, cockpit, port, rails. Args: -- quick | bake"""
import sys; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender/strato2']; H='D:/KSP_Dev/blender/swept/'
s=open(H+'build.py').read(); s=s[:s.index('\nbuild()\n')]
a,b=s.index('    # gear\n'),s.index('    # small things that make it real'); s=s[:a]+s[b:]
a=s.index("    boo(k,rings('tub'"); b=s.index('    c0,c1=1.92,4.45'); s=s[:a]+s[b:]
s=s.replace('for x,z in((5.2,2.66),(6.4,2.63))','for x,z in((6.7,2.62),(7.7,2.59))'); GB={'__name__':'grey'}; exec(s,GB)
from common import *
body,chin,build,wte,wle,wth,wzz,tail,curve,top_=[GB[k] for k in('body','chin','build','wte','wle','wth','wzz','tail','curve','top_')]
rb=body(); RB=ringsof(rb); bpy.data.objects.remove(rb); rn=chin(); CV=[v.co.copy() for v in rn.data.vertices]; RN=[CV[i*48:(i+1)*48] for i in range(29)]; bpy.data.objects.remove(rn)
build()
def g_(n,o):
    if n in('Canopy','Canopy frame','Rudder'): return n
    if n[:-2] in('Flap','Aileron','Slat'): return n.replace(' ','')
    if n.startswith('Tailplane'): return 'Stab'+n[-1]
    return 'Noz' if n in('Nozzle petal','Nozzle inner') else 'Body'
conv(g_); skin=next(o for o in OBJ['Body'] if o.name.startswith('Skin')); begin(skin)
glass=OBJ.pop('Canopy')[0]; frames=OBJ.pop('Canopy frame'); canopy(1.92+2.53*.235,4.40,frames,glass)
# ---- moving surfaces: hinge lines run from the body outwards
w=lambda x,y,s:KP((x,s*y,wzz(y)))
for s_,t in((1,'R'),(-1,'L')):
    for n,y0,y1,c0_,c1_ in(('Flap',.95,2.3,.62,.50),('Aileron',2.36,3.7,.48,.32)): HINGE[n+t]=(tuple(w(wte(y0)-c0_+.02,y0,s_)),tuple(w(wte(y1)-c1_+.02,y1,s_)),20)
    HINGE['Slat'+t]=(tuple(w(wle(3.75)+.14,3.75,s_)),tuple(w(wle(1.5)+.25,1.5,s_)),20); HINGE['Stab'+t]=(tuple(KP((10.85,s_*.50,1.92))),tuple(KP((10.85,s_*1.5,1.86))),7)
HINGE['Rudder']=(tuple(KP((10.14,0,2.78))),tuple(KP((11.04,0,4.35))),20)
# ---- main gear: swings aft into the belly; the wheel stands upright beside the middle
P,B,W=(.40,-1.0,-.40),(1.00,-1.30,-1.34),(1.22,-1.35,-1.45); R,wd=.29,.085; J.tyre=(R,wd); Y0,Y1,ZS=-2.70,-.84,-.42; xi,xm,xo=.06,.34,.80

r=[]
import itertools
for px,py,pz,wx,wz,lim in itertools.product((.24,.32,.40),(-.9,-1.0),(-.40,-.30,-.20,-.10),(.14,.17,.20,.23,.26,.30),(-.20,-.12,-.05,.02,.08),(110,135)):
    P=(px,py,pz); L=(V(W)-V(P)).length; y=py-math.sqrt(max(0,L*L-(wx-px)**2-(wz-pz)**2)); b=fold_of(P,W,(wx,y,wz),(.02,.53,-2.88,Y1,-2,.36),lim,True); r.append((round(b[0],3),round(b[1],3),round(b[2],3),P,(wx,round(y,2),wz),lim))
for l in(110,135): print(*sorted([q for q in r if q[5]==l],reverse=True)[:7],sep='\n')
sys.exit()
