"""Command files for the test game."""
import os; from slines import *; O='D:/KSP_Dev/lifttest/'
for K in 'AB':
    s=Sub(K); k=s.R/4.6; Y=s.Y; L,M,U=s.decks; C,H,MS,TT,X,E,F=[Y[q] for q in('C','H','M','T','X','E','F')]; SX=1.6*k; y1=C-1.05; y0=y1-3.45*(1.17 if K=='B' else 1); hi=y0-.45; lo=y1+.45
    w=[(-1.95,F-2.3,M),(-1.95,F-6.9,M),(0,F-6.9,M,0),(1.55,F-6.9,M),(1.55,C+.6,M),(0,C+.5,M,0),(0,lo,M,180),(-SX,lo,M),(-SX,hi,U,0),(0,hi,U,0),(0,lo,U),(0,C+1.2,U,0),(0,lo,U),(0,hi,U),(-SX,hi,U),(-SX,lo,M),(0,lo,M),(0,hi,M),(SX,hi,M),(SX,lo,L),(0,lo,L),(0,C+1.0,L,0),(0,F-3.5,L,0),(0,lo,L),(SX,lo,L),(SX,hi,M),(0,hi,M),(0,H-.7,M,180),(0,MS+.6,M,180)]
    if K=='B': w+=[(0,MS-1,M,180),(0,s.cells[4][1],M,180),(0,s.cells[4][1]-1.775,M,90),(3.3,s.cells[4][1]-1.775,M,180),(0,s.cells[4][1]-1.775,M),(0,TT+.8,M,0)]
    w+=[(0,TT-1.2,M,180),(0,X-1,M,180),(0,E+2.4,M,180)]
    way=' '.join(','.join(f'{q:.2f}' for q in p) for p in w); c=lambda *p:','.join(f'{q:g}' for q in p); q=s.L/72; T=s.R*s.top
    walk=[f'wait 6','state afloat','man','iva','inside calm',f'walk {K} {way}','masts 1','alert 1','inside alert',f'walk {K}red {c(-1.95,F-2.3,M)} {c(-1.95,F-6.9,M)} {c(0,F-6.9,M,0)}','alert 0','masts 0',f'eva airlockDeck {c(0,s.dy-5)} {c(0,s.dy-10)} {c(.8,s.dy-3)}','eva airlockBridge '+c(0,E*0+(s.sail[1]-3.3*k))]
    cam=[f'cam sub{K}_bow {c(26*q,58*q,11*q)} {c(0,4*q,1)} 42',f'cam sub{K}_side {c(66*q,4*q,10*q)} {c(0,0,1)} 50',f'cam sub{K}_sail {c(11*k,s.sail[1]+9*k,T+5*k)} {c(0,s.sail[0]+4*k,T+1.6*k)} 45',f'cam sub{K}_deck {c(1.1,s.dy-13*k,T+1.9)} {c(0,s.sail[0],T+1.6)} 55']
    dive=['wait 5','man','state afloat','masts 1','masts 0','sail 0.6 0 24','order 60 70','sail 0 0 30','order 120 60','sail 0.7 0 20',f'cam sub{K}_deep {c(24*q,46*q,9*q)} {c(0,2*q,0)} 48','sail 0.7 1 24','sail 0.7 0 6','stick 0.6 14','stickoff 14','sail 1 0 24','silent 1','sail 0.15 0 16','silent 0','order 0 70']
    w_=lambda n,l:open(f'{O}c_{K}_{n}.txt','w',newline='\n').write('\n'.join(l)+'\n')
    w_('walk',walk+cam); w_('dive',dive)
    fire='launch '+('ShipCruise 25 60' if K=='A' else 'SLBM 60 200')
    w_('fight',['wait 4','man','sail 0.5 0 10','order 25 36',fire,'stick 0.6 12','stickoff 5','sail 0 0 4','order 60 36','engage 1.6 90 70 ELE Stiletto Attack Sub','state','engage 1.6 60 0 Target Ship','loading'])
    w_('hurt',['wait 4','man','sail 0.5 0 10','order 60 45','sail 0 0 4','hole Hull 12 40','mend','blow 60','state'])
print(open(O+'c_A_walk.txt').read()[:300])
