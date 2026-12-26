"""arg: Lifter or a satellite"""
import sys; sys.path.insert(0,'D:/KSP_Dev/blender'); from paintkit import *; W=sys.argv[1]; H='D:/KSP_Dev/blender/space'
pal={'skin grey':((212,214,212),.30,.25),'panel':((92,97,102),.25,.5),'panel grey':((104,109,114),.25,.45),'steel':((150,153,156),.55,.4),'bright steel':((196,199,202),.8,.2),'nozzle':((86,80,75),.6,.35),'heat tiles':((38,39,42),.08,.0),'inside':((168,176,166),.15,.2),'inside dark':((116,124,114),.12,.2),'dark':((30,32,35),.12,.2),
 'white':((205,207,206),.2,.2),'lamp':((255,246,225),.4,0),'sat foil':((188,152,86),.75,.0),'sat white':((216,218,217),.28,.15),'sat cells':((22,28,62),.7,.0),'sat lens':((14,18,34),.9,0)}
if W in('Eye','Watch'): pal['sat foil']=((58,59,63),.55,.0)      # black blankets keep stray light out of a telescope
z=np.load(f'{H}/{W}_maps.npz'); ids=[str(i) for i in z['ids']]; miss=[i for i in ids if i not in pal]; print(W,ids,'MISSING' if miss else '',miss)
for i in miss: pal[i]=((140,146,142),.2,.2)
p=Paint(f'{H}/{W}_maps.npz',pal,5)
if W=='Lifter':
    r=np.hypot(p.x,p.y); a=np.degrees(np.arctan2(p.y,p.x)); hull=(p.is_('skin grey'))&(r>1.80)&(r<2.03)&(p.x<4)&(p.z>4.2)&(p.z<23)
    for lo,hi,o in((4.45,7.3,0),(7.3,10.1,30),(10.1,12.9,0),(12.9,14.7,30)):       # sheet joints between the weld rings, staggered from ring to ring
        for k in range(6): d=np.abs((a-(o+15+60*k)+180)%360-180)*np.pi/180*1.875; p.line=np.maximum(p.line,np.clip(1.3-d/.006,0,1)*hull*(p.z>lo)*(p.z<hi)*.7)
    p.fill(hull&(p.z>14.72)&(p.z<17.0),(58,62,67),.2); p.fill(hull&(p.z>22.80),(212,214,212),.3); p.fill(hull&(p.z>17.05)&(p.z<17.16),(200,92,30),.3)
    f=lambda t,ang,zt,h,col:None
    from PIL import ImageFont,ImageDraw
    def up(t,ang,zc,h,col):          # letters one below another wrapped round the hull
        F=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',120); im=Image.new('L',(120,130*len(t)),0); d_=ImageDraw.Draw(im); [d_.text((60,130*i+4),c,font=F,fill=255,anchor='ma') for i,c in enumerate(t)]; im=np.asarray(im).astype(np.float32)/255; k=90/h
        s=((a-ang+180)%360-180)*np.pi/180*1.875; m=map_coordinates(im,[im.shape[0]/2-(p.z-zc)*k,60+s*k],order=1,cval=0)*hull; p.c[:]=p.c*(1-m[...,None])+np.array(col,np.float32)/255*m[...,None]
    up('ELE',-90,11.4,.95,(44,48,54)); up('ELE',90,11.4,.95,(44,48,54))
    warm=np.clip((3.3-p.z)/1.0,0,1)*p.is_('heat tiles')
else:
    # gentle differences between blanket panels so the foil does not look like one sheet
    if 'sat foil' in ids: m=p.is_('sat foil'); n=p.noise(3.1,7,2); p.c[m]*=(1+.22*n[m])[:,None]; p.sp[m]=np.clip(p.sp[m]*(1+.5*n[m]),0,1)
    if 'sat cells' in ids: m=p.is_('sat cells'); n=p.noise(1.3,9,1); p.c[m]*=(1+.30*n[m])[:,None]
p.done(f'{H}/Space{W}',.02 if W!='Lifter' else .03,.55)
if W!='Lifter':
    q=np.asarray(Image.open(f'{H}/Space{W}_NRM.png').resize((1024,1024),Image.BOX)); write_dds(np.dstack([np.full(q.shape[:2],255,np.uint8),q[...,1],q[...,1],q[...,0]]),f'{H}/Space{W}_NRM.dds')
print('PAINTED',W)
