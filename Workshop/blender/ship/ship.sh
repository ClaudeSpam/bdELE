#!/bin/bash
# exports the given groups (default all), copies models and textures into the mod, writes configs and the craft
cd /d/KSP_Dev/blender/ship; O=%USERPROFILE%/AppData/Local/Temp/claude/s/992877643873/scratchpad/mu_ship; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; mkdir -p $O $G/Parts/Destroyer $G/Spaces/Destroyer; L=${@:-hull house top hangar arms iva}
for w in $L; do timeout 110 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P export.py -- $O $w > log_x_$w.txt 2>&1 & done; wait; for w in $L; do grep -E "^MU|^shell|Error|line [0-9]+, in" log_x_$w.txt | cut -c1-140; done
for f in $O/*.mu; do case $f in *IVA.mu) cp $f $G/Spaces/Destroyer/;; *) cp $f $G/Parts/Destroyer/;; esac; done
for t in Hull House Top Hangar Arms; do [ -f Ship$t.dds ] && cp -u Ship$t.dds Ship${t}_NRM.dds Ship${t}_GLOW.dds $G/Parts/Destroyer/; done; [ -f ShipHouse.dds ] && cp -u ShipHouse*.dds $G/Spaces/Destroyer/
python gen_cfg.py && python craft.py . /d/KSP_Dev/bdELE/BDArmoryAvionics/Ships/SPH
