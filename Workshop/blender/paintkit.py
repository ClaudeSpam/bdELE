"""Stock-style painter: flat colours, soft dark bevels at edges and joints, light worn rims, faint brushing. Works on the maps kit.py bakes."""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as G, map_coordinates
class Paint:
    def __init__(s,path,palette,seed=1):
        z=np.load(path); s.p,s.n,s.bev=[z[k].astype(np.float32) for k in('pos','nrm','bev')]; s.ao=z['ao'][...,0].astype(np.float32); s.names=[str(x) for x in z['ids']]
        s.N=s.p.shape[0]; s.id=np.rint(z['id'][...,0].astype(np.float32)).astype(int)-1; s.valid=s.id>=0; s.rng=np.random.default_rng(seed)
        s.c=np.zeros((s.N,s.N,3),np.float32)+.4; s.sp=np.full((s.N,s.N),.2,np.float32); s.line=np.zeros((s.N,s.N),np.float32); s.riv=np.zeros((s.N,s.N),np.float32); s.glow=np.zeros((s.N,s.N,3),np.float32)
        s.wear=np.zeros((s.N,s.N),np.float32); s.x,s.y,s.z=[s.p[...,i] for i in range(3)]
        for i,n in enumerate(s.names):
            col,spec,wear=palette[n]; m=s.id==i; s.c[m]=np.array(col)/255; s.sp[m]=spec; s.wear[m]=wear
    def is_(s,*names): return np.isin(s.id,[s.names.index(n) for n in names if n in s.names])
    def noise(s,f,seed=0,oct=2):
        """3D value noise so it runs across seams."""
        o=0
        for k in range(oct):
            g=np.random.default_rng(seed+k).random((24,24,24)).astype(np.float32); q=[(s.p[...,i]*(f[i] if np.ndim(f) else f)*2**k+7)%23 for i in range(3)]; o=o+map_coordinates(g,q,order=1,mode='wrap')/2**k
        return o/(2-2**(1-oct))-.5
    def seam(s,axis,at,where=True,w=.006):
        """A panel joint on the plane axis=at."""
        d=np.abs(s.p[...,axis]-at); s.line=np.maximum(s.line,np.clip(1.3-d/w,0,1)*(np.abs(s.n[...,axis])<.8)*where*s.valid)
    def rect(s,ax,lo,hi,where=True,w=.006):
        """Outline of a rectangle in the plane of two axes."""
        a,b=s.p[...,ax[0]],s.p[...,ax[1]]; d=np.maximum(np.maximum(lo[0]-a,a-hi[0]),np.maximum(lo[1]-b,b-hi[1])); s.line=np.maximum(s.line,np.clip(1.3-np.abs(d)/w,0,1)*where*s.valid)
    def rivet(s,pts,r=.011,where=True):
        for q in pts: d=np.linalg.norm(s.p-np.array(q,np.float32),axis=2); s.riv=np.maximum(s.riv,np.clip(1.5-d/r,0,1)*where*s.valid)
    def fill(s,where,col,spec=None): m=where&s.valid; s.c[m]=np.array(col)/255; s.sp[m]=spec if spec is not None else s.sp[m]
    def text(s,t,c,u,v,h,col,where=True,glow=0):
        """Writes t centred on 3D point c; u is its reading direction, v is up, h the letter height."""
        from PIL import ImageFont,ImageDraw
        f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',64); w=int(f.getlength(t))+8; im=Image.new('L',(w,80),0); ImageDraw.Draw(im).text((4,4),t,font=f,fill=255); im=np.asarray(im).astype(np.float32)/255
        c,u,v=[np.array(q,np.float32) for q in(c,u,v)]; u/=np.linalg.norm(u); v/=np.linalg.norm(v); d=s.p-c; k=46/h; a=d@u*k+w/2; b=40-d@v*k; o=np.abs(d@np.cross(u,v))
        m=map_coordinates(im,[b,a],order=1,cval=0)*(o<.03)*where*s.valid; s.c=s.c*(1-m[...,None])+np.array(col,np.float32)/255*m[...,None]
        if glow: s.glow=np.maximum(s.glow,m[...,None]*np.array(col)/255*glow)
    def done(s,out,brush=.035,ao=.6,dirt=None):
        tilt=np.clip(np.hypot(s.bev[...,0]*2-1,s.bev[...,1]*2-1)*1.5,0,1)*s.valid
        br=s.noise((3,14,3),1)*.6+s.noise(5,5)*.6; blot=s.noise(9,11,3)
        c=s.c*(1+br*brush*2)[...,None]; soft=np.clip(G(s.line,3)*2.2,0,1)
        c*=(1-.28*soft-.62*s.line)[...,None]; c+=(.13*np.clip(np.roll(s.line,(2,2),(0,1))-s.line,0,1))[...,None]
        c*=(1-.25*np.clip(G(s.riv,2)*2,0,1))[...,None]; c+=(.16*s.riv)[...,None]
        w=np.clip(tilt*1.3-.25+blot*.7,0,1)*s.wear; c=c*(1-w[...,None])+np.clip(c*.45+.5,0,1)*w[...,None]
        a=np.clip(s.ao,0,1); c*=(1-ao+ao*a)[...,None]
        if dirt is not None: d=np.clip(dirt*(1+blot*1.6),0,.75)[...,None]; c=c*(1-d)+np.array((.33,.29,.24))*d
        sp=np.clip(s.sp*(1+br*.3)*(1-.6*s.line)*(.5+.5*a),.01,1)
        Image.fromarray((np.dstack([np.clip(c,0,1),sp])*255).astype(np.uint8),'RGBA').save(out+'.png')
        h=G(-s.line+s.riv*.9,.8); gy,gx=np.gradient(h); nx=(s.bev[...,0]*2-1)*s.valid-gx*1.8; ny=(s.bev[...,1]*2-1)*s.valid+gy*1.8; q=np.sqrt(nx*nx+ny*ny+1)
        Image.fromarray(((np.dstack([nx/q,ny/q,1/q])*.5+.5)*255).astype(np.uint8)).save(out+'_NRM.png'); dds(out)
        if s.glow.any(): Image.fromarray((np.dstack([np.clip(s.glow,0,1),np.ones((s.N,s.N))])*255).astype(np.uint8),'RGBA').save(out+'_GLOW.png'); save_dds(out+'_GLOW.png',out+'_GLOW.dds')
