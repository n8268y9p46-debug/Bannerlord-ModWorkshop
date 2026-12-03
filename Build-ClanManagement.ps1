$ErrorActionPreference="Stop"
$w=$PSScriptRoot
$g="<GameRoot>"
$m="$g\Modules"
$src="$w\src\ClanManagement"
$out="$w\源码融合版\ClanManagement"
$bin="$out\bin\Win64_Shipping_Client"
New-Item -ItemType Directory $bin -Force | Out-Null
$fx="$w\toolchain\microsoft.netframework.referenceassemblies.net472\build\.NETFramework\v4.7.2"
$refs=@("$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll","$fx\Facades\netstandard.dll","$m\Bannerlord.Harmony\bin\Win64_Shipping_Client\0Harmony.dll","$m\Bannerlord.MBOptionScreen\bin\Win64_Shipping_Client\MCMv5.dll")
$refs+=@(Get-ChildItem "$g\bin\Win64_Shipping_Client\TaleWorlds.*.dll" -Exclude TaleWorlds.Native.dll | ForEach-Object FullName)
$argsList=@($refs|ForEach-Object {"/reference:$_"})
$files=@(Get-ChildItem $src -Recurse -Filter *.cs|Where-Object {$_.FullName -notmatch '\\(Properties|obj|bin)\\'}|ForEach-Object FullName)
& "$w\toolchain\microsoft.net.compilers.toolset\tasks\net472\csc.exe" /nologo /noconfig /nostdlib /target:library /optimize+ /deterministic "/out:$bin\ClanManagement.dll" @argsList @files
if($LASTEXITCODE){throw "Compilation failed"}
[xml]$x=Get-Content "$w\改版模组\ClanManagement\SubModule.xml" -Raw
$entries=@($x.Module.SubModules.SubModule)
[void]$entries[1].ParentNode.RemoveChild($entries[1])
$entries[0].Name.SetAttribute("value","ClanManagement")
$entries[0].DLLName.SetAttribute("value","ClanManagement.dll")
$entries[0].SubModuleClassType.SetAttribute("value","ClanManagement.ClanModule")
$x.Save("$out\SubModule.xml")
Copy-Item "$m\AstralJarl_CompanionPlus\ModuleData" $out -Recurse -Force

