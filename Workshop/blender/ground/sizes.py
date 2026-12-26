"""Running gear and pivots shared by the exporter and the part files. y forward, z up, ground 0"""
RUN=dict(
 ifv=dict(name='Carrier',oz=1.10,tx=1.27,idl=(2.92,.78,.30),y=(2.20,1.18,.16,-.86,-1.88,-2.62),hub=.375,belt=.33,spr=(-3.06,.80,.28),links=78),
 arty=dict(name='Artillery',oz=1.10,tx=1.32,idl=(3.18,.80,.30),y=(2.45,1.45,.45,-.55,-1.55,-2.55),hub=.385,belt=.34,spr=(-3.22,.82,.29),links=82),
 engineer=dict(name='Engineer',oz=1.10,tx=1.32,idl=(2.98,.84,.30),y=(2.30,1.32,.34,-.64,-1.62,-2.60),hub=.415,belt=.37,spr=(-3.28,.84,.30),links=82),
 rockets=dict(name='Rockets',oz=1.10,tx=.80,y=(1.50,.30,-1.25,-2.30),hub=.50,belt=.50),
 scout=dict(name='Scout',oz=.95,tx=.92,y=(1.42,-1.42),hub=.50,belt=.50))
