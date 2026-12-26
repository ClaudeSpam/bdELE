"""Sizes shared by the gunship's model, cockpit, config and craft. Blender axes: x right, y forward, z up, ground at 0."""
OZ=1.60                                     # body part origin height (y=0)
RY,RZ=-.15,3.22                             # rotor head foot
HUBZ=.16; RR=5.0; NB=5; HIN=.62; DOME=.66   # above the foot: blade plane, radius, blades, fold hinge, dome centre
GY,GZ=3.30,.66                              # chin gun ring
GP=.17                                      # trunnion below the ring
SY,SZ=4.50,1.36                             # nose sight
FY,FZ,FR=-5.78,2.22,.60                     # tail fan
G_P,P_P=(0,2.42,1.60),(0,.98,1.93)          # gunner and pilot cushions
MG=(1.02,1.30,1.06,.36); TG=(0,-4.55,1.50,.24)     # main gear pivot x,y,z and wheel radius; tail gear
MW=(1.12,.92); TW=-4.95                     # wheel x,y on the ground; tail wheel y
WING=dict(root=(.80,-.02,-1.32,1.92),tip=(2.08,-.42,-1.28,1.70))
P1,P2=1.22,1.74                             # pylons: rockets, missiles
PYL=-.80
# y, belly z,w, chine z,w, shoulder z,w, deck z,w
ST=[(-5.30,1.88,.13,2.04,.19,2.30,.18,2.42,.10),(-3.90,1.46,.24,1.74,.36,2.14,.34,2.34,.22),(-2.45,.86,.42,1.34,.70,2.02,.62,2.28,.44),(-1.40,.62,.54,1.20,.92,2.00,.84,2.20,.62),(.25,.56,.58,1.15,.97,1.97,.90,2.12,.68),(1.75,.56,.58,1.13,.96,1.90,.88,2.06,.68),(3.40,.66,.54,1.16,.86,1.80,.80,1.98,.60),(4.12,.84,.46,1.20,.74,1.70,.70,1.86,.48),(4.46,1.02,.34,1.26,.56,1.60,.52,1.74,.32)]
