import sys; sys.path.insert(0,'D:/KSP_Dev/blender'); import numpy as np; from PIL import Image; from paintkit import save_dds
r=lambda t:np.asarray(Image.open(f'b_{t}.png').convert('RGB')).astype(np.float32)/255
c=r('col')*(.62+.38*r('ao')[...,:1]); Image.fromarray((np.dstack([c,r('spec')[...,0]])*255).round().astype(np.uint8),'RGBA').save('ShipMissiles.png'); save_dds('ShipMissiles.png',sys.argv[1]+'/ShipMissiles.dds'); print('sheet',c.mean())
