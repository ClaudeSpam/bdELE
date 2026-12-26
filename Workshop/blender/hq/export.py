"""Writes the space centre buildings: origin on the ground in the middle, front along +z. args: -- outdir hq|base"""
import sys,os,math; H1=os.path.dirname(os.path.abspath(__file__)); W=sys.argv[sys.argv.index('--')+2]
src=open(H1+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
bpy.ops.wm.open_mainfile(filepath=f'{H1}/{W}.blend'); TX={'hq':'HQMain','base':'HQBase'}[W]; box=json.load(open(f'{H1}/{W}_box.json'))
POS=dict(Headquarters=(0,0),AirWing=(0,0),Operations=(150,0),Radar=(300,0),Academy=(0,150),Arsenal=(150,150),Ministry=(300,150)); sites=['Headquarters'] if W=='hq' else [k for k in POS if k!='Headquarters']
def mats2(m,win):
    m.I(10,2 if win else 1)
    for i,(n,em) in enumerate(((TX,0),('HQWindow',1))[:2 if win else 1]):
        b=i*2; m.S(n+'0'); m.S('KSP/Emissive/Bumped Specular' if em else 'KSP/Bumped Specular'); m.I(7 if em else 5); m.S('_MainTex'); m.I(4,b); m.F(1,1,0,0); m.S('_BumpMap'); m.I(4,b+1); m.F(1,1,0,0); m.S('_Color'); m.I(0); m.F(1,1,1,1); m.S('_SpecColor'); m.I(0); m.F(.3,.3,.3,1); m.S('_Shininess'); m.I(3); m.F(.2)
        if em: m.S('_Emissive'); m.I(4,b+2); m.F(1,1,0,0); m.S('_EmissiveColor'); m.I(0); m.F(0,0,0,1)
    m.I(12,5 if win else 2); [(m.S(n),m.I(t)) for n,t in((TX+'.png',0),(TX+'_NRM.png',1),('HQWindow.png',0),('HQWindow_NRM.png',1),('HQWindow_GLOW.png',0))[:5 if win else 2]]
def split(me,lim=60000):
    return [me]
for n in sites:
    q=POS[n]; f=lambda v,q=q:(v[0]-q[0],v[2],v[1]-q[1]); m=begin(n); m.node('walls'); m.n+=m.mesh(M(n),f); m.end(); w=bpy.data.meshes.get('win_'+n)
    if w: m.node('windows'); m.n+=m.mesh(w,f,1); m.end()
    g=lambda v:(v[0],v[2],v[1]); k=0
    for b in box:
        if b[0]==n: m.boxc(f'col{k}',b[1],b[2],g); k+=1
    H_=lambda name,t:hull(m,name,[n],f,lambda c:t(c.x-q[0],c.y-q[1],c.z))
    if n=='AirWing': [H_(f'bay{i}',lambda x,y,z,i=i:abs(x-(i-1)*42)<20.4 and -38.8<y<31.2) for i in range(3)]
    if n=='Operations': H_('low',lambda x,y,z:abs(x)<30.2 and z<13.4 and abs(y)<24.5); H_('high',lambda x,y,z:abs(x)<20.2 and 12.9<z<20.2 and abs(y)<16.5)
    if n=='Radar': H_('array',lambda x,y,z:abs(x)<17.2 and abs(y)<17.2)
    if n=='Arsenal': H_('hall',lambda x,y,z:-2.9<x<14.4 and abs(y)<22.4 and z<16.4)
    mats2(m,w is not None); m.save(n); print(n,'boxes',k)
