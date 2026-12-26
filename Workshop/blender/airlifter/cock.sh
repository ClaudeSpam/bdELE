cd /d/KSP_Dev/blender/airlifter; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
"$B" -b --factory-startup --python-exit-code 1 -P cockpit.py -- pv 2>&1 | grep -E 'PV|Error|line '
for w in deck lobby; do "$B" -b --factory-startup --python-exit-code 1 -P fit.py -- $w 2>&1 | grep -E 'FIT|Error|line ' & done; wait
python sheet.py fit_sheet.png 2 fit_deck_{top,stand,eye,back,load}.png fit_lobby_{foot,door}.png
