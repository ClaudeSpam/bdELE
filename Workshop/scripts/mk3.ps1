$a='D:\KSP_Dev\KSP_Stock2'; $m='D:\KSP_Dev\KSP_Stock'; $b='D:\KSP_Dev\KSP_Stock3'
if(Test-Path $b){"exists";exit}
New-Item -ItemType Directory $b,"$b\GameData" | Out-Null
function Sync-Level($from,$to,$own){ foreach($i in Get-ChildItem $from -Force){ $t=Join-Path $to $i.Name
  if($i.Name -eq 'GameData' -and $to -eq $b){continue}
  if($i.Attributes -band [IO.FileAttributes]::ReparsePoint){ New-Item -ItemType Junction -Path $t -Target $i.Target | Out-Null }
  elseif($i.PSIsContainer){ if($i.Name -in 'BDArmoryAvionics'){continue}; Copy-Item $i.FullName $t -Recurse }
  elseif($i.Name -notmatch '^eletest_|^KSP\.log|^round_|ModuleManager\.(Config|Physics|Tech)|PartDatabase'){ Copy-Item $i.FullName $t } } }
Sync-Level $a $b; Sync-Level "$a\GameData" "$b\GameData"
Get-ChildItem "$b","$b\GameData" | select Name,LinkType | ft -auto
