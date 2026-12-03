param([string]$GameRoot='<GameRoot>')
$ErrorActionPreference='Stop'
$mods=Join-Path $GameRoot 'Modules'
$tools=Join-Path $PSScriptRoot 'toolchain'
$fx=Join-Path $tools 'microsoft.netframework.referenceassemblies.net472\build\.NETFramework\v4.7.2'
$csc=Join-Path $tools 'microsoft.net.compilers.toolset\tasks\net472\csc.exe'
$desktopBin='bin\Win64_Shipping_Client'
foreach ($pack in @(
    @{Id='ClanManagement'; Title='家族军团与同伴管理'; Parts=@('AstralJarl_CompanionPlus','ClanArmy')},
    @{Id='SettlementServices'; Title='城镇捐粮与俘虏招募'; Parts=@('DonateFoodToSettlement','Prisoner Conscription')}
)) {
    $out=Join-Path $PSScriptRoot ('改版模组\'+$pack.Id)
    $bin=Join-Path $out $desktopBin
    New-Item -ItemType Directory -Path $bin -Force | Out-Null
    [xml]$manifest='<Module><Name/><Id/><Version value="v1.0.0"/><SingleplayerModule value="true"/><MultiplayerModule value="false"/><DependedModules/><IncompatibleModules/><SubModules/><Xmls/></Module>'
    $manifest.SelectSingleNode('/Module/Name').SetAttribute('value',$pack.Title)
    $manifest.SelectSingleNode('/Module/Id').SetAttribute('value',$pack.Id)
    $dependencies=[Collections.Generic.List[string]]::new()
    foreach ($part in $pack.Parts) {
        $source=Join-Path $mods $part
        [xml]$origin=Get-Content -LiteralPath "$source\SubModule.xml" -Raw -Encoding UTF8
        foreach ($node in $origin.SelectNodes('/Module/DependedModules/DependedModule')) {
            if (!$dependencies.Contains($node.Id)) { $dependencies.Add($node.Id) }
        }
        $conflict=$manifest.CreateElement('Module')
        $conflict.SetAttribute('Id',$origin.Module.Id.value)
        [void]$manifest.SelectSingleNode('/Module/IncompatibleModules').AppendChild($conflict)
        foreach ($sub in $origin.SelectNodes('/Module/SubModules/SubModule')) {
            $entry=$manifest.ImportNode($sub,$true)
            if ($pack.Id -eq 'SettlementServices') {
                if ($manifest.SelectSingleNode('/Module/SubModules/SubModule')) { continue }
                $entry.Name.SetAttribute('value','SettlementServices')
                $entry.DLLName.SetAttribute('value','SettlementServices.dll')
                $entry.SubModuleClassType.SetAttribute('value','SettlementServices.SubModule')
            } else {
                Copy-Item -LiteralPath (Join-Path "$source\$desktopBin" $entry.DLLName.value) -Destination $bin -Force
            }
            [void]$manifest.SelectSingleNode('/Module/SubModules').AppendChild($entry)
        }
        if (Test-Path "$source\ModuleData") { Copy-Item -LiteralPath "$source\ModuleData" -Destination $out -Recurse -Force }
    }
    foreach ($id in $dependencies) {
        $dep=$manifest.CreateElement('DependedModule')
        $dep.SetAttribute('Id',$id)
        [void]$manifest.SelectSingleNode('/Module/DependedModules').AppendChild($dep)
    }
    if ($pack.Id -eq 'SettlementServices') {
        $src=Join-Path $PSScriptRoot 'src\SettlementServices'
        $files=@(Get-ChildItem -Path "$src\SubModule.cs","$src\DonateFoodToSettlement\DonateFoodToSettlement\*.cs","$src\Prisoner Conscription\PrisonerConscription\*.cs" -File | Where-Object { $_.Directory.Name -ne 'Properties' -and $_.Name -notin @('DonateFoodToSettlementSubModule.cs','MainSubModule.cs') } | ForEach-Object FullName)
        $refs=@('mscorlib','System','System.Core' | ForEach-Object { "$fx\$_.dll" })
        $refs+="$fx\Facades\netstandard.dll"
        $refs+=@('CampaignSystem','Core','Engine','Library','Localization','MountAndBlade','ObjectSystem','DotNet','SaveSystem' | ForEach-Object { "$GameRoot\$desktopBin\TaleWorlds.$_.dll" })
        $refs+="$mods\Bannerlord.MBOptionScreen\$desktopBin\MCMv5.dll"
        $arguments=@($refs | ForEach-Object { '/reference:'+$_ })
        & $csc /nologo /nostdlib /noconfig /target:library /deterministic /optimize+ "/out:$bin\SettlementServices.dll" @arguments @files
        if ($LASTEXITCODE) { throw 'SettlementServices compilation failed' }
    }
    $manifest.Save("$out\SubModule.xml")
}



