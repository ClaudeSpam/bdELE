from PIL import Image; H='D:/KSP_Dev/blender/thunder/'
im=Image.new('RGB',(2000,1200)); [im.paste(Image.open(H+f'v_{n}.png'),((i%2)*1000,(i//2)*600)) for i,n in enumerate('abcd')]; im.save(H+'sheet.png')
