from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype("arial.ttf",26); o=Image.new("RGB",(1800,1680)); d=ImageDraw.Draw(o)
for i,(n,a) in enumerate([("Tug","Tow tractor, 3.8 m"),("Fire","Deck fire truck, 4.1 m"),("Crane","Crash crane, 10.9 m"),("Cart","Weapons trolley, 3.4 m"),("Power","Starting cart"),("Edge","Deck edge: walkway, net, rafts, aerial")]): o.paste(Image.open("v_"+n+".png").convert("RGB"),((i%2)*900,(i//2)*560)); d.text(((i%2)*900+24,(i//2)*560+18),a,(20,24,28),F)
o.save("sheet.png")
