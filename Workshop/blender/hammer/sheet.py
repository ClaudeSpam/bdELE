from PIL import Image
im=Image.new('RGB',(1600,1440))
for i,n in enumerate('abcdef'): im.paste(Image.open(f'v_{n}.png').convert('RGB').resize((800,480)),(i%2*800,i//2*480))
im.save('sheet.png')
