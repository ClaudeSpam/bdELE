import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]
src=open(H+'/../look.py').read(); pre='''
for n,(x,y) in {'S':(-3.4,0),'M':(-1.3,0),'L':(1.1,0),'B':(3.9,0)}.items():
    if bl=='pallets': bpy.data.objects[n].location=bpy.data.objects['sign'+n].location=(x,y,0)
if bl=='flat':
    for y in(1.5,.3,-6.8,-8.2,-9.6):
        for s in(-1,1): bpy.ops.mesh.primitive_cylinder_add(radius=.5,depth=.34,location=(s*.8,y,.5),rotation=(0,math.pi/2,0))
place={}
'''; i=src.index('place=json.load'); j=src.index('\n',i); src=src[:i]+pre.strip()+src[j:]
sys.argv=['x','--',H,a[0],a[1]]+a[2:]; exec(src)
