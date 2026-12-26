"""Sizes shared by the gunship's model, cockpit, config and craft. Blender axes: x right, y forward, z up, ground at 0."""
OZ=1.60                                     # body part origin height (y=0)
RY,RZ=-.15,2.84                             # rotor head foot
HUBZ=.13; RR=5.0; NB=5; HIN=.62; DOME=.52 # above the foot: blade plane, radius, blades, fold hinge, dome centre
GY,GZ=3.72,.60                              # chin gun ring
GP=.17                                      # trunnion below the ring
SY,SZ=5.10,1.07                             # nose sight
FY,FZ,FR=-5.84,1.70,.56                     # tail fan
G_P,P_P=(0,2.62,1.16),(0,1.18,1.52)          # gunner and pilot cushions
MG=(.86,1.55,.80,.34); TG=(0,-4.60,1.22,.21)      # main gear pivot x,y,z and wheel radius; tail gear
MW=(.98,1.12); TW=-4.86 # wheel x,y on the ground; tail wheel y
WING=dict(root=(.80,.10,-1.55,1.84),tip=(2.34,-.50,-1.46,1.56))
P1,P2=1.60,2.04                             # pylons: rockets, missiles
PYL=-.80
# y, belly z,w, chine z,w, shoulder z,w, deck z,w
# y, then half width and height of: belly, chine, sill, rail, top. The canopy is cut out of this same skin.
ST=[(-5.30,.09,1.38,.21,1.58,.15,1.86,.09,1.95,.04,1.98),(-4.30,.15,1.12,.34,1.42,.24,1.82,.15,1.98,.07,2.04),(-3.00,.26,.82,.62,1.24,.44,1.84,.29,2.14,.15,2.28),(-2.05,.36,.62,.88,1.12,.66,1.86,.45,2.32,.25,2.54),
 (-1.30,.44,.52,1.04,1.07,.77,1.84,.55,2.38,.31,2.68),(.50,.44,.50,1.04,1.07,.77,1.84,.55,2.38,.30,2.68),(1.20,.45,.50,1.02,1.06,.73,1.78,.52,2.32,.28,2.60),(2.05,.45,.51,.98,1.05,.68,1.69,.48,2.16,.25,2.40),
 (3.00,.42,.54,.89,1.04,.60,1.56,.42,1.88,.21,2.06),(3.95,.36,.62,.74,1.04,.49,1.42,.33,1.58,.16,1.65),(4.65,.25,.76,.54,1.05,.36,1.29,.24,1.38,.11,1.42),(5.12,.16,.90,.34,1.07,.24,1.20,.16,1.245,.07,1.265)]
CY0,CYM,CY1=.50,2.05,3.95; BY0,BY1=-1.30,.50      # canopy and weapon bay limits
