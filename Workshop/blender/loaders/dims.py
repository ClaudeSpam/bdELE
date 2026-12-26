# Sizes shared by the models, the exporter, the configs and the crafts (world metres, ground at z=0)
class crane: P=(0,-.80,3.15); L0=3.6; EXT=10.3; O=(0,0,1.1); AX=(1.50,.30,-4.10,-5.25); YE=-7.30; WR=.50; RACK=[(-.5,1.62),(.5,1.62),(-.5,2.38),(.5,2.38)]; RY=-7.05
class lift: P=(0,.42,1.30); L0=1.9; EXT=4.9; O=(0,0,.9); AX=(1.45,-1.70); YE=-3.25; WR=.42; RACK=[(-.62,1.24),(.62,1.24),(-.62,1.71),(.62,1.71),(-.62,2.18),(.62,2.18)]; RY=-1.45
# crates: inner w,l,h ; outer w,l,h. Origin .5 above the ground, forks 12 cm above it.
class crates: O=(0,0,.5); DECK=.20; S=((1.20,2.70,.85),(1.36,2.90,1.15)); M=((1.50,4.40,1.00),(1.66,4.60,1.30)); L=((1.90,6.70,1.25),(2.06,6.90,1.55))
class fork: O=(0,0,.8); AX=(.95,-1.00); WR=.42; FACE=1.80; TOP=.12; HIGH=3.4
class yard: P=(0,-.30,2.15); L0=5.0; EXT=14.0; O=(0,0,1.1); AX=(1.75,-1.75); WR=.50
# heavy missile loader: adjustable bed for 1-4 rails, 21 m crane. Deck top 1.24, rails 1.50.
class heavy: P=(0,-1.35,3.80); L0=8.0; EXT=21.0; O=(0,0,1.1); AX=(1.50,.30,-7.00,-8.40,-9.80,-11.20); YE=-13.0; WR=.50; TRACK=(-3.2,-5.4,-7.6,-9.8,-12.0)
# flat pallets: inner w,l,h ; outer w,l,deck edge. Same origin, deck and fork openings as the crates.
class pallets: O=(0,0,.5); S=((1.40,2.76,1.00),(1.50,2.90,.24)); M=((1.60,4.46,1.10),(1.70,4.60,.24)); L=((2.00,6.76,1.30),(2.10,6.90,.24)); B=((2.20,10.0,1.60),(2.30,10.2,.24))
# munitions truck: Warhaul cab, five axles, flat bed top 1.24 from y0 to YE
class flat: O=(0,0,1.1); AX=(1.50,.30,-6.80,-8.20,-9.60); Y0=-.75; YE=-11.25; WR=.50
# fuel tanker: Warhaul cab, four axles, oval tank, hose reels at the back
class fuel: O=(0,0,1.1); AX=(1.50,.30,-3.35,-4.55); Y0=-.55; YE=-6.05; WR=.50; TZ=2.02; REEL=(0,-5.62,1.55)
# heavy forklift: 18 t, twin front axles, rear steering, open cab. Forks .12 above the ground at rest.
class bigfork: O=(0,0,1.1); AX=(1.15,.05,-2.05); WR=.50; FACE=2.55; TOP=.12; HIGH=5.3; SEAT=(0,-.36,1.78); WHEEL=(0,.03,2.02)
