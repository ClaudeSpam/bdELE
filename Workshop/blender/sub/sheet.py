import sys; from PIL import Image
o,n,*f=sys.argv[1:]; n=int(n); I=[Image.open(x).convert('RGB').resize((1000,620)) for x in f]; r=-(-len(I)//n); s=Image.new('RGB',(1000*n,620*r)); [s.paste(im,(i%n*1000,i//n*620)) for i,im in enumerate(I)]; s.save(o)
