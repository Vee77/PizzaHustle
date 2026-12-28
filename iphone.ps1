# Exports the iPhone project from Unity and sends it to GitHub, where a Mac compiles it.
#   powershell -ExecutionPolicy Bypass -File iphone.ps1          (add -NoExport to re-send the last export)
# The Mac sends the finished app to TestFlight (and keeps a spare "PizzaHustle-ipa" under Actions).
param([switch]$NoExport)
$ErrorActionPreference = "Stop"
$p = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$remote = git -C $p remote get-url origin

if (-not $NoExport) {
    $a = "-batchmode -quit -buildTarget iOS -projectPath `"$p\Unity`" -executeMethod PizzaHustle.EditorTools.Build.IOS -logFile `"$p\unity-build.log`""
    $b = Start-Process $unity -ArgumentList $a -PassThru -Wait
    Select-String "$p\unity-build.log" -Pattern "error CS|Shader error|PHBUILD" | Select-Object -ExpandProperty Line -Unique
    if ($b.ExitCode -ne 0) { exit 1 }
}

# a throwaway repository holding only the latest export, so old builds do not pile up
$work = Join-Path $env:TEMP "pizza-hustle-ios"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force "$work\.github\workflows" | Out-Null
Copy-Item "$p\ci\ios.yml" "$work\.github\workflows\ios.yml"
# Windows' own tar: Git's one reads C: as a remote machine. Never send an old package if packing fails.
if (Test-Path "$p\Builds\ios.tar.gz") { Remove-Item "$p\Builds\ios.tar.gz" }
& "$env:SystemRoot\System32\tar.exe" -czf "$p\Builds\ios.tar.gz" -C "$p\Builds\iOS" .
if ($LASTEXITCODE -ne 0) { "Packing failed, nothing sent."; exit 1 }

$in = [IO.File]::OpenRead("$p\Builds\ios.tar.gz")
$buffer = New-Object byte[] (90MB)
$i = 0
while (($n = $in.Read($buffer, 0, $buffer.Length)) -gt 0) {
    $out = [IO.File]::Create(("{0}\ios.tar.gz.part{1:D2}" -f $work, $i++))
    $out.Write($buffer, 0, $n)
    $out.Close()
}
$in.Close()

git -C $work init -q -b ios-export
git -C $work config user.name (git -C $p config user.name)
git -C $work config user.email (git -C $p config user.email)
git -C $work add -A
git -C $work commit -q -m "iPhone export"
git -C $work push -f $remote ios-export
if ($LASTEXITCODE -ne 0) { exit 1 }
"Sent. A Mac is now building it for TestFlight: watch the Actions tab."
