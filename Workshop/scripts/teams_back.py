# turns ELE's team names (team = A) back into BDArmory's form inside weapon managers. usage: teams_back.py <file or folder>...
import re,sys,os,glob
def one(f):
    s=open(f,'rb').read().decode('utf-8'); out=[]; stack=[]; name=None; prev=''; n=0
    for l in s.split('\n'):
        t=l.strip()
        if t=='{': stack.append(prev); 
        elif t=='}' and stack: stack.pop()
        if stack and stack[-1]=='MODULE' and t.startswith('name ='): name=t.split('=',1)[1].strip()
        if stack and stack[-1]=='MODULE' and name=='MissileFire' and re.match(r'team\s*=',t):
            v=t.split('=',1)[1].strip()
            if not v.startswith('<'):
                p=v.split('|') if v else ['Neutral']; j='<"Name":"%s","Neutral":%s,"Allies":[%s]>'%(p[0],str(p[0]=='Neutral').lower(),','.join('"%s"'%x for x in p[1:]))
                l=l[:l.index('team')]+'team = '+j+('\r' if l.endswith('\r') else ''); n+=1
        if t: prev=t
        out.append(l)
    if n: open(f,'wb').write('\n'.join(out).encode('utf-8'))
    return n
for a in sys.argv[1:]:
    for f in ([a] if os.path.isfile(a) else [x for e in ('*.craft','*.sfs') for x in glob.glob(glob.escape(a)+'/**/'+e,recursive=True)]):
        n=one(f)
        if n: print(n,'teams in',f)
