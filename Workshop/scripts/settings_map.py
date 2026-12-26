# lists every switch and slider in BDArmory's settings window: section, field, label tag, kind, range, plain (nothing else happens when it changes)
import re,collections
s=open('D:/KSP_Dev/bdELE/BDArmory/UI/BDArmorySetup.cs',encoding='utf-8-sig').read().split('\n')
a=next(i for i,l in enumerate(s) if 'void WindowSettings(int' in l)
e=next(i for i in range(a+5,len(s)) if re.match(r'        (internal|public|private|static|void|IEnumer)',s[i]) )
sec='General';out=[];seen=set();lines=s[a:e]
for i,l in enumerate(lines):
    m=re.search(r'if \(BDArmorySettings\.(\w+_SETTINGS_TOGGLE|BATTLEDAMAGE_TOGGLE)\)',l) or re.search(r'BDArmorySettings\.(\w+_SETTINGS_TOGGLE|BATTLEDAMAGE_TOGGLE) = ',l)
    if m: sec=m.group(1)
    code=l.split('//')[0]
    m=re.search(r'BDArmorySettings\.(\w+) = GUI\.Toggle\(',l)
    if m and not m.group(1).endswith('SETTINGS_TOGGLE'):
        t=re.search(r'#LOC_\w+',l); f=m.group(1)
        if f not in seen:
            seen.add(f); out.append((sec,f,t.group(0) if t else '','b',0,0,0 if ('if (' in l or '!=' in l) else 1,i+a+1,l.strip()[:150]))
        continue
    m=re.search(r'BDArmorySettings\.(\w+) = .*GUI\.HorizontalSlider\(.*?BDArmorySettings\.\w+[^,]*, *(-?[\d.]+)f?, *(-?[\d.]+)f?\)',l)
    if m and m.group(1) not in seen:
        f=m.group(1); seen.add(f); t=None
        for k in range(i,max(0,i-4),-1):
            t=re.search(r'#LOC_\w+',lines[k])
            if t: break
        r=re.search(r'RoundToUnit\(.*, *([\d.]+)f?\)',l); r=float(r.group(1)) if r else (1 if ('RoundToInt' in l or 'Round(' in l) else 0)
        out.append((sec,f,t.group(0) if t else '','n',m.group(2),m.group(3),1 if re.match(r'\s*BDArmorySettings',l) else 0,i+a+1,str(r)+' '+l.strip()[:210]))
if __name__=='__main__':
    print(len(lines),len(out)); print(collections.Counter((o[0],o[3],o[6]) for o in out))
    for o in out:
        if o[3]=='n' or not o[2] : print(o[0][:9],*o[1:])
