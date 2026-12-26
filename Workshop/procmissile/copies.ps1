# Makes this project's own small test games. Copies from the test source copies only; never touches the user's play copy.
(Get-Process -Id $PID).PriorityClass='Idle'
$ex='GameData','saves','Screenshots','Logs','AutoSpawn','Blueprints','thumbs','PluginData','Licenses'
foreach($x in @(@('KSP_Stock','KSP_FoundryStock','000_Harmony','000_SerializationFix','BDArmory','KSPCommunityFixes','PhysicsRangeExtender','ROUtils','Squad'),@('KSP_Retooled2','KSP_FoundryRetooled','000_Harmony','BDArmory','PhysicsRangeExtender','Retooled','Squad'))){
 $a="D:\KSP_Dev\$($x[0])"; $b="D:\KSP_Dev\$($x[1])"
 robocopy $a $b /E /XJ /MT:2 /XD ($ex | %{ "$a\$_" }) /XF KSP.log eletest_* /NFL /NDL /NP /NJH | Select-String 'Files|Bytes'
 foreach($m in $x[2..20]){ robocopy "$a\GameData\$m" "$b\GameData\$m" /E /MT:2 /NFL /NDL /NP /NJH /NJS | Out-Null }
 Copy-Item "$a\GameData\ModuleManager.4.4.1.dll" "$b\GameData\"; New-Item -ItemType Directory -Force "$b\saves","$b\Screenshots" | Out-Null; "$b ready"
}
