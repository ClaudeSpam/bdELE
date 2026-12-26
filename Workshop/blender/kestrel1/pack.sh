# pack.sh: export, config, textures and craft files into the mod source
cd /d/KSP_Dev/blender/kestrel1; S=/d/KSP_Dev/bdELE/BDArmoryAvionics; G=$S/GameData/BDArmoryAvionics; mkdir -p out $G/Parts/Kestrel $G/Spaces/Kestrel
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; for w in ext iva; do "$B" -b -t 4 --factory-startup --python-exit-code 1 -P export.py -- $(pwd -W)/out $w 2>&1 | grep -E "rror|line |ok|MU" | head; done; python gen_cfg.py && python craft.py $(cygpath -m $S/Ships/SPH)
cp out/Kestrel.mu $G/Parts/Kestrel/; cp Kestrel.dds Kestrel_NRM.dds Kestrel_GLOW.dds $G/Parts/Kestrel/; cp out/KesIVA.mu $G/Spaces/Kestrel/; cp $G/Spaces/Fighter/FtrCab*.dds $G/Spaces/Kestrel/; ls -la $G/Parts/Kestrel $G/Spaces/Kestrel | awk '{print $5,$9}'
