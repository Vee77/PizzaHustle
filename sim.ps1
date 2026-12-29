# Plays the whole career in code many times; the report is docs/sim/career.txt. Changes nothing in the game.
$p = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$r = Start-Process $unity -ArgumentList "-batchmode -projectPath `"$p\Unity`" -executeMethod PizzaHustle.EditorTools.CareerSim.Run -logFile `"$p\sim.log`"" -PassThru -Wait
Select-String "$p\sim.log" -Pattern "error CS|Exception|^PHINFO simulation" | Select-Object -ExpandProperty Line -Unique -First 10
exit $r.ExitCode
