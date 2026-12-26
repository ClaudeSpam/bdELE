"""Walk check: oversized kerbals (1.0 m tall, 0.5 m wide) in the flight deck and lobby, free-floor map and cutaway pictures."""
import bpy,sys,os,math,json,re,heapq; import numpy as np; from mathutils.bvhtree import BVHTree; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H]; from shape import *; from mathutils import Vector,Matrix
src=open(H+'/../truck/mock.py').read(); C0=dict(cream=(.81,.78,.72),panel=(.41,.42,.42),dash=(.2,.21,.23),black=(.1,.1,.11),rubber=(.08,.08,.09),carpet=(.2,.21,.22),orange=(.8,.36,.16),seat=(.17,.17,.19),bunk=(.44,.24,.19),blanket=(.5,.19,.16),metal=(.62,.64,.65),shutter=(.7,.68,.63),lamp=(1,.96,.88),button=(.3,.31,.33),tread=(.3,.31,.32))
W=sys.argv[sys.argv.index('--')+1]
J=dict(deck=dict(F=FD,bounds=[-2.4,2.4,.3,6.2],start=[0,2.2],goals={'pilot seat side':[-.42,4.75],'copilot seat side':[.42,4.75],'loadmaster desk':[-.95,3.05],'relief seat':[.85,4.4],'top of the stairs':[1.3,3.75],'bunks':[-1.4,1.2],'galley':[-.3,.85]},sit=[[-.82,5.24,0,.43],[.82,5.24,0,.43],[-1.62,3.05,90,.28],[1.35,4.41,0,.28]],stand=[[-.1,3.6,0],[-.9,1.4,90],[1.3,3.8,180]],
      views=dict(top=[[0,3.1,10.5],[0,3.101,1],44,-1],eye=[[-.82,5.30,1.16],[-.3,6.6,1.0],16,0],back=[[0,4.6,1.15],[-.4,0,.7],17,-1],load=[[-1.45,3.05,1.02],[-2.4,3.05,.75],14,2],stand=[[0,2.6,1.1],[0,6,.9],18,-1])),
   lobby=dict(F=FL,bounds=[-4.2,4.2,.1,3.6],start=[0,.4],goals={'crew door passage':[-2.65,2.38],'foot of the stairs':[1.3,.40],'lockers':[-.1,2.9]},sit=[],stand=[[0,.5,0],[-2.6,2.4,90],[1.3,.42,-90]],views=dict(foot=[[-1.9,3.0,-1.0],[1.5,.5,-1.1],15,-1],door=[[1.6,.5,-.9],[-3,1.9,-1.3],16,-1])))[W]
bpy.ops.wm.open_mainfile(filepath=H+'/cockpit.blend'); sc=bpy.context.scene; F=J['F']; J['tag']=W
a=src.index('cab=[o for'); b=src.index('# --- textured cabin'); body=src[a:b].replace("J['bounds']; S=.025","J['bounds']; S=.04"); exec(body)
a=src.index("G=mat('skin'"); m0=src[src.index('def mat(n,c'):src.index("M,b=mat('cab'")]; exec(m0)
for o in cab:
    for s in o.material_slots: s.material=(bpy.data.materials.get('x_'+s.material.name) or mat('x_'+s.material.name,C0.get(s.material.name,(1,0,1)),.7)[0]); s.material.use_backface_culling=True
tail=src[a:]; tail=re.sub(r"for lx,ly in J.get.*?\n","for l_ in ((0,5,1.9),(0,3,1.9),(-.8,1.2,1.9),(-.5,1.7,-.1),(.6,.6,-.1)): l=bpy.data.lights.new('l','POINT'); l.energy=25; l.shadow_soft_size=.3; o=bpy.data.objects.new('l',l); o.location=l_; sc.collection.objects.link(o)\n",tail)
if '--nopics' in sys.argv: sys.exit()
exec(tail)
