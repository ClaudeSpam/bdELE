from PIL import Image
S=Image.new('RGB',(2140,1000)); a=Image.open('t_Lifter.png').convert('RGB'); S.paste(a.resize((680,987)),(0,0))
for i,n in enumerate(['Eye','Radar','Relay','Nav','Watch','Scout']): S.paste(Image.open(f't_{n}.png').convert('RGB').resize((484,429)),(686+(i%3)*486,(i//3)*500))
S.save('sheet.jpg',quality=90)
