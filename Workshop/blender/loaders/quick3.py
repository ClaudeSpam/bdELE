import bpy,sys,os,math; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]
src=open(H+'/../look.py').read()
pre='''
for g in('turn','boom','ext1','ext2','head'):
    o=bpy.data.objects[g]; o.rotation_euler=(0,0,math.pi); o.location=(0,-2.7,0) if g!='head' else (0,-6.75,3.38)
R=bpy.data.objects['rail']; W=bpy.data.objects.get('wheel')
for i,x in enumerate((-.92,-.32,.32,.92)):
    q=R if i==0 else R.copy(); q.location=(x-.0,0,0); i and sc.collection.objects.link(q)
for y in(1.5,.3,-7,-8.4,-9.8,-11.2):
    for s in(-1,1): bpy.ops.mesh.primitive_cylinder_add(radius=.5,depth=.34,location=(s*.8,y,.5),rotation=(0,math.pi/2,0))
place={}
'''
i=src.index('place=json.load'); j=src.index('\n',i); src=src[:i]+pre.strip()+src[j:]
sys.argv=['x','--',H,a[0],a[1]]+a[2:]; exec(src)
