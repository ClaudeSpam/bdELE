from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype("arial.ttf",26); f=ImageFont.truetype("arial.ttf",19); o=Image.new("RGB",(1800,2160),(150,157,164)); d=ImageDraw.Draw(o)
T=[("Eye","Eye: picture satellite","5.3 m tall, 8.4 m span"),("Radar","Radar: sees through cloud and at night","9.5 m radar face"),("Relay","Relay: links units beyond the horizon","5.2 m umbrella dish, 13.5 m span"),("Nav","Nav: position signal","12 spiral aerials, 9.4 m span"),("Watch","Watch: launch warning","heat telescope on a gimbal, 10.5 m span"),("Scout","Scout: small inspector","cameras and jets, 4.7 m span")]
for i,(n,a,b) in enumerate(T):
    x,y=(i%2)*900,(i//2)*500; o.paste(Image.open("v_"+n+".png").convert("RGB").crop((0,60,900,560)),(x,y)); d.text((x+24,y+18),a,(20,24,28),F); d.text((x+24,y+50),b,(45,50,56),f)
o.paste(Image.open("v_shut.png").convert("RGB"),(0,1510)); d.text((24,1524),"Folded for launch: all fit the satellite lifter's bay",(20,24,28),F); o.save("sheet.png")
