"""Paints the one shared texture (grey; the game tints it with the player's colours) and its normal map. All original."""
import numpy as np,os
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter as G, distance_transform_edt as E
N=2048; here=os.path.dirname(os.path.abspath(__file__)); rng=np.random.default_rng(4)
yy,xx=np.mgrid[0:N,0:N]; V=1-(yy+.5)/N; U=(xx+.5)/N
def tileable(sx,sy): a=G(rng.standard_normal((N,N)).astype(np.float32),(sy,sx),mode='wrap'); return a/a.std()
col=np.full((N,N),.93,np.float32)+tileable(60,2.2)*.007+tileable(26,26)*.009+tileable(3,1)*.004
hgt=np.zeros((N,N),np.float32); spec=np.full((N,N),.28,np.float32)
def row(a,b): return (V>=a)&(V<b)
def put(mask,c=None,h=None,s=None):
    global col,hgt,spec
    if c is not None: col=np.where(mask,c,col)
    if h is not None: hgt=np.where(mask,h,hgt)
    if s is not None: spec=np.where(mask,s,spec)
def rivet(cx,cy,r,big=1):
    global col,hgt
    d=np.hypot((U-cx+.5)%1-.5,V-cy)/r; col-=.20*np.exp(-((d-1.15)/.28)**2)*big; col+=.05*(d<.8); hgt=np.maximum(hgt,np.sqrt(np.clip(1-d*d,0,1))*r*N*.5)
# joint with rivets: dark line at the low edge, worn light lip next to it
a,b=.76,.87; t=(V-a)/(b-a); m=(V>=a-.004)&(V<b+.004); w=tileable(14,3)*.012
col-=m*(.62*np.exp(-(np.clip(t,0,9)/.085)**4)+.13*np.exp(-np.clip(t,0,9)/.22)); col+=m*(.055*np.exp(-((t-.16+w)/.035)**2)); hgt-=m*5*np.exp(-(np.clip(t,0,9)/.09)**4)
for i in range(8): rivet((i+.5)/8,a+(b-a)*.52,.0085)
# holed fragment case
a,b=.635,.745
for j in range(2):
    for i in range(8):
        d=np.hypot((U-(i+.25+.5*j)/8+.5)%1-.5,V-(a+(b-a)*(.25+.5*j)))/.021; k=np.clip((1-d)/.09,0,1); col=col*(1-k)+.13*k; hgt-=k*7; col+=.05*np.exp(-((d-1.1)/.08)**2); col-=.12*np.exp(-((d-1.25)/.2)**2)*(1-k)
# heat-stained metal
m=row(.565,.625); t=(V-.57)/.05; put(m,c=np.clip(.50+.45*t+tileable(5,40)*.03,.2,1),s=.55)
m=row(.5,.56); put(m,c=.8+.12*np.sin(U*2*np.pi*32),s=.4)
def cellmask(c,pad=0): return (U>c[0]+pad)&(U<c[2]-pad)&(V>c[1]+pad)&(V<c[3]-pad)
def rr(c,pad,r): # signed distance to a rounded rectangle
    cx,cy=(c[0]+c[2])/2,(c[1]+c[3])/2; qx=np.abs(U-cx)-(c[2]-c[0])/2+pad+r; qy=np.abs(V-cy)-(c[3]-c[1])/2+pad+r; return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
low=V<.5
for c in((.01,.26,.24,.49),(.26,.26,.49,.49)):
    d=rr(c,.018,.02); m=cellmask(c); col-=m*(.60*np.exp(-(d/.0042)**2)+.13*np.exp(-np.abs(d)/.012)); col+=m*.05*np.exp(-((d+.008)/.003)**2); hgt-=m*6*np.exp(-(d/.0045)**2)
    for sx in(.045,.185):
        for sy in(.045,.185): rivet(c[0]+sx,c[1]+sy,.0085)
c=(.26,.26,.49,.49)
for i in range(5):
    y=c[1]+.075+i*.02; d=np.maximum(np.abs(U-.375)-.055,np.abs(V-y)-.0045); k=np.clip(-d/.0015,0,1); col=col*(1-k)+.16*k; hgt-=k*7
# fin skin: darker at the root, a rib line
c=(.01,.01,.24,.12); m=cellmask(c,-.004); t=np.clip((V-c[1])/.11,0,1); col-=m*(.20*np.exp(-t/.10)); 
for u in(.33,.66): d=np.abs(U-(c[0]+.23*u)); col-=m*.16*np.exp(-(d/.0015)**2)*(t>.12)*(t<.9)
# pictures: grey level is paint coverage, cut out by alpha test
alpha=np.ones((N,N),np.float32)
def stencil(c,draw):
    x0,x1=int(c[0]*N),int(c[2]*N); y0,y1=int((1-c[3])*N),int((1-c[1])*N); im=Image.new('L',(x1-x0,y1-y0),0); draw(ImageDraw.Draw(im),x1-x0,y1-y0); a=np.asarray(im,np.float32)/255; alpha[y0-12:y1+12,x0-12:x1+12]=0; alpha[y0:y1,x0:x1]=a; col[y0-12:y1+12,x0-12:x1+12]=.95; hgt[y0-12:y1+12,x0-12:x1+12]=0
F=lambda s:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',s)
def two(a,b):
    def f(d,w,h):
        d.text((w/2,h*.36),a,font=F(int(h*.50)),fill=255,anchor='mm'); d.text((w/2,h*.80),b,font=F(int(h*.22)),fill=255,anchor='mm')
    return f
def warn(d,w,h):
    d.polygon([(w*.5,h*.1),(w*.93,h*.86),(w*.07,h*.86)],fill=255); d.polygon([(w*.5,h*.22),(w*.83,h*.80),(w*.17,h*.80)],fill=0); d.rounded_rectangle((w*.465,h*.40,w*.535,h*.62),6,fill=255); d.ellipse((w*.46,h*.66,w*.54,h*.74),fill=255)
def arrow(d,w,h): d.polygon([(w*.5,h*.08),(w*.8,h*.42),(w*.6,h*.42),(w*.6,h*.92),(w*.4,h*.92),(w*.4,h*.42),(w*.2,h*.42)],fill=255)
stencil((.01,.135,.49,.245),two('FOUNDRY','THIS END IS THE LOUD END')); stencil((.51,.135,.99,.245),two('NO STEP','')); stencil((.76,.26,.99,.49),warn); stencil((.51,.26,.74,.49),arrow)
col=np.clip(col,0,1); g=G(hgt,.8,mode='wrap'); gy,gx=np.gradient(g); nx,ny=-gx*.8,gy*.8; q=np.sqrt(nx*nx+ny*ny+1)
Image.fromarray((np.dstack([col]*3+[np.clip(spec,0,1)])*255).astype(np.uint8),'RGBA').save(here+'/Skin.png')
Image.fromarray((alpha*255).astype(np.uint8)).save(here+'/Skin_cut.png')
Image.fromarray(((np.dstack([nx/q,ny/q,1/q])*.5+.5)*255).astype(np.uint8)).save(here+'/Skin_NRM.png'); print('ok')
