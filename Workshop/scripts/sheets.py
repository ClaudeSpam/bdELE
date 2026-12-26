from PIL import Image,ImageDraw
import glob,os
for d,w,h,c in(('silo',640,360,3),('uniform',400,400,5)):
    f=sorted(glob.glob(f'D:/KSP_Dev/shots/{d}/s[0-9]*.png' if d=='silo' else f'D:/KSP_Dev/shots/{d}/*.jpg'))
    if not f: print('none',d); continue
    s=Image.new('RGB',(c*w,-(-len(f)//c)*h)); D=ImageDraw.Draw(s)
    for i,p in enumerate(f): s.paste(Image.open(p).convert('RGB').resize((w,h)),(i%c*w,i//c*h)); D.text((i%c*w+5,i//c*h+5),os.path.basename(p),fill=(255,255,0))
    s.save(f'D:/KSP_Dev/shots/{d}_sheet.png')
