s=open('gear.py').read()
def r(a,b,n=1):
    global s; assert s.count(a)==n,(a,s.count(a)); s=s.replace(a,b)
a=s.index('    def strap('); b=s.index("if W=='pilot':\n    for s in(1,-1):  ")
s=s[:a]+'''    def strap(x,w,off,id,z0,k=18):
        """from the vest's front edge up over the shoulder to its back edge"""
        rows=[]; O=lambda e:Vector((x+e*w/2,-.03,.0))
        def hit(e,a): h=T.ray_cast(O(e),Vector((0,C(a),S(a)))); return h[3] if h[0] else .08
        f=[math.atan2(z0,.075),math.pi-math.atan2(z0,.075)]; an=[f[0]+(f[1]-f[0])*i/k for i in range(k+1)]
        rad=[min(.098,max(hit(-1,q),hit(1,q))) for q in an]
        for _ in range(3): rad=[rad[0]]+[(p+2*q+t)/4 for p,q,t in zip(rad,rad[1:],rad[2:])]+[rad[-1]]
        for i,q in enumerate(an): rows.append([O(e)+Vector((0,C(q),S(q)))*(rad[i]+off+j) for e,j in((-1,0),(1,0),(1,-.009),(-1,-.009))])
        loft(G,rows,id,cap0=True,cap1=True,sharp=50)
    for s in(1,-1): strap(s*.062,.040,.015,base,.022)
'''+s[b:]
r("((36,.044),(34,.03),(33,.01),(33,-.01),(34,-.03))],.017,'roll',10)","((40,.050),(36,.034),(33,.012),(32,-.012),(33,-.034))],.019,'roll',10)")
r('HX,HF,HB,Z0,Z1=.184,.166,.176,.43,.655','HX,HF,HB,Z0,Z1=.178,.162,.172,.415,.628')
r('zv=[.395,.42,.45,.48,.505,.52]','zv=[.392,.412,.434,.456,.474,.486]'); r("(0,.146,.478),(0,.176,.482)","(0,.140,.450),(0,.168,.452)")
r('CX,CF,CB,Z0,Z1=.162,.146,.160,.515,.615','CX,CF,CB,Z0,Z1=.160,.146,.160,.50,.596'); r('(0,YC,.612),(0,YC,.621)','(0,YC,.593),(0,YC,.602)'); r('AB=[R(-52+104*i/16) for i in range(17)]','AB=[R(-60+120*i/20) for i in range(21)]'); r('C(a*1.62)','C(a*1.49)')
r('.36+.283*S(R(a))','.36+.252*S(R(a))'); r('(z-.36)*.972','(z-.36)*.965',2)
r("lambda f:'stripe' if abs(f.calc_center_median().x)<.026 and f.calc_center_median().z>.42 else 'shell'","'shell'")
open('gear.py','w').write(s)
s=open('paint.py').read()
r("p.c*=(1+k*","p.c*=(1+k*.4*")
r("ok=(np.abs(h)<.03)&((p.n@n)>.25)&p.valid\n","ok=(np.abs(h)<.03)&((p.n@n)>.25)&p.valid; p.line[ok&(q<r*1.1)]=0\n")
r("up=np.array((0,0,1),np.float32);","up=np.array((0,1,0) if abs(n[2])>.9 else (0,0,1),np.float32);")
r("t=np.arctan2(a,b); q=np.hypot(a,b-.12); p.fill(ok&(q<.40*(.62+.38*np.cos(5*t))),GOLD)","t=np.arctan2(a,b-.16); q=np.hypot(a,b-.16); f=np.abs((t/(2*np.pi/5)+.5)%1-.5)*2*np.pi/5; R0,R1=.52,.21; p.fill(ok&(q*(R0*np.sin(f)+0)<1)&(q*np.sin(np.pi/5-f)*R1+q*np.sin(f)*R0<R0*R1*np.sin(np.pi/5)),GOLD)")
a=s.index("    p.fill(p.is_('stripe')"); b=s.index("    for s in(1,-1): patch(p,(s*.17,-.08,.40)")
s=s[:a]+"    top=sh&(np.einsum('ijk,ijk->ij',p.n,p.p-np.array((0,-.02,.38)))>0)&(p.z>.385); p.fill(top&(np.abs(p.x)<.026),(44,56,86),.3); p.fill(top&(np.abs(np.abs(p.x)-.030)<.0045),GOLD,.3)\n"+s[b:]
s=s.replace("'stripe':((112,118,110),.3,.4),","")
open('paint.py','w').write(s)
s=open('pv.py').read(); r("    for p,ob in o.items():\n        q=p.lower();","    for p,ob in o.items():\n        q=p.lower(); ob.hide_render=any(k in q for k in('jetpack','chute','cargo','backpack','storage'));"); open('pv.py','w').write(s)
