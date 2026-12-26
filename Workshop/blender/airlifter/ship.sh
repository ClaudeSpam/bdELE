#!/bin/bash
# export everything (or the groups given) and copy models and textures into the mod
cd /d/KSP_Dev/blender/airlifter; O=%USERPROFILE%/AppData/Local/Temp/claude/s/992877643873/scratchpad/mu; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; mkdir -p $G/Parts/Airlifter $G/Spaces/Airlifter
for w in ${@:-nose hold tail wing misc iva}; do timeout 100 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P export.py -- $O $w > log_x_$w.txt 2>&1 & done; wait; grep -hE "^MU|Error|line [0-9]+, in" $(for w in ${@:-nose hold tail wing misc iva}; do echo log_x_$w.txt; done) | grep -E "Error|line|MU" | cut -c1-120
cp $O/*IVA.mu $G/Spaces/Airlifter/ 2>/dev/null; for f in $O/*.mu; do case $f in *IVA.mu);; *) cp $f $G/Parts/Airlifter/;; esac; done
for t in LiftNose LiftHold LiftTail LiftWing LiftMisc; do cp -u $t.dds ${t}_NRM.dds $G/Parts/Airlifter/; done; for t in LiftNose LiftHold LiftTail LiftWing LiftMisc; do cp -u ${t}_GLOW.dds $G/Parts/Airlifter/; done; [ -f LiftDeck.dds ] && cp -u LiftDeck*.dds $G/Spaces/Airlifter/
# the slimmed glow and bump maps: run slim.py after every paint.py, before this copy
python gen_cfg.py && python craft.py .
