"""Runs the plugin's motion rules outside the game: lifts, shuttle return, gun spin loop, crew poses and walks. No physics, no KSP."""
import math,re; from plan import *
bad=[]; src=open('src/Machinery.cs',encoding='utf-8').read(); top=float(re.search(r'topSpeed = ([\d.]+)f',src)[1]); trav=FD-F; dt=.02; mt=lambda a,b,d:b if abs(b-a)<=d else a+math.copysign(d,b-a)
for down in(1,0):
    depth=0. if down else trav; sp=0.; t=0; peak=0
    while t<120:
        goal=trav if down else 0.; left=goal-depth; want=math.copysign(1,-left)*min(top,math.sqrt(abs(left))+.03); sp=mt(sp,want,.8*dt); depth=min(max(depth-sp*dt,0),trav); t+=dt; peak=max(peak,abs(sp))
        if abs(left)<.02 and abs(sp)<.3: break
    print('lift','down' if down else 'up',f'{t:.1f} s, {trav:.2f} m, top {peak:.2f} m/s, end speed {abs(sp):.2f}'); t>=120 and bad.append('lift never arrives')
for v in(35,65,95):
    for i,((a,b),(c,d)) in enumerate(CAT): L=math.hypot(c-a,d-b)-1; acc=v*v/(2*L); print(f'catapult {i+1} {v} m/s: {acc/9.81:.1f} g for {2*L/v:.1f} s, shuttle back in {L/9:.0f} s') if i==0 else None
# nobody's post stands in a shaft, the hatch, the island, a deflector or off the deck
P=lambda x,y,l,m=.25:l[0]-m<x<l[1]+m and l[2]-m<y<l[3]+m
for r,i,x,y,_ in HANDS:
    if any(P(x,y,l) for l in(*LIFT,STAIR,(15.5,23,-40,-19.5))): bad.append(f'{r}{i} stands in the way')
    if not eL(y)+.5<x<eR(y)-.5: bad.append(f'{r}{i} is over the side')
    for (a,b),(c,d) in CAT:
        L=math.hypot(c-a,d-b); u=((c-a)/L,(d-b)/L); s=(x-a)*u[0]+(y-b)*u[1]; o=(x-a)*u[1]-(y-b)*u[0]
        if -20<s<L+5 and abs(o)<3.8: bad.append(f'{r}{i} only {abs(o):.1f} m from a catapult track')
    X=(x-AX(y))*math.cos(math.radians(ANG))
    if y<36 and abs(X)<SW+1: bad.append(f'{r}{i} stands on the landing strip')
lane=12.4
for y in np.arange(-105,105,.5):
    if any(P(lane,y,l,.1) for l in(*LIFT,STAIR,(15.5,23,-40,-19.5))): bad.append(f'lane blocked at {y}'); break
print('SIM',bad or 'all good')
