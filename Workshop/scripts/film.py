import bpy,glob,sys
sc=bpy.context.scene; ed=sc.sequence_editor_create(); fs=sorted(glob.glob('D:/KSP_Dev/shots2/film/'+sys.argv[-2]+'*.jpg')); S=ed.strips if hasattr(ed,'strips') else ed.sequences
s=S.new_image('f',fs[0],1,1)
for f in fs[1:]: s.elements.append(f.replace(chr(92),'/').split('/')[-1])
sc.frame_start=1; sc.frame_end=len(fs); sc.render.fps=20; sc.render.resolution_x=960; sc.render.resolution_y=540; sc.view_settings.view_transform='Standard'
r=sc.render.image_settings
if hasattr(r,'media_type'): r.media_type='VIDEO'
r.file_format='FFMPEG'; sc.render.ffmpeg.format='MPEG4'; sc.render.ffmpeg.codec='H264'; sc.render.ffmpeg.constant_rate_factor='HIGH'; sc.render.filepath=sys.argv[-1]; bpy.ops.render.render(animation=True); print('FILM',len(fs))
