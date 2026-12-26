# After the bake: models, textures, configs, craft, then every check. ~1 minute.
cd /d/KSP_Dev/navy/carrier; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; M=mod/GameData/ELESupercarrier; W=D:/KSP_Dev/navy/carrier/$M
for w in hull deck island arms gear; do [ -f Car${w^}.dds ] || { echo "no texture for $w"; exit 1; }; done
( for w in hull deck island arms gear; do "$B" -b -t 1 --factory-startup --python-exit-code 1 -P export.py -- $W/Parts $w > out/exp_$w.txt 2>&1 || echo "EXPORT $w FAILED" & done; "$B" -b -t 1 --factory-startup --python-exit-code 1 -P export.py -- $W/Spaces iva > out/exp_iva.txt 2>&1 || echo "EXPORT iva FAILED"; wait )
cp Car{Hull,Deck,Island,Arms,Gear}{,_NRM}.dds Car{Hull,Deck,Island}_GLOW.dds $M/Parts/; [ -f CarGear_GLOW.dds ] && cp CarGear_GLOW.dds $M/Parts/; [ -f CarArms_GLOW.dds ] && cp CarArms_GLOW.dds $M/Parts/; rm -f $M/Parts/CarDeck.mu; cp CarIsland{,_NRM,_GLOW}.dds $M/Spaces/
cp out/dll/ELESupercarrier.dll $M/Plugins/; python gen_cfg.py && python craft.py; python check_cfg.py; python ../../blender/ship/mucheck.py $M/Parts/*.mu $M/Spaces/*.mu; find mod -type f | wc -l; du -sh mod
