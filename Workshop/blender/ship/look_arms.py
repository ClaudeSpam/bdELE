import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.open_mainfile(filepath=H+'/pv_arms.blend'); from mathutils import Vector,Matrix
C=dict(white=(.85,.85,.85),grey=(.5,.52,.54),dark=(.16,.17,.18),black=(.03,.03,.03),frame=(.55,.57,.58),lid=(.72,.74,.75),skin=(.74,.75,.76),orange=(.85,.42,.12),metal=(.6,.6,.62),door=(.6,.62,.64),glass=(.1,.3,.4))
for m in bpy.data.materials: m.diffuse_color=(*C.get(m.name.split('.')[0],(1,0,1)),1); m.use_backface_culling=True
D={o.name:o for o in bpy.data.objects}; T=Matrix.Translation; X=lambda a,k:Matrix.Rotation(math.radians(a),4,k)
def lids():
    for i,x in enumerate((-1.17,-.39,.39,1.17)):
        for s in(1,-1):
            o=D['lid'].copy(); bpy.context.collection.objects.link(o); y=.62*s; a=100 if (i,s) in((1,1),(2,-1)) else 0
            o.matrix_world=T((x,y+s*.36,.34))@(X(180,'Z') if s>0 else Matrix())@X(a,'X')
lids(); D['lid'].hide_render=True
for n,p in dict(SAM=(3,0,.3),Cruise=(4.2,0,.4),wingR=(4.2+.05,.15,.66),wingL=(4.2-.05,.15,.66),Booster=(4.2,-2,.4),gbase=(-4,0,0),gturret=(-4,0,0),gbarrel=(-4,.55,1.0),Tubes=(7,0,0),Winch=(9.5,0,0),cable=(9.5,-.1,.6),fish=(9.5,-2.4,.6)).items(): D[n].location=p
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.show_backface_culling=True; sh.show_shadows=True
w=bpy.data.worlds.new('w'); w.color=(.8,.84,.88); sc.world=w; c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c
for i,(p,t,l) in enumerate((((3,12,7),(2.6,0,0),40),((-9,7,3.5),(-4,1.2,.9),50))):
    c.location=p; c.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); c.data.lens=l; sc.render.resolution_x,sc.render.resolution_y=1300,620; sc.render.filepath=f'{H}/look_arms{i}.png'; bpy.ops.render.render(write_still=True)
