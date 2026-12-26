param([string]$Ksp,[int]$Timeout=560)
$log="$Ksp\KSP.log"; $s=Get-Date
$p=Start-Process "$Ksp\KSP_x64.exe" -WorkingDirectory $Ksp -ArgumentList '-batchmode' -PassThru; $p.PriorityClass='BelowNormal'; $st='timeout'; $mem=0
while(((Get-Date)-$s).TotalSeconds -lt $Timeout){ Start-Sleep 3; $p.Refresh(); if($p.HasExited){$st="exited $($p.ExitCode)";break}; $mem=[math]::Max($mem,$p.WorkingSet64/1MB)
 if((Test-Path $log) -and (Get-Item $log).LastWriteTime -gt $s -and (Select-String $log -Pattern 'to MAINMENU' -Quiet)){$st='menu';break} }
"STATE $st after $([int]((Get-Date)-$s).TotalSeconds)s peak $([int]$mem) MB"; Start-Sleep 8
if(-not $p.HasExited){ Stop-Process -Id $p.Id -Force }
