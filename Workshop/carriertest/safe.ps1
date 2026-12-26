$k = @(Get-Process KSP_x64 -ea 0)
$f = (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
if ($k.Count -eq 0 -and $f -ge 8) { 'go' } else { "wait: $($k.Path) free $([math]::Round($f,1)) GB" }
