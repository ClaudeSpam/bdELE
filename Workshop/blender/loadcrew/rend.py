import bpy,sys
a=sys.argv[sys.argv.index('--')+1:]; sc=bpy.context.scene; sc.render.image_settings.file_format='JPEG'; sc.render.image_settings.quality=92
fr=[int(x) for x in a[1].split(',')] if a[0]=='pick' else range(int(a[0]),401,int(a[1]))
for f in fr:
    sc.frame_set(f); m=[k for k in sorted(sc.timeline_markers,key=lambda k:k.frame) if k.frame<=f]; sc.camera=m[-1].camera; sc.render.filepath=f'D:/KSP_Dev/blender/loadcrew/{"t" if a[0]=="pick" else "f"}/{f:04d}.jpg'; bpy.ops.render.render(write_still=True)
