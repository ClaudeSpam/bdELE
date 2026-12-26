# like hidden_t.ps1, but a load that stops writing its log for 60 s is ended and started once more (only the game this script started)
param([string]$Ksp,[string]$Until,[int]$Timeout=560)
& 'D:\KSP_Dev\quiet.ps1' $Ksp   # test games make no sound
$log="$Ksp\KSP.log"; $s=Get-Date; $st='timeout'; $mem=0; $tries=1
function Start-Game { $q=Start-Process "$Ksp\KSP_x64.exe" -WorkingDirectory $Ksp -ArgumentList '-batchmode -screen-width 1920 -screen-height 1080' -PassThru; $q.PriorityClass='BelowNormal'; $q }
$p=Start-Game; $size=0; $moved=Get-Date
while(((Get-Date)-$s).TotalSeconds -lt $Timeout){ Start-Sleep 3; $p.Refresh(); if($p.HasExited){$st="exited $($p.ExitCode)";break}; $mem=[math]::Max($mem,$p.WorkingSet64/1MB)
 $n=0; if(Test-Path $log){$n=(Get-Item $log).Length}; if($n -ne $size){$size=$n;$moved=Get-Date}
 if(((Get-Date)-$moved).TotalSeconds -gt 60 -and -not (Test-Path "$Ksp\eletest_out.txt")){ "STALL cpu $([int]$p.CPU)s last line: $(Get-Content $log -Tail 1)"; if($tries -ge 2){$st='stalled twice';break}; $tries++; Stop-Process -Id $p.Id -Force; Start-Sleep 3; $p=Start-Game; $moved=Get-Date }
 if((Test-Path $log) -and (Get-Item $log).LastWriteTime -gt $s -and (Select-String $log -Pattern $Until -Quiet)){$st='menu';break} }
"STATE $st after $([int]((Get-Date)-$s).TotalSeconds)s peak $([int]$mem) MB, starts $tries"; if(-not $p.HasExited){ Start-Sleep 4; Stop-Process -Id $p.Id -Force }
