"""ELE Umbra stealth bomber: every size, in metres. x right, y forward, z up."""
import math
M=.65; NOSE=6.2; XJ=4.6; TIPX=14.0; XC=11.62          # edge slope, nose, body|wing joint, wing tip
TE=[(0,-5.0),(2.6,-3.31),(4.6,-4.61),(8.2,-2.27),(XC,-4.493),(TIPX,-2.9)]
GND=-1.78
BX0,BX1,BY0,BY1,BZ=.10,1.16,2.35,-2.65,.30            # bomb bays: inner and outer side, front, back, roof
RX,RYS=(.37,.89),(1.12,-1.42)                         # weapon mounts: across, along
MP,MW,MR=(1.82,-1.40,-.10),(1.82,-1.40,GND+.36),.36
NP,NW,NR=(0,3.05,-.10),(0,3.05,GND+.17),.27
GZ=-.72; ORG=(0,2.75,.42)                             # gear part centre height; body part origin (fits the cockpit)
EN=2.72                                               # engine centre line
le=lambda x:NOSE-M*abs(x)
def te(x):
    x=abs(x)
    for a,b in zip(TE,TE[1:]):
        if x<=b[0]+1e-9: return a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0])
    return TE[-1][1]
def tab(t,x):
    for a,b in zip(t,t[1:]):
        if x<=b[0]: u=(x-a[0])/(b[0]-a[0]); u=u*u*(3-2*u); return a[1]+(b[1]-a[1])*u
    return t[-1][1]
TOP=[(0,.90),(1.3,.80),(2.7,.62),(4.6,.40),(8.2,.21),(14,.07)]; BOT=[(0,.62),(1.3,.60),(2.7,.48),(4.6,.30),(8.2,.13),(14,.05)]
sm=lambda u:(lambda u:u*u*(3-2*u))(max(0,min(1,u)))
def frac(x,y): return max(0,min(1,(le(x)-y)/max(1e-6,le(x)-te(x))))
def camber(x): return .10*sm(abs(x)/5)+.018*max(0,abs(x)-4.6)
def up(x,y):
    f=frac(x,y); a=abs(x); s=(f**.62*(1-f)**.92)/(.402**.62*.598**.92); h=tab(TOP,a)*s
    k=sm((5.3-y)/1.5)*sm((y+1.6)/3.4); h+=.50*k*math.exp(-(a/.80)**2.6)                      # cockpit hump
    return camber(x)+h*1.0
def lo(x,y):
    f=frac(x,y); s=min(1,(f/.30)**.62)*min(1,((1-f)/.34)**.85) if 0<f<1 else 0; return camber(x)*(1-min(1,tab(BOT,abs(x))*0+ (0 if abs(x)>5 else 0)))-tab(BOT,abs(x))*s
def xs(a,b,n): return [a+(b-a)*i/n for i in range(n+1)]
# engine hood on the back: height over the skin, half width, along y
HY0,HY1=1.75,-2.35; HW=.92
def hood(y): u=(HY0-y)/(HY0-HY1); return .10+.36*sm(min(1,(1-u)/.75))
def hw(y): u=(HY0-y)/(HY0-HY1); return HW*(1-.10*sm(max(0,u-.4)/.6))
S1=(4.78,8.05); S2=(8.35,XC-1.62); S3=(XC-1.56,XC-.10); CC=.80               # elevon, aileron, split rudder spans; surface chord
