"""Writes KSP .mu models (version 5) from Blender objects. Blender x,y,z -> KSP x,z,y."""
import struct,math
class Mu:
    def __init__(s,name): s.b=bytearray(); s.I(76543,5); s.S(name)
    def I(s,*v): s.b+=struct.pack('<%di'%len(v),*v)
    def F(s,*v): s.b+=struct.pack('<%df'%len(v),*v)
    def B(s,*v): s.b+=bytes(v)
    def S(s,t):
        t=t.encode(); n=len(t)
        while n>127: s.B(n&127|128); n>>=7
        s.B(n); s.b+=t
    def begin(s,name,pos=(0,0,0),rot=(0,0,0,1),root=False,layer=0):
        if not root: s.I(0)
        s.S(name); s.F(*pos); s.F(*rot); s.F(1,1,1); s.I(24); s.S('Untagged'); s.I(layer)
    def end(s): s.I(1)
    def mesh(s,me):
        me.calc_loop_triangles(); me.calc_tangents(); uv=me.uv_layers.active.data; idx={};v=[];tri=[]
        for t in me.loop_triangles:
            q=[]
            for li in t.loops:
                l=me.loops[li]; c=me.vertices[l.vertex_index].co; n=l.normal; g=l.tangent; w=uv[li].uv
                k=(l.vertex_index,)+tuple(round(a,4) for a in(*w,*n,*g,l.bitangent_sign))
                if k not in idx: idx[k]=len(v); v.append(((c.x,c.z,c.y),tuple(w),(n.x,n.z,n.y),(g.x,g.z,g.y,-l.bitangent_sign)))
                q.append(idx[k])
            tri+=[q[0],q[2],q[1]]
        assert len(v)<65000
        s.I(7,13,len(v),1)
        for sec,i in((14,0),(15,1),(17,2),(18,3)):
            s.I(sec); [s.F(*a[i]) for a in v]
        s.I(19,len(tri)); s.I(*tri); s.I(22); s.I(8); s.B(1,1); s.I(1,0)
        return len(tri)//3
    def spin(s,clip,parts,dur,n=24):
        """parts: path -> (start,end) degrees about the up axis; eased."""
        s.I(2,1); s.S(clip); s.F(*[0]*6); s.I(0,4*len(parts))
        for path,(a,b) in parts.items():
            ang=lambda t:math.radians(a+(b-a)*(lambda u:u*u*(3-2*u))(min(1,max(0,t/dur))))/2
            for prop,f in(('x',lambda t:0),('y',lambda t:math.sin(ang(t))),('z',lambda t:0),('w',lambda t:math.cos(ang(t)))):
                s.S(path); s.S('m_LocalRotation.'+prop); s.I(0,8,8,n+1)
                for i in range(n+1):
                    t=dur*i/n; d=(f(t+1e-3)-f(t-1e-3))/2e-3; s.F(t,f(t),d,d); s.I(0)
        s.S(clip); s.B(0)
