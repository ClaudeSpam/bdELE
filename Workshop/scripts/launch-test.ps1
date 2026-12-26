# Launches one KSP copy, waits for the main menu (or an exit / timeout), reports log problems, then closes it.
param([string]$Ksp, [int]$Timeout = 300, [string]$Until = 'to MAINMENU', [int]$Linger = 8, [switch]$KeepOpen)
$log = Join-Path $Ksp 'KSP.log'
$start = Get-Date
$p = Start-Process (Join-Path $Ksp 'KSP_x64.exe') -WorkingDirectory $Ksp -ArgumentList '-popupwindow -screen-fullscreen 0 -screen-width 1920 -screen-height 1080' -PassThru
$state = 'timeout'
while (((Get-Date) - $start).TotalSeconds -lt $Timeout) {
    Start-Sleep 2
    if ($p.HasExited) { $state = "exited, code $($p.ExitCode)"; break }
    if ((Test-Path $log) -and (Get-Item $log).LastWriteTime -gt $start -and (Select-String $log -Pattern $Until -Quiet)) { $state = 'reached'; break }
}
"STATE: $state after $([int]((Get-Date) - $start).TotalSeconds)s (pid $($p.Id))"
Start-Sleep $Linger
if (Test-Path $log) {
    '--- ELE'
    Select-String $log -Pattern '\[BDArmoryAvionics\]|KSPAssembly ''BDArmoryAvionics|\[ELE' | Select-Object -First 40 | ForEach-Object { $_.Line.Substring(0, [math]::Min(260, $_.Line.Length)) }
    '--- errors'
    Select-String $log -Pattern '^\[(ERR|EXC)|ReflectionTypeLoad|HarmonyException|MissingMethod|TypeLoadException|MissingField' |
        ForEach-Object { $_.Line -replace '^\[(\w+) [\d:.]+\]', '[$1]' } | Group-Object | Sort-Object Count -Descending |
        Select-Object -First 30 | ForEach-Object { "$($_.Count)x $($_.Name.Substring(0, [math]::Min(300, $_.Name.Length)))" }
}
if (-not $KeepOpen -and -not $p.HasExited) {
    [void]$p.CloseMainWindow()
    if (-not $p.WaitForExit(12000)) { Stop-Process -Id $p.Id -Force }
}
exit 0
