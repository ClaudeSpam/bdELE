param([string]$Ksp,[int]$Timeout=560)
& 'D:\KSP_Dev\quiet.ps1' $Ksp   # test games make no sound
$log="$Ksp\KSP.log"; $s=Get-Date
$p=Start-Process "$Ksp\KSP_x64.exe" -WorkingDirectory $Ksp -ArgumentList '-batchmode -screen-width 1920 -screen-height 1080' -PassThru; $p.PriorityClass='BelowNormal'; $st='timeout'; $mem=0
while(((Get-Date)-$s).TotalSeconds -lt $Timeout){ Start-Sleep 3; $p.Refresh(); if($p.HasExited){$st="exited $($p.ExitCode)";break}; $mem=[math]::Max($mem,$p.WorkingSet64/1MB)
 $o="$Ksp\eletest_out.txt"
 if((Test-Path $o) -and (Get-Item $o).LastWriteTime -gt $s -and (Select-String $o -Pattern 'rt kc7 ->' -Quiet)){$st='menu';break} }
"STATE $st after $([int]((Get-Date)-$s).TotalSeconds)s peak $([int]$mem) MB"; Start-Sleep 2
if(-not $p.HasExited){ Stop-Process -Id $p.Id -Force }
