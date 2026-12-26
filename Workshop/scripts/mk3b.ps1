foreach($sub in '','\GameData'){ foreach($i in Get-ChildItem "D:\KSP_Dev\KSP_Stock2$sub" -Force){ $t="D:\KSP_Dev\KSP_Stock3$sub\"+$i.Name
 if(($i.Attributes -band [IO.FileAttributes]::ReparsePoint) -and -not (Test-Path $t)){ New-Item -ItemType Junction -Path $t -Target (@($i.Target)[0]) | Out-Null } } }
Get-ChildItem D:\KSP_Dev\KSP_Stock3,D:\KSP_Dev\KSP_Stock3\GameData | ? LinkType | % Name
