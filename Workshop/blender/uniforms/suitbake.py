# bakes position, direction and shade maps of the game's slim suit, on its own texture layout
import sys; sys.path[:0]=['D:/KSP_Dev/blender','D:/KSP_Dev/blender/uniforms']; import kit; from kit import *; from load import load; start(); d,o=load('kerbalEVASlimSuit',only=('body01','helmet01/helmet'))
for p,ob in o.items():
    n='body' if 'body' in p else 'helmet'; ob.data.materials.clear(); ob.data.materials.append(mat(n)); ob.name=n; ob.location=(0,0,0); OBJ[n]=[ob]
src=open('D:/KSP_Dev/blender/kit.py').read(); src=src[src.index('def finish'):]; src='\n'.join(l for l in src.split('\n') if 'smart_project' not in l); exec(src)
finish('suit',2048,'D:/KSP_Dev/blender/uniforms',samples=12,ao=.06,bevel=.002,away={'helmet':(0,0,2)},soft=2)
