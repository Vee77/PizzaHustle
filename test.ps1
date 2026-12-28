# Core self-test, then a Windows build that plays two orders by itself and saves pictures to TestOutput.
#   powershell -ExecutionPolicy Bypass -File test.ps1            (-Core: logic only, -NoBuild: replay only)
param([switch]$Core, [switch]$NoBuild)
$p = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
function Invoke-Unity($method, $log, $extra) {
    $a = "-batchmode -projectPath `"$p\Unity`" -executeMethod $method -logFile `"$p\$log`" $extra"
    $r = Start-Process $unity -ArgumentList $a -PassThru -Wait
    Select-String "$p\$log" -Pattern "error CS|Shader error|^PHTEST|^PHBUILD" | Select-Object -ExpandProperty Line -Unique | Out-Host
    return $r.ExitCode
}
if (-not $NoBuild) {
    if ((Invoke-Unity "PizzaHustle.EditorTools.CoreTest.Run" "unity-test.log" "") -ne 0) { exit 1 }
    if ($Core) { exit 0 }
    if ((Invoke-Unity "PizzaHustle.EditorTools.Build.Windows" "unity-build.log" "-buildTarget StandaloneWindows64") -ne 0) { exit 1 }
}
Remove-Item "$p\TestOutput" -Recurse -Force -ErrorAction SilentlyContinue
$g = Start-Process "$p\Builds\Windows\PizzaHustle.exe" -ArgumentList "-autotest `"$p\TestOutput`" -screen-width 1688 -screen-height 780 -screen-fullscreen 0 -logFile `"$p\player.log`"" -PassThru
if (-not $g.WaitForExit(180000)) { "test still running, stopping it"; $g.Kill() }
Get-Content "$p\TestOutput\report.txt" -ErrorAction SilentlyContinue
Select-String "$p\player.log" -Pattern "Exception" -Context 0,4 | Select-Object -First 5
