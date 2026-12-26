# make.sh big small : paint and export the given sets, copy them into the mod
cd /d/KSP_Dev/blender/nukes; O=%USERPROFILE%/AppData/Local/Temp/claude/s/992877643873/scratchpad/mu_nuke; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/Strategic; mkdir -p $O $G
for s in "$@"; do python paint.py $s > log_p_$s.txt 2>&1 & timeout 100 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python-exit-code 1 -P export.py -- $O $s > log_x_$s.txt 2>&1 & done; wait
grep -hE "^PAINT|^MU|Error|line [0-9]+, in" log_p_*.txt log_x_*.txt | cut -c1-200; cp -u $O/*.mu $G/; for t in Big Small; do cp -u Nuke$t.dds Nuke${t}_NRM.dds $G/ 2>/dev/null; done; ls -la $G
