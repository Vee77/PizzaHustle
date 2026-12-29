$p = "C:\GameDev\PizzaHustle"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$r = Start-Process $unity -ArgumentList "-batchmode -projectPath `"$p\Unity`" -executeMethod PizzaHustle.EditorTools.AuditProbe.Run -logFile `"$p\sim.log`"" -PassThru -Wait
Select-String "$p\sim.log" -Pattern "error CS|Exception|^PHINFO probe" | Select-Object -ExpandProperty Line -Unique -First 10
exit $r.ExitCode
