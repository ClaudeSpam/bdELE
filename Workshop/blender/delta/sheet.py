from PIL import Image,ImageDraw,ImageFont
F=lambda s:ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',s); T=('1  Canard delta','2  Stealth delta','3  Cranked arrow')
S=Image.new('RGB',(1920,60+420+420+300+300),(225,229,234)); d=ImageDraw.Draw(S)
for i in range(3):
    d.text((i*640+24,8),T[i],font=F(34),fill=(30,34,40)); y=60
    for n,h in(('hero',420),('top',420),('front',300),('side',300)): im=Image.open(f'o{i+1}_{n}.png').convert('RGB'); im=im.crop((0,(420-h)//2,640,(420+h)//2)); S.paste(im,(i*640,y)); y+=h
S.save('delta_options.png')
