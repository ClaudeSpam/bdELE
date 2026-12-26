#!/bin/bash
# closes only my hidden KSP_Stock3 copy
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='KSP_x64.exe'\" | % { if (\$_.ExecutablePath -like 'D:\\KSP_Dev\\KSP_Stock3\\*' -and \$_.CommandLine -match 'batchmode') { \"closing my copy \$(\$_.ProcessId)\"; Stop-Process -Id \$_.ProcessId -Force } else { 'other game running: '+\$_.ExecutablePath } }"; sleep 4
