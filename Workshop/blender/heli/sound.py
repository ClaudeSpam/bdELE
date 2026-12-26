import numpy as np,wave; R=22050; rng=np.random.default_rng(3); G='D:/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Sounds/'
def band(n,lo,hi): s=np.fft.rfft(rng.normal(size=n)); q=np.fft.rfftfreq(n,1/R); s[(q<lo)|(q>hi)]=0; x=np.fft.irfft(s,n); return x/np.abs(x).max()      # loops cleanly
def save(n,x): x=x/np.abs(x).max()*.85; w=wave.open(G+n+'.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
# five blades at 290 rpm: 24 beats a second is a buzz, so the slap is voiced at half that with every fifth beat heavier
n=R*2; t=np.arange(n)/R; f=12; ph=(t*f)%1; beat=np.floor(t*f)%6; e=np.exp(-ph*7)*(1-np.exp(-ph*90))*np.where(beat%3==0,1,.72); x=e*(np.sin(2*np.pi*62*t)*.9+np.sin(2*np.pi*31*t)*.6+band(n,60,500)*.9)+band(n,200,1800)*.10*(.4+e); save('gunship_rotor',np.tanh(x*1.6))
y=sum(a*np.sin(2*np.pi*h*t+p) for h,a,p in((880,.35,0),(1320,.22,1),(2210,.15,2),(3480,.08,.5)))+band(n,500,6000)*.8; save('gunship_turbine',y)
