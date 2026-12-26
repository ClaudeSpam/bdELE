# both.sh <steps Retooled|-> <steps plain|-> <secs> : side by side
cd /d/KSP_Dev; powershell -NoProfile -c "'free GB ' + [math]::Round((gcim Win32_OperatingSystem).FreePhysicalMemory/1MB,1)"
[ "$1" != - ] && (G=KSP_CarrierTest bash carriertest/run.sh "$1" $3 "$4" > carriertest/r_rt.txt 2>&1) & [ "$2" != - ] && (G=KSP_CarrierStock bash carriertest/run.sh "$2" $3 "$4" > carriertest/r_st.txt 2>&1) & wait
[ "$1" != - ] && { echo "=== RETOOLED"; cat carriertest/r_rt.txt; }; [ "$2" != - ] && { echo "=== PLAIN"; cat carriertest/r_st.txt; }; true
