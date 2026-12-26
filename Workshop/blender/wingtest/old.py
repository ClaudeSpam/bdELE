"""Old way: exactly last night's functions (slices of surf + slab root + boxes)."""
import sys,bpy,bmesh,math; sys.path[:0]=['D:/KSP_Dev/blender/hammer','D:/KSP_Dev/blender']; from kit import *
C=lambda a,b,t:a+(b-a)*t
T_=open('D:/KSP_Dev/blender/thunder/build.py').read(); cut=lambda a,b:exec(T_[T_.index(a):T_.index(b,T_.index(a))],globals()); cut('def face(','U=[i/12'); cut('def air(','D=dict(')
def faceted_old():
    WP=[(0,3.0,-2.05),(3.9,-3.05,-4.6)]; WA=(0,0,0); WT=.42
    surf('Wing',WP,WT,0,.07,0,3.9,'edge',WA,n=8,m=3); surf('Wing',WP,WT,.07,.82,0,3.9,'wing',WA,n=8,m=8,gap=0); surf('Wing',WP,WT,.82,1,0,.25,'wing',WA,n=1,m=3); surf('Flap',WP,WT,.82,1,.25,3.5,'wing',WA,n=6,m=3); surf('Wing',WP,WT,.82,1,3.5,3.9,'wing',WA,n=1,m=3)
    P=[(-1.35,4.7),(0,3.0),(.12,2.6),(.12,-1.9),(0,-2.05),(-1.35,-2.75)]; h=lambda x:.27 if x>-.5 else .50; b=bmesh.new(); tp=[b.verts.new((x,y,h(x))) for x,y in P]; bt=[b.verts.new((x,y,-.2)) for x,y in P]; md=[b.verts.new((x+.05,y,0)) for x,y in P]
    for i in range(len(P)-1): b.faces.new((tp[i],tp[i+1],md[i+1],md[i])); b.faces.new((md[i],md[i+1],bt[i+1],bt[i]))
    b.faces.new(tp); b.faces.new(bt[::-1]); bmesh.ops.recalc_face_normals(b,faces=b.faces[:]); add('Body',b,'body',sharp=28); box('Wing',(3.95,-3.9,0),(.05,.4,.05),'lamp',.015)
