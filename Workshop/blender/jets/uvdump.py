import bpy,sys,numpy as np; pl=sys.argv[sys.argv.index('--')+1]; H=f'D:/KSP_Dev/blender/{pl}/'; bpy.ops.wm.open_mainfile(filepath=H+pl+'.blend'); D={}
for o in bpy.data.objects:
    if o.type!='MESH' or o.name=='Body': continue
    n=len(o.data.loops); u=np.empty(n*2,np.float32); o.data.uv_layers.active.data.foreach_get('uv',u); s=np.empty(len(o.data.polygons),np.int32); o.data.polygons.foreach_get('loop_start',s); c=np.empty(len(s),np.int32); o.data.polygons.foreach_get('loop_total',c); assert (c==3).all(); D[o.name]=u.reshape(-1,2)[(s[:,None]+np.arange(3)).ravel()].reshape(-1,3,2)
np.savez(H+'uv.npz',**D); print('UV ok',len(D))
