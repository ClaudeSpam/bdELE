import re,sys
sys.argv=['x']; from settings_map import out
S={'General':'General','GRAPHICS_UI':'Graphics','GAMEPLAY':'Gameplay','SLIDER':'Sliders','GAME_MODES':'Game modes','RADAR':'Radar','OTHER':'Other','DEBUG':'Debug','COMPETITION':'Competition','GM':'Game master'}
rows=[]
src=open('D:/KSP_Dev/bdELE/BDArmory/UI/BDArmorySetup.cs',encoding='utf-8-sig').read().split('\n')
for sec,f,tag,k,lo,hi,plain,ln,txt in out:
    code=src[ln-1].strip()
    if code.startswith('//'): continue
    k2=sec.replace('_SETTINGS_TOGGLE','')
    step=float(txt.split()[0]) if k=='n' else 0
    if k=='n':
        c=code.split('//')[0]; m=re.search(r'\* (\d+)f?\) / \1f?;',c) or re.search(r'\* (\d+)f?;?\) / (\d+)f?;',c); m2=re.search(r'/ (\d+)f?\) \* \1f?;',c)
        if m: step=1/float(m.group(1))
        elif m2: step=float(m2.group(1))
    if k2 in('GAME_MODES','BATTLEDAMAGE_TOGGLE','COMPETITION','GM','General') or not tag or 'ASTEROID' in f: plain=0
    rows.append(f'{k2}|{f}|{tag}|{k}|{lo}|{hi}|{step:g}|{plain}')
o='''namespace BDArmory.Avionics
{
    /// <summary>
    /// Every switch and slider in BDArmory's settings window. Made by make_settings_map.py from BDArmory's own window code.
    /// section | field | label | b switch, n slider | lowest | highest | step | 1 when changing it does nothing else
    /// </summary>
    static class BDASettingsMap
    {
        public const string Rows = @"
'''+'\n'.join(rows)+'''";
    }
}
'''
open('D:/KSP_Dev/bdELE/BDArmoryAvionics/Source/UI/BDASettingsMap.cs','w').write(o); print(len(rows),sum(r.endswith('1') for r in rows))
