"""Writes the five craft files: one part each."""
import sys,math; sys.path.insert(0,'D:/KSP_Dev/blender/truck'); from rigs import block; from plan import *; S2=math.sqrt(.5); CAB=(S2,0,0,S2); O='D:/KSP_Dev/navy/cargo/mod/Craft'
for i,sh in enumerate(SHIPS):
    F=FORMS[sh[0]]; o=f'ship = {SHIPS[sh]}\nversion = 1.12.5\ndescription = Civil traffic for the fleet AI. She sails by herself and cannot be steered. Launched by hand she goes to deep water and sails off.\ntype = SPH\nsize = {2*F.B+1},30,{F.L}\nsteamPublishedFileId = 0\npersistentId = 0\nrot = 0,0,0,1\nmissionFlag = Squad/Flags/default\nvesselType = Ship\n'
    open(f'{O}/{SHIPS[sh]}.craft','w',newline='\n').write(o+block(4210000001+1000*i,'ELE.CargoShip'+sh,(0,F.T+2,0),CAB))
print('CRAFT',len(SHIPS))
