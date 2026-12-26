# Repaint deck, hull and island (no bake), finish the mod, run the checks, make the painted sheet.
cd /d/KSP_Dev/navy/carrier; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; r=0
python paint.py deck || { echo PAINT FAILED; exit 1; }; python paint.py hull & a=$!; python paint.py island & b=$!; wait $a || r=1; wait $b || r=1; [ $r = 0 ] || { echo PAINT FAILED; exit 1; }
bash finish.sh
for v in all,top,aft island,hangar,lift cats,bridge,plot,stair; do PAINT=1 timeout 200 "$B" -b -t 1 --factory-startup --python-exit-code 1 -P look.py -- $v > out/l_${v%%,*}.txt 2>&1 || echo "LOOK $v FAILED" & done; wait
python sheet.py out/sheet2.png all top aft island hangar lift cats bridge plot stair; echo DONE
