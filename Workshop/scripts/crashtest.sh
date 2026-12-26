# crashtest.sh old|new : camera and ejection after a crash, in KSP_Retooled2, with the installed (old) or the new plugin
cd /d/KSP_Dev; powershell -NoProfile -Command "Get-Process KSP_x64 -EA SilentlyContinue | select -exp Path" | grep -E 'KSP_Retooled2?\\' && exit 1
T=KSP_Retooled2/GameData; if [ $1 = old ]; then cp pack/dll/*.dll $T/BDArmoryAvionics/Plugins/; else cp pack/build/out_stock/BDArmoryAvionics.dll $T/BDArmoryAvionics/Plugins/; cp pack/build/out_retooled/BDArmoryAvionics.dll $T/BDArmoryAvionics/Plugins/BDArmoryAvionics.zRetooled.dll; fi
cp pack/HeavyLoader.cfg $T/BDArmoryAvionics/Parts/Loaders/; cp eletest/out/ELETest.dll $T/ELETest/
{ printf "wait 4\nclear\n"; [ $1 = new ] && printf "pack ELE Missile Carrier Scud|ELE Missile Carrier Tomahawk|ELE Meridian Tanker\n"; printf "crash ELE Kestrel\nquit\n"; } > crash_cmd.txt
G=KSP_Retooled2 CRAFT="ELE Kestrel" bash ele/run_ui_any.sh crash$1 420 < crash_cmd.txt > crash_out_$1.txt 2>&1; cp KSP_Retooled2/KSP.log crash_$1.log
grep -E "ELETest\] (crash|pack)|camera follow|jecting|Eject " crash_$1.log | cut -c1-260; grep "^\[EXC" crash_$1.log | cut -c15-180 | sort | uniq -c
