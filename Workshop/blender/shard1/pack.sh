# pack.sh: export, config, textures and craft files into the mod source
cd /d/KSP_Dev/blender/shard1; S=/d/KSP_Dev/bdELE/BDArmoryAvionics; G=$S/GameData/BDArmoryAvionics; mkdir -p out $G/Parts/ShardJet
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -t 4 --factory-startup --python-exit-code 1 -P export.py -- $(pwd -W)/out 2>&1 | grep -E "rror|line |ok|MU" | head; python gen_cfg.py && python craft.py $(cygpath -m $S/Ships/SPH)
cp out/ShardJet.mu $G/Parts/ShardJet/; cp ShardJet.dds ShardJet_NRM.dds ShardJet_GLOW.dds $G/Parts/ShardJet/; ls -la $G/Parts/ShardJet | awk '{print $5,$9}'
