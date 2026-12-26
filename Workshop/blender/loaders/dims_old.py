# Sizes shared by the models, the exporter, the configs and the crafts (world metres, ground at z=0)
class crane: P=(0,-.80,3.15); L0=3.6; EXT=10.3; O=(0,0,1.1); AX=(1.50,.30,-4.10,-5.25); YE=-7.30; WR=.50; RACK=[(-.5,1.62),(.5,1.62),(-.5,2.38),(.5,2.38)]; RY=-7.05
class lift: P=(0,.42,1.30); L0=1.9; EXT=4.9; O=(0,0,.9); AX=(1.55,-2.05); YE=-3.25; WR=.42; RACK=[(-.62,1.24),(.62,1.24),(-.62,1.71),(.62,1.71),(-.62,2.18),(.62,2.18)]; RY=-1.45
# crates: inner w,l,h ; outer w,l,h. Origin .5 above the ground, forks 12 cm above it.
class crates: O=(0,0,.5); DECK=.20; S=((1.20,2.70,.85),(1.36,2.90,1.15)); M=((1.50,4.40,1.00),(1.66,4.60,1.30)); L=((1.90,6.70,1.25),(2.06,6.90,1.55))
class fork: O=(0,0,.8); AX=(.95,-1.00); WR=.42; FACE=1.80; TOP=.12; HIGH=3.4
class yard: P=(0,-.30,2.15); L0=5.0; EXT=14.0; O=(0,0,1.1); AX=(1.75,-1.75); WR=.50
