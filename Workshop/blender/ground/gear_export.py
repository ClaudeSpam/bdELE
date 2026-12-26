"""Soldiers' gear as one file: every piece under its own name, in the body's space (x right, y up, z forward); weapons in their own space, muzzle along z. args: -- outdir"""
import sys,os; H1=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H1)
src=open(H1+'/../truck/export.py',encoding='utf-8-sig').read(); src=src[:src.index('# ---------------- truck body')].replace("json.load(open(H+'/dims.json'))","{}").replace("json.load(open(H+'/cabin.json'))","{}"); exec(src)
bpy.ops.wm.open_mainfile(filepath=f'{H1}/squadgear.blend'); [setattr(o,'location',(0,0,0)) for o in bpy.data.objects]
f=lambda v:(v[0],v[2],v[1]); m=begin('SquadGear')
for n in sorted(o.name for o in bpy.data.objects if o.type=='MESH'): m.node(n); m.n+=m.mesh(M(n),f,0); m.end(); print('piece',n)
m.mats('SquadGear',0); m.save('SquadGear')
# the part itself: a gear pile for the parts list, and three aimed mounts that the game moves to whoever fires
m=begin('Squad'); m.node('icon')
for k,(x,y,h,v,w) in enumerate(((0,.6,'h_gog','v_leader','w_rifle'),(1.1,.6,'h_nv','v_mg','w_mg'),(-1.1,.6,'h_nv','v_at','w_at'))):
    for n in('helmet',h,'vest',v): m.node(f'{n}{k}'); m.n+=m.mesh(M(n),(lambda a,b:lambda q:(q[0]+a,q[1]+b,-(q[2]-.27)))(x,y),0); m.end()
    m.node(f'{w}{k}'); m.n+=m.mesh(M(w),(lambda a,b:lambda q:(q[0]+a+.35,q[2]*0+q[1]+b-.1,-(q[2]-.45)))(x,y),0); m.end()
m.end()
for k,x in(('R',0),('M',1.1),('A',-1.1)):
    m.node('foot'+k,(x,.6,.2),look((0,1,0),(0,0,-1))); m.node('yaw'+k); m.node('pitch'+k); m.node('fire'+k,(0,0,.5)); m.end(); m.end(); m.end(); m.end()
m.boxc('box',(0,0,0),(.3,.3,.3),PART((0,0,0))); m.mats('SquadGear',0); m.save('Squad')
