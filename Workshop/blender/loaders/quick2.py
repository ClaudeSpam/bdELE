import bpy,sys,os; H=os.path.dirname(os.path.abspath(__file__)); a=sys.argv[sys.argv.index('--')+1:]; sys.path.insert(0,H); import dims
src=open(H+'/../look.py').read(); src=src.replace("place=json.load","for o in bpy.data.objects:\n    if o.type=='MESH' and bl!='crates': o.location=(0,0,0) if o.name!='hook' else (0,4.7,1.65)\n    if bl=='crates': o.location=({'S':-2.2,'M':0,'L':2.6}.get(o.name,0),0,0)\nplace=json.load",1)
sys.argv=['x','--',H,a[0],a[1]]+a[2:]; exec(src)
