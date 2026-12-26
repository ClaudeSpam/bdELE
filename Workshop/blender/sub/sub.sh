#!/bin/bash
# sub.sh ext:A int:B ...  export the given models, copy models, textures, configs and craft into the mod
cd /d/KSP_Dev/blender/sub; O=%USERPROFILE%/AppData/Local/Temp/claude/s/992877643873/scratchpad/mu_sub; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; mkdir -p $O $G/Parts/Submarine $G/Spaces/Submarine
for w in "$@"; do timeout 110 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P export.py -- $O ${w%%:*} ${w##*:} > log_x_${w%%:*}_${w##*:}.txt 2>&1 & done; wait; for w in "$@"; do grep -E "^MU|Error|line [0-9]+, in" log_x_${w%%:*}_${w##*:}.txt | cut -c1-150; done
for f in $O/*.mu; do case $f in *IVA.mu) cp -u $f $G/Spaces/Submarine/;; *) cp -u $f $G/Parts/Submarine/;; esac; done
for t in SubA SubB SubArms; do cp -u $t.dds ${t}_NRM.dds ${t}_GLOW.dds $G/Parts/Submarine/ 2>/dev/null; done; for t in SubAIn SubBIn; do cp -u $t.dds ${t}_NRM.dds ${t}_GLOW.dds $G/Spaces/Submarine/ 2>/dev/null; done
python gen_cfg.py && python craft.py /d/KSP_Dev/bdELE/BDArmoryAvionics/Ships/SPH; du -sh $G/Parts/Submarine $G/Spaces/Submarine
