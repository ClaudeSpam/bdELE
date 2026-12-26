"""Base textures again from the painted PNGs, every colour channel scaled on its own (Pillow multiplies by alpha otherwise, which spoils colours where the shine is low)."""
import sys,numpy as np; H='D:/KSP_Dev/navy/base'; sys.path.insert(0,H+'/../../blender'); import paintkit as K
from PIL import Image
class Safe:
    def __getattr__(s,n): return getattr(Image,n)
    def fromarray(s,a,*m):
        im=Image.fromarray(a,*m); return Wrap(im) if im.mode=='RGBA' else im
class Wrap:
    def __init__(s,im): s.im=im
    size=property(lambda s:s.im.size)
    def resize(s,z,f=Image.BOX): return Wrap(Image.merge('RGBA',[c.resize(z,f) for c in s.im.split()]))
def write(arr,name):
    old=K.Image; K.Image=Safe()
    P=Image.Image.paste
    try:
        Image.Image.paste=lambda s,im,*a,**k:P(s,im.im if isinstance(im,Wrap) else im,*a,**k); K.write_dds(arr,name)
    finally: K.Image=old; Image.Image.paste=P
which=sys.argv[1]
if which=='NRM': q=np.asarray(Image.open(H+'/Base_NRM.png')); write(np.dstack([np.full(q.shape[:2],255,np.uint8),q[...,1],q[...,1],q[...,0]]),H+'/Base_NRM.dds')
else: write(np.asarray(Image.open(H+'/Base.png').convert('RGBA')),H+'/Base.dds')
