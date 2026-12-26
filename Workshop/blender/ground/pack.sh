# models, textures and part files into the mod source
cd /d/KSP_Dev/blender/ground; P=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Ground; mkdir -p $P
for n in Carrier Artillery Rockets Scout Engineer; do cp $n.mu $n.dds ${n}_NRM.dds ${n}_GLOW.dds ${n}Grey.dds ${n}Olive.dds $P/; done; cp Rocket240.mu Squad.mu SquadGear.mu SquadGear.dds SquadGear_NRM.dds SquadSuit.dds $P/; python cfg.py; ls $P | wc -l
