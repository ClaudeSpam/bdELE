import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]
src=open(H+'/../look.py').read(); pre='''
o=bpy.data.objects['reel']; o.location=(0,-5.62,1.55)
for y in(1.5,.3,-3.35,-4.55):
    for s in(-1,1): bpy.ops.mesh.primitive_cylinder_add(radius=.5,depth=.34,location=(s*.8,y,.5),rotation=(0,math.pi/2,0))
place={}
'''; i=src.index('place=json.load'); j=src.index('\n',i); src=src[:i]+pre.strip()+src[j:]
sys.argv=['x','--',H,a[0],a[1]]+a[2:]; exec(src)
