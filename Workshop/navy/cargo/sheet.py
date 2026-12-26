import sys; from PIL import Image
n=sys.argv[2:]; ims=[Image.open(f'v_{k}.png').convert('RGB') for k in n]; w,h=ims[0].size; c=2; s=Image.new('RGB',(w*c,h*((len(n)+1)//c))); [s.paste(i,(w*(k%c),h*(k//c))) for k,i in enumerate(ims)]; s.save(sys.argv[1],quality=88)
