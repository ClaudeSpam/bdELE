"""Sizes shared by the gunship's model, cockpit, config and craft. Blender axes: x right, y forward, z up, ground at 0."""
OZ=1.60                                     # body part origin height (y=0)
RY,RZ=-.15,3.14                             # rotor head foot
HUBZ=.16; RR=5.0; NB=5; HIN=.62; DOME=.66   # above the foot: blade plane, radius, blades, fold hinge, dome centre
GY,GZ=3.42,.58                              # chin gun ring
GP=.17                                      # trunnion below the ring
SY,SZ=4.66,1.12                             # nose sight
FY,FZ,FR=-5.80,1.72,.62                     # tail fan
G_P,P_P=(0,2.42,1.47),(0,1.00,1.84)          # gunner and pilot cushions
MG=(1.08,1.62,.86,.41); TG=(0,-4.72,1.12,.26)     # main gear pivot x,y,z and wheel radius; tail gear
MW=(1.16,1.22); TW=-5.02                     # wheel x,y on the ground; tail wheel y
WING=dict(root=(.80,.10,-1.55,1.84),tip=(2.34,-.50,-1.46,1.56))
P1,P2=1.60,2.04                             # pylons: rockets, missiles
PYL=-.80
# y, belly z,w, chine z,w, shoulder z,w, deck z,w
ST=[(-5.30,1.36,.13,1.52,.20,1.92,.18,2.02,.10),(-3.90,1.06,.22,1.34,.36,1.88,.32,2.04,.20),(-2.45,.72,.38,1.12,.74,1.88,.60,2.12,.42),(-1.40,.50,.52,1.00,1.02,1.94,.86,2.16,.62),(.25,.44,.56,.98,1.08,1.96,.92,2.16,.66),(1.75,.42,.56,.96,1.06,1.86,.88,2.04,.62),(2.70,.44,.54,.95,1.00,1.72,.80,1.90,.54),(3.62,.54,.46,.96,.82,1.50,.66,1.70,.42),(4.20,.70,.36,.98,.60,1.30,.50,1.46,.32),(4.60,.90,.24,1.04,.40,1.18,.36,1.26,.24)]
