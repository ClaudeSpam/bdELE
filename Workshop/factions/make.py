import numpy as np,sys,os; sys.path.insert(0,'D:/KSP_Dev/blender'); from paintkit import write_dds; from PIL import Image,ImageDraw
O='D:/KSP_Dev/factions/ELEFactions/'; U='D:/KSP_Dev/blender/uniforms/'
def hsv(a): im=Image.fromarray(a).convert('HSV'); return [np.asarray(c).astype(float) for c in im.split()]
def paint(a,m,col,k=1.0): v=a[m].max(1)/255.; a[m]=np.clip(np.array(col)[None]*(v/np.median(v))[:,None]*k,0,255).astype(np.uint8)
for kind in('pilot','crew'):
    a=np.asarray(Image.open(U+kind+'Suit.png').convert('RGBA')).copy(); rgb=a[...,:3].copy(); h,s,v=hsv(rgb); out=rgb.copy()
    grn=(h>38)&(h<85)&(s>45)&(v>24); blu=(h>140)&(h<185)&(s>60)&(v>18); wht=((s<=45)&(v>98)) if kind=='pilot' else ((s<24)&(v>58)); org=((h<30)&(s>120)&(v>140)); brn=(h<30)&(s>60)&(v<=140)&(v>35)
    if kind=='pilot':
        paint(out,grn,(70,72,78)); paint(out,wht,(150,40,34)); paint(out,blu,(150,34,30)); paint(out,org,(214,170,70))
    else:
        paint(out,blu,(124,28,28)); paint(out,wht,(76,78,82)); paint(out,brn,(30,30,32))
    a[...,:3]=out; Image.fromarray(a).save(O+f'Suits/{kind}Pact.png'); write_dds(a[::-1],O+f'Suits/{kind}Pact.dds')      # suit textures are read upside down by the game
    a=np.asarray(Image.open(U+kind+'Gear.png').convert('RGBA')).copy(); rgb=a[...,:3].copy(); h,s,v=hsv(rgb); out=rgb.copy()          # helmet, vest and cap
    if kind=='pilot': paint(out,(h>140)&(h<185)&(s>60)&(v>18),(150,34,30)); m=(v>60)&(s<70)&(h>40)&(h<130); paint(out,m,(78,80,86)); m=(h>25)&(h<70)&(s>=70)&(v>40)&(v<190); paint(out,m,(58,60,64))
    else: paint(out,(h>140)&(h<185)&(s>60)&(v>18),(124,28,28)); paint(out,(h<35)&(s>50)&(v>50)&(v<230),(72,74,78))
    a[...,:3]=out; os.makedirs(O+'Gear',exist_ok=True); write_dds(a,O+f'Gear/{kind}Gear.dds'); Image.fromarray(a).convert('RGB').resize((750,750)).save(f'D:/KSP_Dev/factions/{kind}GearPact.png')
    ic=Image.open('D:/KSP_Dev/KSP_Retooled/GameData/ELEUniforms/Suits/'+kind+'Icon.png').convert('RGBA'); b=np.asarray(ic).copy(); rgb=b[...,:3].copy(); h,s,v=hsv(rgb); m=((h>45)&(h<72)&(s>45)&(s<130)&(v>40)) if kind=='pilot' else ((h>140)&(h<180)&(s>80)&(v>30))
    if m.any(): paint(rgb,m,(70,72,78) if kind=='pilot' else (124,28,28))
    b[...,:3]=rgb; Image.fromarray(b).save(O+f'Suits/{kind}PactIcon.png')
import os
def flag(n,f):
    im=Image.new('RGB',(1024,640)); f(ImageDraw.Draw(im)); im.resize((512,320),Image.LANCZOS).save(O+'Flags/'+n+'.png')
def ell(d,x,y,rx,ry,c): d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=c)
def rep(d):
    d.rectangle((0,0,1024,640),fill=(44,112,56)); d.rectangle((0,205,1024,435),fill=(232,228,214)); ell(d,512,320,178,178,(44,112,56)); ell(d,512,320,160,160,(232,228,214)); ell(d,512,326,122,132,(122,184,66))
    for s in(-1,1): ell(d,512+s*48,296,42,42,(250,250,246)); ell(d,512+s*44,300,15,15,(18,18,20))
    d.arc((452,330,572,420),15,165,fill=(30,60,24),width=10)
def pact(d):
    d.rectangle((0,0,1024,640),fill=(120,24,26)); d.polygon([(0,0),(330,320),(0,640)],fill=(28,28,32)); G=(222,176,72); c=(610,320); P=[]
    for i in range(24):
        for r,o in((196,-.09),(232,-.055),(232,.055),(196,.09)) if i%2==0 else (): a=2*np.pi*i/24+o; P.append((c[0]+r*np.cos(a),c[1]+r*np.sin(a)))
    d.polygon(P,fill=G); ell(d,*c,140,140,(120,24,26)); d.polygon([(c[0]+(118 if i%2==0 else 47)*np.sin(np.pi*i/5),c[1]-(118 if i%2==0 else 47)*np.cos(np.pi*i/5)) for i in range(10)],fill=G)
def isles(d):
    d.rectangle((0,0,1024,640),fill=(24,54,104)); ell(d,512,330,128,128,(236,186,66)); [d.polygon([(512+np.cos(a-.09)*146,330+np.sin(a-.09)*146),(512+np.cos(a)*206,330+np.sin(a)*206),(512+np.cos(a+.09)*146,330+np.sin(a+.09)*146)],fill=(236,186,66)) for a in np.arange(np.pi,2*np.pi+.01,np.pi/8)]
    x=np.linspace(0,1024,120)
    for y,cl in((360,(240,240,234)),(410,(24,54,104)),(455,(240,240,234)),(505,(24,54,104))): d.polygon([(a,y+20*np.sin(a/82)) for a in x]+[(1024,640),(0,640)],fill=cl)
flag('KerbinRepublic',rep); flag('IronPact',pact); flag('FreeIsles',isles)
w=lambda k,g:f"""	SUITCOMBO
	{{
		name = ELE_{k}Pact_{g}
		displayName = Iron Pact {k.title()}
		suitType = Slim
		gender = {g}
		primaryColor = {'#46484E' if k=='pilot' else '#7C1C1C'}
		secondaryColor = {'#962822' if k=='pilot' else '#4C4E52'}
		suitTexture = ELEFactions/Suits/{k}Pact
		normalTexture = ELEUniforms/Suits/{k}Suit_NRM
		sprite = ELEFactions/Suits/{k}PactIcon
	}}
"""
open(O+'Suits.cfg','w').write('// Uniforms of the Iron Pact. The Kerbin Republic wears the ELE Pilot and ELE Crew uniforms.\nSUITCOMBOS\n{\n'+''.join(w(k,g) for k in('pilot','crew') for g in('Male','Female'))+'}\n')
s=Image.new('RGB',(1536,1090)); [s.paste(Image.open(O+f'Flags/{n}.png'),(i*512,0)) for i,n in enumerate(('KerbinRepublic','IronPact','FreeIsles'))]
[s.paste(Image.open(O+f'Suits/{k}Pact.png').convert('RGB').resize((768,768)),(i*768,322)) for i,k in enumerate(('pilot','crew'))]; s.save('D:/KSP_Dev/factions/sheet.png'); [os.remove(O+f'Suits/{k}Pact.png') for k in('pilot','crew')]
