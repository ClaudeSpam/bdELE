"""Checks the finished mod without the game: models, configs, craft, balance. arg: model folder (default the mod's)"""
import re,sys,os,math,struct; from assemble import *; R='D:/KSP_Dev/navy/cargo/mod'; G=R+'/GameData/ELECargoShips'; MU=sys.argv[1] if len(sys.argv)>1 else G+'/Parts'; bad=[]
def ok(c,t): bad.append(t) if not c else None
def parse(t):
    root=['',{},[]]; st=[root]; prev=''
    for l in t.splitlines():
        l=l.split('//')[0].strip()
        if not l: continue
        if l=='{': n=[prev,{},[]]; st[-1][2].append(n); st.append(n)
        elif l=='}': st.pop()
        elif '=' in l: a,b=l.split('=',1); st[-1][1].setdefault(a.strip(),[]).append(b.strip())
        prev=l
    ok(len(st)==1,'unbalanced braces'); return root
def mu(fn):
    "walks the whole model the way the game does; returns node names -> (position), triangles, textures"
    b=open(fn,'rb').read(); p=[0]; names={}; tri=[0]; cols=[0]; tex=[]; mats=[]
    def I(n=1): v=struct.unpack_from('<%di'%n,b,p[0]); p[0]+=4*n; return v if n>1 else v[0]
    def Fl(n): v=struct.unpack_from('<%df'%n,b,p[0]); p[0]+=4*n; return v
    def B(n=1): v=b[p[0]:p[0]+n]; p[0]+=n; return v
    def S(): 
        n=k=0
        while 1:
            c=B()[0]; n|=(c&127)<<k; k+=7
            if c<128: break
        return B(n).decode()
    def mesh():
        n,_=I(2); k=I(); hi=0
        while k!=22:
            if k==13: pass
            if k in(14,17): v=np.frombuffer(b,'<f4',3*n,p[0]); assert np.isfinite(v).all(); p[0]+=12*n
            elif k==15 or k==16: p[0]+=8*n
            elif k==18: p[0]+=16*n
            elif k==19: m=I(); t=np.frombuffer(b,'<i4',m,p[0]); hi=max(hi,int(t.max())); p[0]+=4*m; tri[0]+=m//3
            else: raise Exception(f'mesh section {k}')
            k=I()
        assert hi<n
    def obj(M):
        nm=S(); pos=Fl(3); q=Fl(4); Fl(3); names[nm]=pos
        while p[0]<len(b):
            k=I()
            if k==0: obj(M)
            elif k==1: return
            elif k==24: S(); I()
            elif k==7: assert I()==13; mesh()
            elif k==8: B(2); [I() for _ in range(I())]
            elif k==25: B(2); assert I()==13; mesh(); cols[0]+=1
            elif k==27: B(1); Fl(2); I(); Fl(3); cols[0]+=1
            elif k==28: B(1); Fl(6); cols[0]+=1
            elif k==23: I(); Fl(6); I(); Fl(1)
            elif k==10:
                for _ in range(I()):
                    a,s=S(),S(); mats.append(a)
                    for _ in range(I()): S(); t=I(); p[0]+=4 if t in(2,3) else 20 if t==4 else 16
            elif k==12: tex.extend((S(),I())[0] for _ in range(I()))
            else: raise Exception(f'block {k} at {p[0]}')
    assert I(2)==(76543,5); S(); obj(0); assert p[0]>=len(b)-4,(p[0],len(b)); return names,tri[0],cols[0],tex,mats
cf=parse(open(G+'/Parts/Cargo.cfg').read()); PT={n[1]['name'][0]:n for n in cf[2]}; dll=open(G+'/Plugins/ELECargoShips.dll','rb').read() if os.path.exists(G+'/Plugins/ELECargoShips.dll') else b''; av=open('D:/KSP_Dev/out/stock/BDArmoryAvionics.dll','rb').read(); STOCK={'ModuleCommand','ModuleSAS','ModuleDataTransmitter','ModuleGenerator','ModuleInventoryPart'}
need=dict(ModuleELECivilShip=['propR','rudder','radarSpin','mesh_glass']); TR={}
for n,c in PT.items():
    fn=MU+'/'+[q for q in c[2] if q[0]=='MODEL'][0][1]['model'][0].split('/')[-1]+'.mu'
    try: nm,tri,col,tex,mats=mu(fn)
    except Exception as e: ok(0,f'{fn}: {e!r}'); continue
    TR[n]=(tri,col,len([q for q in nm if q.startswith('mesh_')])); ok(col>0,n+' no collider')
    for t in tex: ok(os.path.exists(G+'/Parts/'+t[:-4]+'.dds'),f'{n}: texture {t}')
    for m in [q for q in c[2] if q[0]=='MODULE']:
        k=m[1]['name'][0]; ok(k in STOCK or k.encode() in dll or k.encode() in av,f'{n}: module {k} unknown'); [ok(t in nm,f'{n}: {k} wants {t}') for t in need.get(k,[])]
        if k=='ModuleELECivilShip': src=open('D:/KSP_Dev/navy/cargo/src/Ship.cs').read(); [ok(a=='name' or re.search(r'KSPField[^;]*\b'+a+r'\b',src),f'{n}: field {a}') for a in m[1]]; ok(any(q.startswith('mesh_lamp') for q in nm),n+' lamps')
ok(not [f for f in os.listdir(G+'/Parts') if f.endswith('.mu') and f[:-3] not in {q[1]['model'][0].split('/')[-1] for c in PT.values() for q in c[2] if q[0]=='MODEL'}],'stray models')
fleet=parse(open(G+'/ELE_CargoFleet.cfg').read())[2]; ok({q[1]['craft'][0] for q in fleet}==set(SHIPS.values()),'fleet nodes'); ok(all(q[1]['civil']==['true'] for q in fleet),'civil')
for sh,title in SHIPS.items():
    c=parse(open(f'{R}/Craft/{title}.craft').read()); ps=[q[1]['part'][0].split('_')[0].replace('.','_') for q in c[2] if q[0]=='PART']; ok(ps==['ELE_CargoShip'+sh],f'{title}: {ps}'); d=PT['ELE_CargoShip'+sh]; f=float_(sh); F=FORMS[sh[0]]
    ok(d[1]['category']==['none'] and not [m for m in d[2] if m[1].get('name') in (['ModuleCommand'],['ModuleELEShipHull'],['ModuleELEShipDrive'])],title+' must not be playable'); w=F.vol(-F.L/2,F.L/2,f['level'],120)[0]; ok(abs(float(d[1]['mass'][0])-w)<.01*w,f'{title}: {d[1]["mass"]} against {w:.0f}')
    print(f"{title}: 1 part, {TR.get('ELE_CargoShip'+sh)} (triangles, colliders, meshes), {f['mass']:.0f} t, draught {f['draught']:.2f} m, trim {f['trim']:.2f} deg, righting height {f['GM']:.1f} m")
print('PROBLEMS' if bad else 'ALL CHECKS OK',bad[:25])
