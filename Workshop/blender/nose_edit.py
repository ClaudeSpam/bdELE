import re
OG='''# nose: a pointed ogive that runs smoothly into the cockpit section; tip at NT
NT=-.20
def ogive(T,mid,end,sign):
    """replaces the table's points ahead of station 2.6 with a tangent ogive that meets it there"""
    L,R=3.35,.60; rho=(R*R+L*L)/(2*R); r=lambda s:math.sqrt(rho*rho-(L-s)**2)+R-rho; k=r(2.6-NT); E=dict(T)[2.6]; zc=lambda x:mid+(end-mid)*((x-NT)/(2.6-NT)) ; q=lambda x:max(.006,r(x-NT)/k)
    return [(x,(zc(x)+sign*q(x)*abs(E-end)) if sign else q(x)*E) for x in(NT,-.15,-.05,.1,.3,.6,.9,1.3,1.7,2.15)]+[p for p in T if p[0]>=2.6]
'''
for f,(t,b) in dict(twin45=(2.63,1.42),swept=(2.56,1.52)).items():
    s=open(f'{f}/build.py').read(); c=(t+b)/2
    s=re.sub(r'NX=lambda x: .*\n',lambda m:OG+'NX=lambda x:x\n',s)
    s=re.sub(r'top_=curve\((\[.*?\])\)',lambda m:f'top_=curve(ogive({m[1]},1.94,{c:.4f},1))',s,1); s=re.sub(r'bot_=curve\((\[.*?\])\)',lambda m:f'bot_=curve(ogive({m[1]},1.94,{c:.4f},-1))',s,1); s=re.sub(r'wid_=curve\((\[.*?\])\)',lambda m:f'wid_=curve(ogive({m[1]},0,0,0))',s,1)
    s=s.replace('X=[0,.03,.07,.15,.3,.5,.75,1.05,1.4,1.8]','X=[NT,NT+.03,NT+.08,NT+.16,.1,.3,.55,.8,1.1,1.45,1.8]').replace('min(1,x/3)','min(1,max(0,x)/3)')
    s=s.replace("(1.60,.0,2.52),'z'","(1.60,.0,top_(1.6)+.035),'z'").replace("(1.58,.0,2.47),'z'","(1.58,.0,top_(1.58)+.035),'z'").replace("(-1.3,0,1.985),(-.8,0,1.985)","(NT-.38,0,1.94),(NT+.06,0,1.94)")
    open(f'{f}/build.py','w').write(s)
