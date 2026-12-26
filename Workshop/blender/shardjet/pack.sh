# pack.sh: export, configs, textures and craft files into the mod source
cd /d/KSP_Dev/blender/shardjet; S=/d/KSP_Dev/bdELE/BDArmoryAvionics; G=$S/GameData/BDArmoryAvionics; mkdir -p out $G/Parts/Shard $G/Spaces/Shard
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -t 4 --factory-startup --python-exit-code 1 -P export.py -- $(pwd -W)/out 2>&1 | grep -E "rror|line |ok" | head; python gen_cfg.py && python craft.py $(cygpath -m $S/Ships/SPH)
cp out/ShardIVA.mu $G/Spaces/Shard/; for f in out/*.mu; do [ $f = out/ShardIVA.mu ] || cp $f $G/Parts/Shard/; done; cp Shard.dds Shard_NRM.dds Shard_GLOW.dds $G/Parts/Shard/; cp ShardCab.dds ShardCab_NRM.dds ShardCab_GLOW.dds $G/Spaces/Shard/; ls -la $G/Parts/Shard $G/Spaces/Shard | awk '{print $5,$9}'
