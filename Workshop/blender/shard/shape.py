"""ELE Shard, master design. Metres; x right, y forward, z up; z=0 is the sharp edge that runs all round the aeroplane."""
import math
LEN_N=6.2; L=lambda t:(4.2*t,LEN_N-9.6*t,0); TE=.741
N=L(0); A_=L(.26); A=L(.5); T1=L(1); T2=(4.4,-4.75,0); K=(1.7,-4.75+2.7*TE,0); Q=(0,K[1]-1.7*TE,0)
W=(0,4.05,.60); C1=(.62,2.85,.74); CB=(.64,1.55,.96); P=(0,2.30,1.42); D=(0,.55,1.20); S1=(1.22,1.05,.86); S2=(1.22,-1.35,.66); R=(0,-2.35,.62)
def pz(a,b,c,x,y):
    u=[b[i]-a[i] for i in range(3)]; v=[c[i]-a[i] for i in range(3)]; n=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]); return a[2]-(n[0]*(x-a[0])+n[1]*(y-a[1]))/n[2]
B0=(1.78,.30,.36); B1=(4.08,-3.72); B1=(*B1,pz(A,T1,B0,*B1))
def end(z): c0=(1.78,-1.70,z); c=(4.16,-4.28); c1=(*c,pz(B0,B1,c0,*c)); return c0,c1,pz(c0,c1,K,T2[0],T2[1])
lo,hi=.02,.6
for _ in range(60):
    m=(lo+hi)/2; lo,hi=(m,hi) if (end(m)[2]>0)==(end(lo)[2]>0) else (lo,m)
C0,C1w,_=end(m)
BF=(0,3.6,-.36); U1=(1.0,2.75,-.50); U2=(1.0,-1.70,-.46)
TOP=[('skin',N,A_,W),('skin',W,A_,C1),('glass',W,C1,P),('glass',C1,CB,P),('skin',P,CB,D),('skin',C1,S1,CB),('skin',CB,S1,D),('skin',A_,S1,C1),('skin',A_,A,S1),('skin',D,S1,S2),('skin',D,S2,R),('skin',S1,A,B0),('skin',S1,B0,S2),('skin',B0,C0,S2),
     ('skin',A,T1,B1,B0),('skin',B0,B1,C1w,C0),('skin',C0,C1w,T2,K),('skin',T1,T2,C1w,B1),('skin',S2,C0,K),('skin',S2,K,Q),('skin',S2,Q,R)]
BOT=[('skin',N,BF,A_),('skin',A_,BF,U1),('skin',A_,U1,A),('skin',A,K,T2,T1),('skin',A,U1,U2),('skin',A,U2,K),('skin',K,U2,Q),('skin',BF,(0,U1[1],U1[2]),U1),('skin',(0,U1[1],U1[2]),(0,U2[1],U2[2]),U2,U1),('skin',(0,U2[1],U2[2]),Q,U2)]
TAIL=[(.40,-2.35,.40),(.36,-3.45,.05),(1.56,-5.25,1.42),(1.62,-4.45,1.42)]; GND=-1.35; NW=(0,4.15,.24); MW=(1.42,.45,.32); BAY=(2.70,-1.05,.62)
# ---- numbers
half=[(0,LEN_N),T1[:2],T2[:2],K[:2],Q[:2]]
def chord(x):
    ys=[]
    for a,b in zip(half,half[1:]):
        if min(a[0],b[0])<=x<=max(a[0],b[0]) and a[0]!=b[0]: ys.append(a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0]))
    return max(ys),min(ys)
n=400; S=M=c2=0
for i in range(n):
    x=(i+.5)*4.2/n; a,b=chord(x); c=a-b; S+=c; c2+=c*c; M+=c*(a-.25*c)
AREA=2*S*4.2/n; AT=2*1.22*.95; AC=(M/S*AREA+AT*-3.75)/(AREA+AT); MAC=c2/S; COM=AC+.05*MAC
if __name__=='__main__':
    span=2*T2[0]; length=LEN_N-min(TAIL[2][1],T2[1]); h=TAIL[2][2]-GND; comz=.15-GND
    print(f'length {length:.1f} span {span:.1f} height {h:.2f} ratio {span/length:.2f} area {AREA:.1f} MAC {MAC:.2f} lift centre {AC:.2f} balance {COM:.2f}'); print(f'nose edge sweep {math.degrees(math.atan(9.6/4.2)):.0f} rear {math.degrees(math.atan(TE)):.0f}')
    print('tip back',round(math.degrees(math.atan((COM-MW[1])/comz)),1),'tail strike',round(min(math.degrees(math.atan2(z-GND,MW[1]-y)) for x,y,z in [Q,T2,TAIL[2],TAIL[1]]),1),'nose wheel load %',round(100*(COM-MW[1])/(NW[1]-MW[1]),1),'track/height',round(2*MW[0]/comz,2)); print('wing load at 11 t',round(11000/AREA),'kg/m2; C0z',round(C0[2],3),'B1z',round(B1[2],3))
