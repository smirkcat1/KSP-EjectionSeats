# Feature test in the separate test install: presets and menu in the SPH, then a low and a high ejection, in one KSP
# start. Installs a small harness, prints its PASS/FAIL log and removes it again.
param([Parameter(Mandatory = $true)][string]$Out, [string]$Multi = "mk3Cockpit_Shuttle", [string]$Solo = "Mark1Cockpit", [switch]$Knock, [switch]$Abort, [switch]$Mass, [string]$Interval = "default", [string]$TestDir = "C:\KSP_EjectionTest")
$ErrorActionPreference = "Stop"
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent; $t = $TestDir
if (Get-Process KSP_x64 -ErrorAction SilentlyContinue) { throw "KSP is running - close it first" }
$b = & powershell -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1") -KspDir $t -Install; if ($LASTEXITCODE -ne 0) { $b; throw "build failed" }
$ships = Join-Path $t "saves\test\Ships\SPH"
$lines = Get-Content (Join-Path $ships "Auto-Saved Ship.craft")
foreach ($pair in @(@("DevMulti", $Multi), @("DevSolo", $Solo))) {
    # the saved plane's root part only, swapped for the wanted cockpit (top-level values, no modules)
    $o = New-Object Collections.Generic.List[string]; $depth = 0; $in = $false; $seen = 0
    foreach ($l in $lines) {
        $tr = $l.Trim()
        if (-not $in -and $tr -eq 'PART') { $in = $true; $depth = 0; $seen++; if ($seen -eq 1) { $o.Add($l) }; continue }
        if ($in) {
            if ($tr -eq '{') { $depth++; if ($depth -eq 1 -and $seen -eq 1) { $o.Add($l) }; continue }
            if ($tr -eq '}') { if ($depth -eq 1) { if ($seen -eq 1) { $o.Add($l) }; $in = $false }; $depth--; continue }
            if ($seen -eq 1 -and $depth -eq 1 -and $tr -notmatch '^(link|attN|srfN|sym) =') { if ($tr -match '^part = ') { $o.Add("`tpart = " + $pair[1].Replace("_", ".") + "_4292993932") } else { $o.Add($l) } }
            continue
        }
        $o.Add($l)
    }
    Set-Content (Join-Path $ships "$($pair[0]).craft") $o -Encoding ascii
}
$m = Join-Path $t "KSP_x64_Data\Managed"; $hd = Join-Path $t "GameData\zDevFeatures"; New-Item -ItemType Directory -Force $hd | Out-Null
$ra = (@("mscorlib.dll", "System.dll", "System.Core.dll", "Assembly-CSharp.dll", "Assembly-CSharp-firstpass.dll") + (Get-ChildItem $m -Filter "UnityEngine*.dll").Name | ForEach-Object { "/r:`"$m\$_`"" }) -join " "
$p = Start-Process "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -NoNewWindow -Wait -PassThru -ArgumentList "/nologo /noconfig /nostdlib /target:library /nowarn:0618,0219 /out:`"$hd\zDevFeatures.dll`" $ra /r:`"$t\GameData\000_Harmony\0Harmony.dll`" /r:`"$root\GameData\EjectionSeats\Plugins\EjectionSeats.dll`" `"$PSScriptRoot\zDevFeatures.cs`""
if ($p.ExitCode -ne 0) { Remove-Item $hd -Recurse -Force; throw "harness build failed" }
$pd = Join-Path $t "GameData\EjectionSeats\PluginData"; New-Item -ItemType Directory -Force $pd | Out-Null
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
if ($Abort) { New-Item -ItemType Directory -Force $Out | Out-Null; Set-Content (Join-Path $Out "abort.txt") "1" }   # -Abort: whole crew, one Abort press
if ($Mass) { New-Item -ItemType Directory -Force $Out | Out-Null; Set-Content (Join-Path $Out "mass.txt") $Interval }   # -Mass -Multi mk3CrewCabin: a full cabin, frame times
Set-Content (Join-Path $pd "features.flag") $(if ($Knock -or $Abort -or $Mass) { $Out, "knock" } else { $Out }) -Encoding ascii   # -Knock: only measure how much an ejection turns the craft
$save = Join-Path $t "saves\test\persistent.sfs"; $keep = Join-Path ([IO.Path]::GetTempPath()) "devfeatures_persistent.sfs"; Copy-Item $save $keep -Force   # the test flights must not change the save
$g = Start-Process (Join-Path $t "KSP_x64.exe") -WorkingDirectory $t -PassThru; $end = (Get-Date).AddMinutes(5); $state = "timeout"
try { while ((Get-Date) -lt $end) { Start-Sleep 1; if (Test-Path (Join-Path $Out "done.txt")) { $state = "done"; break }; if ($g.HasExited) { $state = "exited"; break } } }
finally {
    Start-Sleep 1; if (-not $g.HasExited) { Stop-Process -Id $g.Id -Force }; Start-Sleep 1
    Copy-Item $keep $save -Force
    Remove-Item (Join-Path $pd "features.flag") -Force -ErrorAction SilentlyContinue; Remove-Item $hd -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $ships "DevMulti.*"), (Join-Path $ships "DevSolo.*") -Force -ErrorAction SilentlyContinue
}
"result=$state"; if (Test-Path (Join-Path $Out "log.txt")) { Get-Content (Join-Path $Out "log.txt") }
