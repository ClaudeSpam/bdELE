"""Paints one vehicle in one colour. args: name Sand|Grey|Olive"""
import sys,os,numpy as np; H=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[H+'/..']; from paintkit import *; W,CW=sys.argv[1:3]
C=dict(Sand=((196,178,142),(186,167,131),(150,137,110)),Grey=((92,98,104),(84,90,96),(66,71,76)),Olive=((104,112,80),(97,105,75),(76,82,58)))[CW]
if W=='squadgear': PAL=dict(helmet=((92,98,74),.08,.25),strap=((52,54,48),.06,.2),vest=((112,104,80),.05,.2),pouch=((98,92,70),.05,.2),steel=((46,48,50),.35,.4),gun=((58,60,58),.2,.4),lens=((40,110,150),.95,0),dark=((30,31,33),.3,.3),band=((232,230,222),.1,.1),mark=((196,42,34),.2,.1),suit=((84,90,66),.05,.2),pocket=((98,92,70),.05,.2),flap=((90,84,64),.05,.2),zip=((60,60,58),.3,.3),radio=((40,42,42),.2,.3),panel=((86,82,62),.05,.2))
else: PAL=dict(body=(C[0],.16,.45),plate=(C[1],.16,.5),low=(C[2],.18,.5),dark=((48,50,53),.12,.45),metal=((146,149,150),.4,.6),glass=((26,36,44),.95,0),light=((246,242,224),.8,0),mark=((214,128,34),.25,.3),tyre=((44,45,46),.05,.25),rubber=((44,45,46),.05,.25),track=((86,84,82),.35,.7),gun=((62,65,68),.4,.6),lens=((40,130,190),.95,0),seat=((74,80,66),.06,.2),inner=((176,182,172),.14,.3),wood=((146,114,76),.1,.3))
class Pal(dict):
    def __missing__(s,k): return s[k.split('.')[0]]
P=Paint(H+f'/{W}_maps.npz',Pal(PAL)); P.is_=lambda*n:np.isin(P.id,[i for i,q in enumerate(P.names) if q.split('.')[0] in n]); x,y,z=P.x,P.y,P.z; far=x>10; N=np.abs(P.n); col_=P.is_('body','plate','low')&~far
if W=='squadgear':
    m=P.is_('helmet','vest','pouch'); n=P.noise((.09,.09,.09),5,1); n2=P.noise((.07,.08,.07),17,1); P.fill(m&(n>.16),(70,78,54)); P.fill(m&(n2>.22)&(n<.1),(134,122,92)); P.done(H+'/SquadGear',ao=.6)
else:
    n1=P.noise((1.2,.8,1.4),21,1)
    if CW=='Olive': P.fill(col_&(n1>.12),(78,88,60)); P.fill(col_&(P.noise((1.1,.8,1.4),57,1)>.18)&(n1<.1),(150,140,104))
    ink=(44,46,48) if CW!='Grey' else (206,210,212); sd=N[...,0]>.6; num=dict(ifv='31',arty='52',scout='14',engineer='88',rockets='65')[W]; at=dict(ifv=(1.67,-2.95,1.12),arty=(1.70,-2.95,1.06),scout=(1.08,-1.95,1.02),engineer=(1.70,-3.05,1.06),rockets=(.98,1.18,1.50))[W]
    for s in(1,-1): P.text(num,(s*at[0],at[1],at[2]),(0,s*1.,0),(0,0,1),.20 if W!='scout' else .14,ink,sd&~far&(P.is_('body','plate')))
    if W=='engineer':
        e=P.is_('plate','low')&(y>3.93)&(N[...,1]>.4)&(z>.80); P.fill(e&(((x+z)/.36%1)<.5),(218,170,34)); P.fill(e&(((x+z)/.36%1)>=.5),(34,35,37)); hk=P.is_('mark')&(y>4); P.fill(hk&((z/.12%1)<.5),(34,35,37))
    if W=='rockets': P.seam(1,-1.9,P.is_('body')&(N[...,1]<.5)&(y<-.5)&(z>1.8))
    P.glow[P.is_('light')]=(1,.95,.8); r=P.is_('mark')&(y<-1.9)&~far&(N[...,1]>.5)&(z<1.75); P.fill(r,(170,30,24)); P.glow[r]=(.9,.12,.08); P.glow[P.is_('lens')]=(.05,.22,.34)
    dirt=np.where(far,.20,np.clip((1.25-z)/.9,0,1)**1.4*.45)*(~P.is_('glass','light','lens','inner','seat')); name=dict(ifv='Carrier',arty='Artillery',scout='Scout',engineer='Engineer',rockets='Rockets')[W]; P.done(H+f"/{name}{'' if CW=='Sand' else CW}",dirt=dirt)
print('PAINT ok',W,CW)
