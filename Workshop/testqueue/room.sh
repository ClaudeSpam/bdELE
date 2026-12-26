# room.sh <most other games> <free GB>: waits up to 4 h, needs room twice in a row; gives up while the user's own game is open
ok() { powershell -NoProfile -c "\$g=@(Get-Process KSP_x64 -ea 0); if(\$g | ? { -not \$_.Path -or \$_.Path -like 'D:\KSP_Dev\KSP_Retooled\*' }){exit 1}; if(\$g.Count -le $1 -and (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -ge $2){exit 0}; exit 1"; }
for i in $(seq 700); do ok $1 $2 && sleep 10 && ok $1 $2 && exit 0; sleep 10; done; echo "NO ROOM"; exit 4
