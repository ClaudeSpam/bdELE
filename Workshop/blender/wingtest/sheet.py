from PIL import Image,ImageDraw,ImageFont
import os,sys
H='D:/KSP_Dev/blender/wingtest/'; W=['stormold','stormnew','facetold','facetnew']; N=['1. Stormhammer, old way','2. Stormhammer, new way','3a. Stealth wing, old way','3b. Stealth wing, new way']; F=ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf',30)
M=['grey','paint'] if len(sys.argv)<2 else sys.argv[1:]; s=Image.new('RGB',(1920,1200*len(M)))
for k,m in enumerate(M):
    for i,w in enumerate(W):
        f=f'{H}r_{w}_{m}.png'; x,y=i%2*960,i//2*600+k*1200
        if os.path.exists(f): s.paste(Image.open(f).convert('RGB'),(x,y))
        d=ImageDraw.Draw(s); d.rectangle((x,y,x+440,y+46),fill=(18,20,24)); d.text((x+14,y+7),N[i],font=F,fill=(240,240,240))
s.save(H+'sheet_'+'_'.join(M)+'.png')
