# Core self-test, then a development build that plays the game by itself and saves pictures to TestOutput.
# The build to hand out (no developer mode) is made with -Release.
# -Campaign plays all missions through the kitchen instead (long).
#   powershell -ExecutionPolicy Bypass -File test.ps1            (-Core: logic only, -NoBuild: replay only)
param([switch]$Core, [switch]$NoBuild, [switch]$Release, [switch]$Campaign)
$p = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
function Invoke-Unity($method, $log, $extra) {
    $a = "-batchmode -projectPath `"$p\Unity`" -executeMethod $method -logFile `"$p\$log`" $extra"
    $r = Start-Process $unity -ArgumentList $a -PassThru -Wait
    Select-String "$p\$log" -Pattern "error CS|Shader error|^PHTEST|^PHBUILD|^PHINFO" | Select-Object -ExpandProperty Line -Unique | Out-Host
    return $r.ExitCode
}
if ($Release) {
    exit (Invoke-Unity "PizzaHustle.EditorTools.Build.Windows" "unity-build-release.log" "-buildTarget StandaloneWindows64")
}
if (-not $NoBuild) {
    if ((Invoke-Unity "PizzaHustle.EditorTools.CoreTest.Run" "unity-test.log" "") -ne 0) { exit 1 }
    if ($Core) { exit 0 }
    if ((Invoke-Unity "PizzaHustle.EditorTools.Build.WindowsDev" "unity-build.log" "-buildTarget StandaloneWindows64") -ne 0) { exit 1 }
}
Remove-Item "$p\TestOutput" -Recurse -Force -ErrorAction SilentlyContinue
$g = Start-Process "$p\Builds\WindowsDev\PizzaHustle.exe" -ArgumentList "-autotest `"$p\TestOutput`" -screen-width 1688 -screen-height 780 -screen-fullscreen 0 -logFile `"$p\player.log`" $(if ($Campaign) { '-campaign' })" -PassThru
if (-not $g.WaitForExit($(if ($Campaign) { 3600000 } else { 480000 }))) { "test still running, stopping it"; $g.Kill() }
Get-Content "$p\TestOutput\report.txt" -ErrorAction SilentlyContinue
Select-String "$p\player.log" -Pattern "Exception" -Context 0,4 | Select-Object -First 5
