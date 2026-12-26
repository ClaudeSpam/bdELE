from PIL import Image,ImageDraw,ImageFont
f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',44); d='D:/KSP_Dev/blender/fighter/'
S=Image.new('RGB',(2200,2040))
for c,v in enumerate(('light','dark')):
    for r,n in enumerate('bac'): S.paste(Image.open(f'{d}{v}_{n}.png').convert('RGB'),(c*1100,r*680))
D=ImageDraw.Draw(S)
for c,t in enumerate(('A: Stealth grey','B: Night black')): D.rectangle((c*1100,0,c*1100+420,66),fill=(20,22,26)); D.text((c*1100+16,8),t,font=f,fill='white')
S.save(d+'kestrel_stealth.png')
