# both.sh <steps Retooled|-> <steps plain|-> <secs> : side by side
cd /d/KSP_Dev; powershell -NoProfile -c "'free GB ' + [math]::Round((gcim Win32_OperatingSystem).FreePhysicalMemory/1MB,1)"
[ "$1" != - ] && (G=KSP_CarrierTest bash carriertest/run3.sh "$1" $3 "$4" > carriertest/r3_rt.txt 2>&1) & [ "$2" != - ] && (G=KSP_CarrierStock bash carriertest/run3.sh "$2" $3 "$4" > carriertest/r3_st.txt 2>&1) & wait
[ "$1" != - ] && { echo "=== RETOOLED"; cat carriertest/r3_rt.txt; }; [ "$2" != - ] && { echo "=== PLAIN"; cat carriertest/r3_st.txt; }; true
