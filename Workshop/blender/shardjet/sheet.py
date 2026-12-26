import sys; from PIL import Image
L=sys.argv[1]; n=(len(L)+1)//2; im=Image.new('RGB',(1800,540*n))
for i,k in enumerate(L): im.paste(Image.open(f'v_{k}.png').convert('RGB').resize((900,540)),(i%2*900,i//2*540))
im.save('sheet.png')
