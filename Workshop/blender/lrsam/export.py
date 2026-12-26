# LRSam.mu: +z is the nose. Booster (with its four folding fins) is one node, so BDArmory can drop it.
import sys,os,math
H=os.path.dirname(os.path.abspath(__file__)); T=H+'/../truck'; src=open(T+'/export.py').read(); src=src[:src.index('# ---------------- truck body')].replace('H=os.path.dirname(os.path.abspath(__file__))',"H=%r"%os.path.abspath(T).replace('\\','/')); exec(src)
L=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.open_mainfile(filepath=L+'/lrsam.blend')
MID=2.85; f=lambda v:(v[0],v[2],v[1]-MID); fin=lambda v:(v[2],v[1],v[0]); FOLD=102
m=begin('LRSam')
def turn(clip,paths,a,b,dur,n=16):
    m.I(2,1); m.S(clip); m.F(*[0]*6); m.I(0,4*len(paths)); g=lambda t:math.radians(a+(b-a)*(lambda u:u*u*(3-2*u))(min(1,max(0,t/dur))))/2
    for p in paths:
        for c,h in(('x',lambda t:0),('y',lambda t:math.sin(g(t))),('z',lambda t:0),('w',lambda t:math.cos(g(t)))):
            m.S(p); m.S('m_LocalRotation.'+c); m.I(0,8,8,n+1)
            for i in range(n+1): t=dur*i/n; d=(h(t+1e-3)-h(t-1e-3))/2e-3; m.F(t,h(t),d,d); m.I(0)
    m.S(clip); m.B(0)
turn('LRSamFins',[f'Booster/hinge{i}/fin{i}' for i in range(4)],FOLD,0,.35)
s=math.radians(FOLD)/2; r2=math.sqrt(.5)
m.node('Terminal'); m.n+=m.mesh(M('Terminal'),f); m.boxc('col_terminal',(0,4.35,0),(.27,2.55,.27),f); m.end()
m.node('Booster'); m.node('boosterSkin'); m.n+=m.mesh(M('Booster'),f); m.end(); m.boxc('col_booster',(0,1.55,0),(.42,3.0,.42),f)
for i in range(4):
    a=math.radians(45+90*i); o=(math.sin(a),math.cos(a),0); m.node(f'hinge{i}',(o[0]*.283,o[1]*.283,.25-MID),look((math.cos(a),-math.sin(a),0),(0,0,1))); m.node(f'fin{i}',(0,0,0),(0,math.sin(s),0,math.cos(s))); m.n+=m.mesh(M('fin'),fin); m.end(); m.end()
m.node('boostExhaust',(0,0,-.10-MID),(-r2,0,0,r2)); m.end(); m.end()
m.node('exhaustTransform',(0,0,2.96-MID),(-r2,0,0,r2)); m.end()
m.I(10,1); m.S('LRSam'); m.S('KSP/Bumped Specular'); m.I(5); m.S('_MainTex'); m.I(4,0); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.35,.35,.36,1); m.S('_Shininess'); m.I(3); m.F(.22)
m.I(12,2); m.S('LRSam.png'); m.I(0); m.S('LRSam_NRM.png'); m.I(1); m.save('LRSam')
