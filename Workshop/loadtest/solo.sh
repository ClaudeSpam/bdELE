# solo.sh <copy> <list> <secs>: waits until no KSP runs and 8 GB is free, then one test game
room() { powershell -NoProfile -c "if(@(Get-Process KSP_x64 -ea 0).Count -eq 0 -and (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -ge 8){exit 0}; exit 1"; }
for i in $(seq 260); do room && sleep 8 && room && { cd /d/KSP_Dev; echo "=== $1 $2"; G=$1 bash loadtest/crate.sh $2 $3 | cut -c1-330; exit; }; sleep 12; done; echo "NO ROOM"