import io,struct
def write_dds(arr,name):
    im=Image.fromarray(arr[::-1].copy(),'RGBA'); blobs=[];n=0
    while 1:
        w,h=im.size; p=Image.new('RGBA',(max(4,w),max(4,h))); p.paste(im.resize(p.size) if p.size!=im.size else im)
        f=io.BytesIO(); p.save(f,'DDS',pixel_format='DXT5'); b=f.getvalue()
        if n==0: head=bytearray(b[:128])
        blobs.append(b[128:128+p.size[0]*p.size[1]]); n+=1
        if w==1 and h==1: break
        im=Image.merge("RGBA",[c.resize((max(1,w//2),max(1,h//2)),Image.BOX) for c in im.split()])   # each channel alone: Pillow would weigh colour by the shine in alpha
    struct.pack_into('<I',head,8,0x1|0x2|0x4|0x1000|0x20000|0x80000); struct.pack_into('<I',head,20,arr.shape[0]*arr.shape[1]); struct.pack_into('<I',head,28,n)
    struct.pack_into('<I',head,108,0x1000|0x400000|0x8)
    assert head[84:88]==b'DXT5',head[84:88]; open(name,'wb').write(bytes(head)+b''.join(blobs))
def save_dds(png,name): write_dds(np.asarray(Image.open(png).convert('RGBA')),name)
def dds(out):
    save_dds(out+'.png',out+'.dds'); q=np.asarray(Image.open(out+'_NRM.png')); write_dds(np.dstack([np.full(q.shape[:2],255,np.uint8),q[...,1],q[...,1],q[...,0]]),out+'_NRM.dds')
