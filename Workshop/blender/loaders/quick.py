# shows a baked model with the arm put back in place. args: name tex out
import bpy,sys,os; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]; sys.path.insert(0,H); import dims
a0=a[0]; DD=getattr(dims,a[0]); src=open(H+'/../look.py').read(); src=src.replace("place=json.load","for o in bpy.data.objects:\n    if o.name in('boom','ext1','ext2','turn'): o.location=(0,0,0)\n    if o.name=='head': o.location=(DD.P[0],DD.P[1]+DD.L0-(.85 if a0=='crane' else 0),DD.P[2]-(.33 if a0=='crane' else 0))\nif True:\n  for w in ([] ): pass\nplace=json.load",1)
sys.argv=['x','--',H,a0,a[1]]+a[2:]; exec(src)
