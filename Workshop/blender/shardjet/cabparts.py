"""The Shard's own cockpit furniture, used both outside (canopy open) and inside. Wants kit + shape loaded."""
SX,SY,SZ=SEAT
def rail_(y): return C(W[0],C1[0],(4.02-y)/1.17) if y>2.85 else C(C1[0],CB[0],(2.85-y)/1.30)
def sill(y): return C(W[2],C1[2],(4.02-y)/1.17) if y>2.85 else C(C1[2],CB[2],(2.85-y)/1.30)
def chair(g,simple=False):
    """Ejection seat: bucket, two-piece back, winged headrest, belts, rails, yellow-black handle."""
    b=lambda *a,**k:box(g,*a,**k)
    b((SX,SY+.01,SZ-.085),(.40,.38,.07),'shell',.015); b((SX,SY+.03,SZ-.035),(.31,.33,.07),'seat',.025)
    for q in(1,-1): b((SX+q*.195,SY+.0,SZ-.005),(.035,.40,.15),'shell',.012); b((SX+q*.165,SY+.02,SZ+.0),(.03,.30,.05),'seat',.012)
    b((SX,SY-.185,SZ+.18),(.40,.05,.52),'shell',.015,rot=('X',9)); b((SX,SY-.150,SZ+.10),(.29,.05,.22),'seat',.022,rot=('X',9)); b((SX,SY-.183,SZ+.32),(.27,.05,.18),'seat',.022,rot=('X',9))
    b((SX,SY-.235,SZ+.535),(.24,.09,.20),'shell',.02); b((SX,SY-.185,SZ+.535),(.17,.03,.14),'seat',.012); [b((SX+q*.135,SY-.20,SZ+.535),(.03,.13,.17),'shell',.01,rot=('Z',q*12)) for q in(1,-1)]
    [cyl(g,(SX+q*.15,SY-.27,SZ-.20),(SX+q*.15,SY-.335,SZ+.66),.018,'metal',10) for q in(1,-1)]; [b((SX+q*.15,SY-.27,SZ+.60),(.05,.04,.06),'orange',.008) for q in(1,-1)]
    # belts and handle
    for q in(1,-1): b((SX+q*.075,SY-.135,SZ+.26),(.036,.012,.34),'belt',.003,rot=('X',9)); b((SX+q*.095,SY+.02,SZ+.006),(.13,.036,.010),'belt',.003)
    b((SX,SY+.02,SZ+.016),(.06,.05,.018),'metal',.005); 
    for q in(1,-1): cyl(g,(SX+q*.035,SY+.19,SZ-.03),(SX+q*.030,SY+.215,SZ+.055),.009,'hazard',8)
    cyl(g,(SX-.034,SY+.215,SZ+.055),(SX+.034,SY+.215,SZ+.055),.011,'hazard',8); b((SX,SY-.02,SZ-.15),(.26,.26,.08),'metal',.01)
DY,DZ0,DZ1=2.715,.585,.895                # face of the panel: foot and top edge
def face(z): return DY+.060*(z-DZ0)/(DZ1-DZ0)
def dash(g,place,simple=False):
    """One wide panel with three equal screens and one row of keys, a hood over it, and a dark deck that runs on to the windscreen."""
    n=14; wl=rail_(2.78)-.062; X=[-wl+2*wl*i/n for i in range(n+1)]; cap=lambda x,y,z:min(z,top(x,y)-.055)
    loft(g,[[(x,face(DZ0)+.03,DZ0-.03),(x,face(DZ0)-.004,DZ0-.012),(x,face(DZ0),DZ0),(x,face(cap(x,2.78,DZ1)),cap(x,2.78,DZ1)),(x,DY-.005,cap(x,2.74,DZ1+.022)),(x,DY+.02,cap(x,2.74,DZ1+.036)),(x,2.97,cap(x,2.97,DZ1+.028)),(x,2.97,DZ0-.03)] for x in X],'dash',cap0=True,cap1=True,sharp=25)
    ys=[2.96,3.1,3.3,3.5,3.7,3.94]; R=[]
    for y in ys: w=rail_(y)-.050; R.append([(q*w,y,min(top(q*w,y)-.05,sill(y)-.02+(.93-sill(2.96))*(1-q*q)*max(0,(3.94-y)/.98)**.8)) for q in[-1+i/5 for i in range(11)]])
    loft(g,R,'deck',closed=False,sharp=40,flip=True); w=rail_(2.96)-.05
    for q in(1,-1):
        x0,x1=.255,rail_(2.3)-.052; loft(g,[[(q*x,y,z) for x,z in((x0,.172),(x0,.48),(x0+.02,.50),(x1,.50),(x1,.172))] for y in(1.76,2.76)],'dash',cap0=True,cap1=True,flip=q>0,sharp=25)
