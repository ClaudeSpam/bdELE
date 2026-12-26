import os; exec(open(os.path.dirname(os.path.abspath(__file__))+'/common.py').read())
# armoured 4x4 scout, four seats, sight mast at the back. 2.25 wide, 2.1 high without mast: fits the Atlas hold (2.7)
AX=(1.42,-1.42); WR=.50
h=solid([(2.18,.86),(2.05,.62),(1.95,.55),(-2.05,.55),(-2.22,.70),(-2.24,1.36),(-1.95,1.98),(-1.80,2.04),(.35,2.04),(.52,2.00),(1.02,1.36),(2.10,1.18)],[(-.62,.3),(.62,.3),(1.06,.88),(1.06,1.30),(.80,2.3),(-.80,2.3),(-1.06,1.30),(-1.06,.88)],.025); print(edges(h))
for y in AX: boo(h,prism([(y+WR*1.24*math.cos(a),WR+.03+WR*1.24*math.sin(a)) for a in[2*math.pi*k/12+math.pi/12 for k in range(12)]],'x',.62,1.4,bev=0),id='dark'); boo(h,prism([(y+WR*1.24*math.cos(a),WR+.03+WR*1.24*math.sin(a)) for a in[2*math.pi*k/12+math.pi/12 for k in range(12)]],'x',-1.4,-.62,bev=0),id='dark')
print(edges(h)); smooth(h,30)
xs=lambda z:1.06-(z-1.30)*.26 if z>1.3 else 1.06
def pane(y0,y1,y2,y3,z0,z1,s,id,o):
    """glass or plate on the leaning side wall"""
    p=[(s*(xs(z)+o),y,z) for y,z in((y0,z0),(y1,z0),(y2,z1),(y3,z1))]; q=[(s*(xs(z)-.03),y,z) for _,y,z in p]; bm=bmesh.new(); A=[bm.verts.new(c) for c in p]; B=[bm.verts.new(c) for c in q]; bm.faces.new(A); bm.faces.new(B); [bm.faces.new((A[i],A[(i+1)%4],B[(i+1)%4],B[i])) for i in range(4)]; obj(bm,'pane',id,25,.008)
def side(s):
    for y in AX:
        BAKE or wheel((s*.92,y,WR),WR,.34); [box((s*1.09,y+(WR*1.30)*math.cos(a),WR+.03+(WR*1.30)*math.sin(a)),(.16,.37,.04),'low',.01,(math.degrees(a)+90,0,0)) for a in[math.radians(q) for q in(30,60,90,120,150)]]
    pane(.74,-.02,.02,.44,.80,1.93,s,'plate',.022); pane(-.08,-.80,-.80,-.06,.80,1.93,s,'plate',.022)
    pane(.66,.06,.08,.40,1.44,1.86,s,'low',.034); pane(-.16,-.72,-.72,-.15,1.44,1.86,s,'low',.034); pane(.60,.11,.12,.375,1.48,1.82,s,'glass',.040); pane(-.21,-.67,-.67,-.20,1.48,1.82,s,'glass',.040)
    [box((s*1.10,y,1.16),(.03,.17,.045),'dark',.008) for y in(.10,-.70)]; box((s*1.08,-.02,.62),(.20,1.55,.05),'low',.015); [box((s*1.08,y,.72),(.05,.05,.22),'low',.01) for y in(.6,-.6)]
    lamp(s*.72,2.10,1.02,guard=True); hook(s*.42,2.14,.70); lamp(s*.80,-2.25,1.20,True); cyl((s*1.0,.78,1.38),(s*1.22,.86,1.52),.014,'dark',8); box((s*1.22,.87,1.62),(.05,.13,.26),'dark',.02); smoke(s*.70,.10,2.05,s,3)
both(side)
wn=math.degrees(math.atan2(.64,.50)); both(lambda s:(box((s*.42,.785,1.70),(.70,.62,.05),'low',.02,(-52,0,0)),box((s*.42,.798,1.71),(.60,.52,.05),'glass',.01,(-52,0,0))))
box((0,1.62,1.30),(1.25,.85,.05),'plate',.015,(-9.5,0,0)); grille((.0,1.62,1.325),.9,.5,7); box((0,2.12,1.00),(.86,.10,.26),'dark',.02); many([((-.36+.09*k,2.175,1.00),(.03,.03,.24),None) for k in range(9)],'low'); prism([(2.12,.52),(2.34,.60),(2.34,.80),(2.12,.84)],'x',-.98,.98,'bump','low',.03); cyl((-.22,2.36,.70),(.22,2.36,.70),.06,'metal',16)
mg(0,-.10,2.03); hatch(.0,-.78,2.03,.25,scopes=0)
# mast with sight and small radar, telescoped up
at('mast'); cyl((-.42,-1.62,1.7),(-.42,-1.62,2.9),.075,'low',18); at('mastHead'); cyl((-.42,-1.62,2.8),(-.42,-1.62,3.5),.055,'metal',18); at('Hull'); box((-.42,-1.62,2.05),(.34,.34,.10),'low',.03); at('mastHead'); ball(-.42,-1.62,3.48,0,1.15); box((-.42,-1.62,3.99),(.52,.10,.24),'plate',.03); box((-.42,-1.56,3.99),(.46,.02,.18),'dark',.005); at('Hull')
box((.34,-1.55,2.12),(.72,.70,.16),'seat',.07); basket((.34,-1.55,2.14),(.86,.82,.24)); aerial(.74,-1.98,1.95,1.7)
o=(0.28,-2.42,1.22); cyl((.28,-2.24,1.22),(.28,-2.50,1.22),.40,'rubber',36,bev=.05); cyl((.28,-2.50,1.22),(.28,-2.53,1.22),.24,'low',24); cyl((.28,-2.53,1.22),(.28,-2.56,1.22),.07,'metal',12); [box((-.45,-2.34,.98+.0),(.30,.18,.42),'seat',.03)]
cyl((0,1.8,.55),(0,-1.8,.55),.04,'metal',10); both(lambda s:[cyl((0,y,WR),(s*.8,y,WR),.06,'low',12) for y in AX]); [cyl((0,y-.12,WR),(0,y+.12,WR),.15,'low',16) for y in AX]
box((-.10,-2.235,1.12),(1.10,.05,.86),'plate',.02) if 0 else None
both(lambda s:[box((s*.60,-2.25,z),(.14,.06,.07),'dark',.012) for z in(.92,1.26)]) if 0 else None
prism([(-2.262,.78),(-2.285,.78),(-2.285,1.34),(-2.262,1.34)],'x',-.66,.62,'rdoor','plate',.01); prism([(-2.235,1.40),(-2.215+.0,1.40),(-1.975,1.92),(-1.998,1.93)],'x',-.60,.60,'rdoorU','plate',.01); [box((-.70,-2.27,z),(.10,.07,.08),'dark',.012) for z in(.92,1.24)]
if BAKE: at('road'); wheel((.001,0,0),WR,.34); at('Hull')
kerbal(1.9,.9); kerbal(1.9,-.8)
done('scout',[((6.2,6.8,3.0),(0,0,1.85),38),((-5.4,-7.0,3.5),(0,-.2,1.85),38),((11,0,2.0),(0,0,2.0),42)],'4.7 x 2.3 x 2.1 m')
