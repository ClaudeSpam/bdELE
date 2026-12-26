"""Smaller glow and bump maps for the big sheets: glow is only lamps, bump needs half the size. Args: folder, name:colour:bump:glow ..."""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; from PIL import Image
D=sys.argv[1]
for a in sys.argv[2:]:
    n,b,g=a.split(':'); 
    q=Image.open(f'{D}/{n}_NRM.png').convert('RGB'); q=np.asarray(q.resize((int(b),)*2,Image.LANCZOS)); write_dds(np.dstack([np.full(q.shape[:2],255,np.uint8),q[...,1],q[...,1],q[...,0]]),f'{D}/{n}_NRM.dds')
    f=f'{D}/{n}_GLOW.png'
    if os.path.exists(f): write_dds(np.asarray(Image.open(f).convert('RGBA').resize((int(g),)*2,Image.LANCZOS)),f'{D}/{n}_GLOW.dds')
    print(n,b,g)
