# waits for at least 14 GB free (checked twice) and at most 2 other games, then runs crate.sh one copy at a time
room() { powershell -NoProfile -c "if(@(Get-Process KSP_x64 -ea 0).Count -le 2 -and (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -ge 14){exit 0}; exit 1"; }
hold() { for i in $(seq 90); do room && sleep 15 && room && return 0; sleep 20; done; return 1; }
cd /d/KSP_Dev
hold || { echo "NO ROOM"; exit 4; }; echo "=== PLAIN"; G=KSP_LoadStock bash loadtest/crate.sh scud,edit 900 | cut -c1-330
hold || { echo "NO ROOM"; exit 4; }; echo "=== RETOOLED"; G=KSP_LoadTest bash loadtest/crate.sh scud,edit 700 | cut -c1-330
