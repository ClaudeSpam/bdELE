# quiet.ps1 <game folder> : sound off for a test game about to start. Does nothing to the user's own copies.
param([string]$Ksp)
$f=Join-Path $Ksp 'settings.cfg'; $n=Split-Path $Ksp.TrimEnd('\') -Leaf
if ($n -notin 'KSP_Retooled','KSP_Stock' -and (Test-Path $f)) { $t=[IO.File]::ReadAllText($f); $u=[regex]::Replace($t,'(?m)^((MASTER|SHIP|AMBIENCE|MUSIC|UI|VOICE)_VOLUME = )[0-9.]+','${1}0'); if($u -ne $t){ [IO.File]::WriteAllText($f,$u) } }
