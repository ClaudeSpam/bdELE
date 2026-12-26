# Naval base (reload-loaders session)
Built and compiling (stock + Retooled), NOT yet run in the game.
- Code: Source/Command/NavalBase.cs (new), Harbour.cs (changed: KSC gets the base, other sites keep the pier; Harbour.Berths). Old file: navy/old/Harbour.cs
- Data: GameData/BDArmoryAvionics/Harbour/Base (33 models, Base.dds/_NRM/_GLOW, Base.cfg from layout.py). The old Harbour models are still needed.
- Remake: build.py full -> paint.py -> export.py; layout.py alone moves things around.
Install: both DLLs from out/, folder Harbour/Base.
Use: button "Naval base" at the top of the screen near the base; editor button "Launch at naval base" for ships; sites "Kerbin Naval Base", "Kerbin Naval Base (VAB)", "Naval Base Helipad".
Needs a game test: shore choice and water depth, launch afloat, launch-site list with and without Kerbal Konstructs, dock lift with a real ship (joint to the moving floor, save/load in dock), ramp to the ground, frame rate and build time, supply and repair, floating origin shifts.
