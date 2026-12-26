# stops only the hidden KSP_Stock3 game if the user's own game opens; ends when the hidden game ends
Start-Sleep 15
while($true){ $all=Get-CimInstance Win32_Process -Filter "Name='KSP_x64.exe'"; $mine=$all|?{$_.ExecutablePath -like 'D:\KSP_Dev\KSP_Stock3\*'}; $user=$all|?{$_.ExecutablePath -like 'D:\KSP_Dev\KSP_Retooled\*'}
 if(-not $mine){break}; if($user){ $mine|%{Stop-Process -Id $_.ProcessId -Force}; "GUARD: user's game opened, hidden test stopped" | Out-File D:\KSP_Dev\lifttest\guard.txt -Append; break }; Start-Sleep 3 }
