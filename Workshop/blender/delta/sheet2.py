from PIL import Image,ImageDraw,ImageFont
F=lambda s:ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',s); T=('4  Swept wing','5  Stealth trapezoid','6  Forward swept','7  Swing wing')
S=Image.new('RGB',(2560,60+420+420+300+300),(225,229,234)); d=ImageDraw.Draw(S)
for i in range(4):
    d.text((i*640+24,8),T[i],font=F(34),fill=(30,34,40)); y=60
    for n,h in(('hero',420),('top',420),('front',300),('side',300)): im=Image.open(f'p{i+1}_{n}.png').convert('RGB'); im=im.crop((0,(420-h)//2,640,(420+h)//2)); S.paste(im,(i*640,y)); y+=h
S.save('shape_options.png')
