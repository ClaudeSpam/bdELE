# chain.sh "<craft>" <tag> : waits for my running test to end, then runs the next one and reports; stops if the user opens their game
O=/d/KSP_Dev/KSP_Stock3/eletest_out.txt; user(){ powershell -NoProfile -c "if(Get-Process KSP_x64 -EA SilentlyContinue | ?{\$_.Path -like '*KSP_Retooled\KSP_x64.exe'}){exit 0}else{exit 1}"; }
if [ "$3" = wait ]; then until tr -d '\0' < $O | grep -q "done all"; do sleep 4; done; cp $O /d/KSP_Dev/lifttest/prev.txt; fi
user && { echo "USER GAME OPEN, not started"; exit; }
cd /d/KSP_Dev/lifttest; rm -f $O; (nohup bash shiprun.sh "$1" 900 /d/KSP_Dev/lifttest/c_$2.txt > r_$2.txt 2>&1 &)
sleep 20; for i in $(seq 1 230); do sleep 4; [ -f $O ] && tr -d '\0' < $O | grep -q "done all" && break; user && { echo "USER OPENED GAME"; break; }; done
date; tr -d '\0' < $O > out_$2.txt; sed 's/| hover.*//' out_$2.txt | cut -c1-420
