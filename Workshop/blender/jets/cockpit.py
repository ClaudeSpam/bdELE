"""Inside of a fighter: a closed tub with the same walls as the pocket in the hull. args: -- <plane> [quick]"""
import sys,os,json,math; PLN=sys.argv[sys.argv.index('--')+1]; QUICK='quick' in sys.argv; sys.path[:0]=['D:/KSP_Dev/blender/jets','D:/KSP_Dev/blender']; H=f'D:/KSP_Dev/blender/{PLN}'
import bpy,bmesh,kit as K,cab; from kit import *; from mathutils import Vector as V,Matrix,Quaternion
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
R=json.load(open(H+'/rig.json')); C=R['cab']; sy,sz,yc,hl,zf,mode=[C[k] for k in('sy','sz','yc','hl','zf','mode')]; HW=C['hw']; TW=mode=='hornet'
def tab(y,i): return next((a[i]+(b[i]-a[i])*(y-a[0])/(b[0]-a[0]) for a,b in zip(HW,HW[1:]) if a[0]<=y<=b[0]),HW[0][i] if y<HW[0][0] else HW[-1][i])
hw=lambda y,z=.35:tab(y,1); rim=lambda y:tab(y,2); T='Trim'; place={}; LAB={}; COLS={}; PI=math.pi; Y0,Y1=yc-hl,yc+hl
# ---- walls: rings from the floor to the rim, seen from inside, then a ledge out to the foot of the glass
N=len(C['rim']); side=sorted(([p for p in R['side'][:len(R['side'])//2]]),key=lambda p:p[1]); sx=lambda y:abs(next((a[0]+(b[0]-a[0])*(y-a[1])/(b[1]-a[1]) for a,b in zip(side,side[1:]) if a[1]<=y<=b[1]),side[0][0] if y<side[0][1] else side[-1][0]))
top=C['rim']; lv=[zf,zf+.15,zf+.32,.32]; rows_=[[(x*(1 if k==len(lv)-1 else (.36+.04*(z-zf)/.7)/(.36+.04*(.35-zf)/.7)),y,min(z,rim(y)-.02)) for x,y,_ in top] for k,z in enumerate(lv)]+[[(x,y,rim(y)-.008) for x,y,_ in top],[(math.copysign(abs(x)+.030,x),y+.012*(1 if y>yc else -1)*(abs(y-yc)/hl)**6,rim(y)+.004) for x,y,_ in top]]
def sheet(g,rows,id,want,closed=True,sm=30):
    bm=bmesh.new(); vs=[[bm.verts.new(p) for p in r] for r in rows]; n=len(rows[0])
    for a,b in zip(vs,vs[1:]):
        for i in range(n if closed else n-1):
            j=(i+1)%n
            try: f=bm.faces.new((a[i],a[j],b[j],b[i]))
            except ValueError: continue
            f.normal_update()
            if f.normal.dot(V(want(f.calc_center_median())))<0: f.normal_flip()
    bmesh.ops.triangulate(bm,faces=bm.faces); add(g,bm,id,sm)
inw=lambda c:(-c.x,(yc-c.y)*.12,.4)
sheet('Shell',rows_[:5],'tub',inw); sheet('Shell',rows_[4:],'frame',lambda c:(0,0,1))
fy0,fy1,fz=C['foot']; foot=fz<zf-.01; xs_=[-1+i/8 for i in range(17)]; ys=[Y0+.004+(Y1-Y0-.008)*i/40 for i in range(41)]; fl=lambda x,y:fz if foot and fy0<=y<=fy1 and abs(x)<=.24 else zf
kw=(.36)/(.36+.04*(.35-zf)/.7); strip=[[(q*hw(y)*kw,y,zf) for q in xs_] for y in ys]; sheet('Shell',strip,'floor',lambda c:(0,0,1),False)
# bulkhead behind the seat up to the hoop, deck in front of the panel
def bar(g,P,w,t,id,ctr=(0,yc,.3)):
    """frame that follows a line of points; flat side inwards"""
    P=[V(p) for p in P]; rg=[]
    for i,p in enumerate(P):
        d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); u=(V((ctr[0],p.y,ctr[2]))-p); u=(u-d*u.dot(d)).normalized(); r=d.cross(u); rg.append([tuple(p+r*a*w+u*b*t) for a,b in((-1,-.15),(-.7,1),(.7,1),(1,-.15))])
    loft(g,rg,id,cap0=True,cap1=True,sharp=35)
for pts_,w_ in R['arcs']: bar('Frame',pts_,w_*.9,.022,'frame')
half=len(R['side'])//2; [bar('Frame',R['side'][k*half:(k+1)*half],.016,.016,'frame') for k in(0,1)]
back=R['arcs'][-1][0]; yb=back[0][1]; sheet('Shell',[[(p[0]*.985,yb,min(rim(yb)-.02,p[2])) for p in back],[(p[0]*.985,yb,rim(yb)+(p[2]-rim(yb))*.45) for p in back]],'dash',lambda c:(0,1,.2),False)
d=cab.Dash(sy,sz,hw,lambda x,y:9,mode); cab.chair('Seat',sy,sz); d.body(T); Qd=[*d.q]; n_,v_,u_=d.n,d.v,d.u; tilt=-math.degrees(math.atan2(d.lean,d.z1-d.z0))
yd=d.y0+.24; dk=[yd+(Y1-.03-yd)*i/6 for i in range(7)]; sheet(T,[[(q*(hw(y)-.004),y,min(rim(y)-.012,d.z1+.02)+.012*(1-q*q)) for q in xs_] for y in dk],'deck',lambda c:(0,0,1),False)
FB=lambda c,s,id,bev=.003:box(T,tuple(c),(s[0],s[2],s[1]),id,bev,rot=('X',tilt))
# ---- screens with bezel keys
S=cab.screens(d); SCR=[]
for i,(x,z,s) in enumerate(S):
    c=d.on(x,z); h=.105*s
    for dx,dz,a,b in((0,h+.007,.236*s,.016),(0,-h-.007,.236*s,.016),(h+.007,0,.016,.236*s),(-h-.007,0,.016,.236*s)): FB(c+v_*dz+u_*dx+n_*.004,(a,b,.014),'metal2')
    for k in range(5):
        e=(k-2)*.038*s
        for q in(1,-1): FB(c+v_*(q*(h+.007))+u_*e+n_*.012,(.015*s,.010*s,.005),'button',.001); FB(c+v_*e+u_*(q*(h+.007))+n_*.012,(.010*s,.015*s,.005),'button',.001)
    kind=('ELE_MFD_WALL_RDR','ELE_MFD_WALL_CAM','ELE_MFD') if TW else ('ELE_MFD','ELE_MFD_WALL_RDR'); a=math.acos(max(-1,min(1,n_[2]))); SCR.append((kind[i],tuple(c+n_*.004),(math.sin(a/2),0,0,math.cos(a/2)),s))
S2=C.get('seat2')
if S2:   # the weapons officer: two large pictures, the same side consoles, no head-up display
    d2=cab.Dash(*S2,hw,lambda x,y:9,mode,False); cab.chair('Seat',*S2); d2.body(T)
    for i,(x,z,s) in enumerate(cab.screens(d2)):
        c=d2.on(x,z); h=.105*s
        for dx,dz,a,b in((0,h+.007,.236*s,.016),(0,-h-.007,.236*s,.016),(h+.007,0,.016,.236*s),(-h-.007,0,.016,.236*s)): FB(c+v_*dz+u_*dx+n_*.004,(a,b,.014),'metal2')
        for k in range(5):
            e=(k-2)*.038*s
            for q in(1,-1): FB(c+v_*(q*(h+.007))+u_*e+n_*.012,(.015*s,.010*s,.005),'button',.001)
        a=math.acos(max(-1,min(1,n_[2]))); SCR.append((('ELE_MFD_WALL_RDR','ELE_MFD_WALL_CAM','ELE_MFD')[i],tuple(c+n_*.004),(math.sin(a/2),0,0,math.cos(a/2)),s))
    y2,z2=S2; FB(d2.on(0,z2+.415)+n_*.006,(.205,.092,.018),'panel'); [FB(d2.on(-.060+.030*i,z2+.390+.024*j)+n_*.017,(.022,.017,.006),'key',.002) for i in range(5) for j in range(3)]; [FB(d2.on(-.175+.05*i,z2+.4665)+n_*.004,(.040,.010,.008),('lampG','dark','lampA','lampG','dark','lampG','lampA','dark')[i],.0015) for i in range(8)]
    cyl(T,(0,y2+.30,zf+.005),(0,y2+.30,z2-.10),.055,'rubber',18,r2=.030); cyl(T,(0,y2+.30,z2-.12),(0,y2+.285,z2+.09),.014,'metal',12); cyl(T,(0,y2+.285,z2+.06),(0,y2+.30,z2+.215),.026,'rubber',14,r2=.022); cyl(T,(-.010,y2+.30,z2+.213),(-.010,y2+.302,z2+.222),.006,'red',10)
    for q in(1,-1):
        cyl(T,(q*.10,y2+.62,zf+.13),(q*.10,y2+.70,zf+.03),.012,'steel',8); box(T,(q*.10,y2+.60,zf+.13),(.10,.025,.14),'metal2',.006,rot=('X',-22))
        for y in(-.26,-.16,-.06,.05,.15,.25,.35):
            xc_=q*(.215+hw(y2+y)-.012)/2; w=min(hw(y2+y+.05),hw(y2+y-.05))-.012-.218; zt_=z2+.1125
            if w<.06: continue
            box('Plate',(xc_,y2+y,z2+.106),(w,.092,.012),'panel',.003)
            for i in range(4):
                x_=xc_+(i-1.5)*w/4.6
                if (i+int(y*20))%3==0: cyl(T,(x_,y2+y-.02,zt_),(x_,y2+y-.02,zt_+.018),.010,'black',14)
                else: box(T,(x_,y2+y-.02,zt_+.005),(.020,.022,.010),'key',.002)
                box(T,(x_,y2+y+.022,zt_+.004),(.018,.012,.008),('cream','lampG','red')[(i+int(y*20))%3],.002)
    box(T,(-.285,y2+.12,z2+.15),(.05,.09,.07),'rubber',.012); [box(T,(q*.285,y2+.45,z2+.30),(.014,.03,.16),'hazard',.004) for q in(1,-1)]
def gauge(x,z,r,k):
    c=d.on(x,z); cyl(T,tuple(c-n_*.004),tuple(c+n_*.009),r*1.18,'metal2',24); cyl(T,tuple(c+n_*.007),tuple(c+n_*.0105),r,'dial',24); G_.append((tuple(c),r,k))
G_=[]
if TW:   # up-front keypad under the head-up display, two small standby dials low down
    FB(d.on(0,sz+.415)+n_*.006,(.205,.092,.018),'panel'); 
    for i in range(4):
        for j in range(3): FB(d.on(-.045+.030*i,sz+.390+.024*j)+n_*.017,(.022,.017,.006),'key',.002)
    FB(d.on(-.082,sz+.415)+n_*.017,(.026,.066,.004),'lampG',.001); [gauge(q*.125,sz+.195,.024,k) for q,k in((1,0),(-1,1))]
else:    # the older cockpit: a wall of round dials beside one big screen
    for i,(x,z,r) in enumerate(((-.165,.408,.034),(-.250,.408,.034),(-.165,.322,.034),(-.250,.322,.034),(-.165,.245,.030),(-.235,.245,.030),(.150,.235,.030),(.215,.235,.026),(.275,.245,.022))): gauge(x,sz+z,r,i)
    FB(d.on(0,sz+.435)+n_*.006,(.15,.040,.016),'panel'); [FB(d.on(-.055+.0275*i,sz+.435)+n_*.016,(.021,.024,.006),'key',.002) for i in range(5)]
[FB(d.on(-.175+.05*i+(0),sz+.4665)+n_*.004,(.040,.010,.008),('lampA','lampG','dark','lampG','lampA','dark','lampG','lampA')[i],.0015) for i in range(8)]
# ---- side consoles: panels, knobs, and the switches that work
zc=sz+.100; xc=lambda y:(.215+hw(y)-.012)/2; wc=lambda y:min(hw(y+.05),hw(y-.05))-.012-.218
def moving(g,kind):
    if kind in('toggle','guard'): cyl(g,(0,0,-.004),(0,0,.026),.0040,'metal',10,r2=.0058); cyl(g,(0,0,.024),(0,0,.036),.0068,'red' if kind=='guard' else 'cream',12)
    elif kind=='knob': cyl(g,(0,0,0),(0,0,.018),.016,'black',20,r2=.0135); box(g,(0,.004,.020),(.005,.022,.006),'cream',.0015)
    elif kind=='push': cyl(g,(0,0,0),(0,0,.012),.014,'orange',20,r2=.012)
    elif kind=='handle': [box(g,(e,0,.014),(.005,.007,.030),'metal',.002) for e in(-.014,.014)]; cyl(g,(-.019,0,.031),(.019,0,.031),.007,'hazard',12)
    else: box(g,(0,0,.026),(.009,.010,.056),'metal',.002); cyl(g,(-.010,0,.058),(.010,0,.058),.018,'cream',22); cyl(g,(-.011,0,.058),(.011,0,.058),.008,'black',14)
CTL=dict(engine=('guard',-1,0,.24),sas=('toggle',-1,1,.24),flaps=('toggle',-1,0,.33),brake=('handle',-1,1,.33),guard=('guard',1,0,.33),radar=('knob',1,1,.33),auto=('toggle',1,0,.24),fuel=('toggle',1,1,.24),light=('toggle',1,0,-.02),exit=('push',1,1,-.02),gear=('gear',0,0,0))
for q,Y in((-1,(.24,.33)),(1,(.24,.33,-.02))):
    for y in Y: box('Plate',(q*xc(sy+y),sy+y,zc+.006),(wc(sy+y),.080,.012),'panel',.003)
zt=zc+.0125
for k,(kind,q,col_,y) in CTL.items():
    g='btn_'+k; L='lamp_'+k; moving(g,kind)
    if q:
        x_=q*xc(sy+y)+(-.034 if col_==0 else .034); c=(x_,sy+y,zt); Q0=[1,0,0,0]; box(L,(0,0,0),(.011,.006,.005),'button',.0015); place[L]=[(x_+.020,sy+y+.026,zt+.002),Q0]; LAB[k]=[(x_,sy+y-.031,zt),(1,0,0),(0,1,0)]
        if kind=='guard': [box(T,(x_+e,sy+y+.003,zt+.010),(.0025,.030,.022),'red',.001) for e in(-.011,.011)]
        elif kind in('toggle','push'): cyl(T,(x_,sy+y,zt-.002),(x_,sy+y,zt+.005),.010 if kind=='toggle' else .018,'metal2',16)
        place[g]=[c,Q0]
    else:
        c=d.on(-.205 if TW else -.300,sz+(.215 if TW else .235))+n_*.004; place[g]=[tuple(c),Qd]; box('Plate',tuple(c-n_*.002),(.042,.010,.095),'panel',.003,rot=('X',tilt)); box(L,(0,0,0),(.011,.006,.005),'button',.0015); place[L]=[tuple(c+v_*.038+n_*.006),Qd]; LAB[k]=[tuple(c-v_*.039+n_*.0035),tuple(u_),tuple(v_)]
    COLS[g]=dict(gear=(.05,.09,.09),handle=(.052,.04,.05),knob=(.044,.044,.036)).get(kind,(.040,.042,.05))
for q in(1,-1):
    for j,y in enumerate((-.14,-.25,-.35) if q>0 else (-.25,-.35)):
        yy=sy+y
        if wc(yy)<.05: continue
        w=wc(yy); box('Plate',(q*xc(yy),yy,zc+.006),(w,.092,.012),'panel',.003)
        for i in range(4):
            for r in(0,1):
                x_=q*xc(yy)+(i-1.5)*w/4.6; k=(i*3+j*2+r+(q>0))%4; y_=yy-.022+.042*r
                if k==0: cyl(T,(x_,y_,zt),(x_,y_,zt+.018),.010,'black',14); box(T,(x_,y_+.004,zt+.019),(.0025,.010,.002),'cream',.0005)
                elif k==1: cyl(T,(x_,y_,zt),(x_,y_+.006,zt+.022),.0035,'metal',8); cyl(T,(x_,y_,zt-.001),(x_,y_,zt+.003),.008,'black',10)
                elif k==2: box(T,(x_,y_,zt+.005),(.020,.022,.010),'key',.002)
                else: box(T,(x_,y_,zt+.004),(.018,.012,.008),('red','lampG','cream')[(i+j)%3],.002)
    # pedals, wall pipes, canopy rail handle, side lights
    py=min(fy1-.12,Y1-.22); z0=(fz if foot else zf)+.13; box(T,(q*.10,py,z0),(.10,.025,.14),'metal2',.006,rot=('X',-22)); [box(T,(q*.10,py-.016,z0+.035*k),(.082,.014,.007),'rubber',.0015,rot=('X',-22)) for k in(-1,0,1)]; cyl(T,(q*.10,py+.02,z0),(q*.10,py+.10,z0-.10),.012,'steel',8)
    P=[(q*(hw(y)-.012),y,.235+.0*y) for y in[sy-.30+.95*i/8 for i in range(9)]]; [cyl(T,a,b,.009,'orange' if q>0 else 'steel',8) for a,b in zip(P,P[1:])]; P=[(q*(hw(y)-.016),y,rim(y)-.055) for y in[sy-.05+.36*i/4 for i in range(5)]]; [cyl(T,a,b,.010,'hazard' if q<0 else 'metal',10) for a,b in zip(P,P[1:])]
    cyl(T,(q*.17,yb+.02,rim(yb)+.10),(q*.17,yb+.06,rim(yb)+.105),.016,'metal2',12,r2=.021); cyl(T,(q*.17,yb+.060,rim(yb)+.105),(q*.17,yb+.063,rim(yb)+.1053),.017,'lamp',12)
# ---- stick between the knees, throttle pair on the left
bz=sz-.13; c=(0,sy+.30,bz+.02); cyl(T,(0,sy+.30,zf+.005),(0,sy+.30,bz+.03),.055,'rubber',18,r2=.030); g='stick'; cyl(g,(0,0,0),(0,-.015,.20),.014,'metal',12); loft(g,[[(a*math.cos(t),y+b*math.sin(t),z) for t in[2*PI*i/16 for i in range(16)]] for z,a,b,y in((.185,.022,.026,-.015),(.21,.018,.023,-.013),(.25,.020,.025,-.010),(.285,.018,.023,-.004),(.31,.026,.029,.002),(.332,.024,.026,.004),(.340,.014,.016,.004))],'rubber',cap0=True,cap1=True,sharp=50); cyl(g,(-.010,.010,.338),(-.010,.012,.349),.006,'red',10); cyl(g,(.011,-.002,.338),(.011,-.002,.346),.0055,'cream',8); box(g,(0,.030,.262),(.010,.012,.028),'orange',.003); place[g]=[c,[1,0,0,0]]
c=(-xc(sy+.02),sy+.06,zc+.012); box(T,(c[0],sy+.10,zc+.005),(wc(sy+.1),.19,.010),'panel',.003); [box(T,(c[0]+e,sy+.10,zc+.011),(.010,.17,.004),'black',.001) for e in((-.022,.022) if TW else (0,))]; g='throttle'
for e in((-.024,.024) if TW else (0,)): box(g,(e,0,.035),(.010,.022,.070),'metal',.003); loft(g,[[(e+x,r*math.cos(a),.085+r2*math.sin(a)) for a in[2*PI*i/12 for i in range(12)]] for x,r,r2 in((-.022,.018,.015),(-.016,.026,.021),(.014,.026,.021),(.022,.017,.015))],'rubber',cap0=True,cap1=True,sharp=50)
cyl(g,(-.024 if TW else 0,.022,.098),(-.024 if TW else 0,.026,.106),.0065,'red',10); place[g]=[c,[1,0,0,0]]
# oxygen hose and a mirror on each side of the hoop
P=[(-.20,sy-.10,sz+.10),(-.17,sy-.05,sz+.22),(-.12,sy-.04,sz+.30),(-.07,sy-.06,sz+.33)]; [cyl(T,a,b,.013,'rubber',10) for a,b in zip(P,P[1:])]
fr=R['arcs'][0][0]; [box('Frame',(fr[i][0]*.93,fr[i][1]-.03,fr[i][2]-.02),(.075,.012,.035),'metal2',.004,rot=('Z',(-1 if fr[i][0]>0 else 1)*18)) for i in(6,len(fr)-7)]
for g,(c,q) in place.items():
    for ob in OBJ[g]: ob.data.transform(Matrix.Translation(c)@Quaternion(q).to_matrix().to_4x4())
json.dump(dict(place=place,u=tuple(u_),v=tuple(v_),n=tuple(n_),scr=SCR,lab=LAB,col=COLS,gauge=G_,seat=(0,sy,sz),seat2=(0,*S2) if S2 else None,zc=zc,y0=d.y0,eye=(0,sy+.02,sz+.80)),open(H+'/cockpit.json','w'))
if QUICK:
    for g,l in OBJ.items(): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active=l[0]; len(l)>1 and bpy.ops.object.join(); l[0].name=g
    bpy.ops.wm.save_as_mainfile(filepath=H+'/cockpit_quick.blend'); print('CABQ',sum(len(o.data.polygons) for l in OBJ.values() for o in l[:1]))
else: finish('cockpit',2048,H,samples=10,ao=.3,bevel=.004,soft=1,scale={**{g:2.0 for g in place},'Shell':.8,'Frame':.6,'Plate':3.0})
