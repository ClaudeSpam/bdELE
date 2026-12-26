cd /d/KSP_Dev/navy/carrier; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for w in hull deck island; do timeout 110 "$B" -b -t 1 --factory-startup --python-exit-code 1 -P carrier.py -- $w pv > out/pv_$w.txt 2>&1 & done; wait
for w in hull deck island; do grep -E "^SHIP|Error|line [0-9]+, in" out/pv_$w.txt | cut -c1-150; done
