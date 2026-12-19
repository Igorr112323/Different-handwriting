param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path "$fx\csc.exe")) { $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $dir = (New-Item -Type Directory -Force build).FullName
    $pack = "$dir\Pocherk.g.resources"
    $writer = New-Object System.Resources.ResourceWriter($pack)
    try {
        Get-ChildItem fonts -File | ForEach-Object {
            $writer.AddResource("fonts/" + $_.Name, [IO.File]::OpenRead($_.FullName), $true)
        }
    } finally { $writer.Close() }
    $argsCSC = @('/nologo','/optimize+','/codepage:65001','/platform:anycpu',
        "/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll",
        "/r:$fx\WPF\PresentationFramework.dll","/r:$fx\System.Xaml.dll",
        "/resource:$pack,Pocherk.g.resources",'/resource:src/Window.xaml,Window.xaml','/win32icon:app.ico','/win32manifest:app.manifest')
    & "$fx\csc.exe" @argsCSC /target:winexe /out:build\Pocherk.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    Write-Output "$dir\Pocherk.exe"
    if ($Test) {
        $argsTest = $argsCSC -replace 'Pocherk.g.resources$', 'Checks.g.resources'
        & "$fx\csc.exe" @argsTest /target:exe /main:Tests /out:build\Checks.exe src\*.cs tests\*.cs
        if ($LASTEXITCODE) { throw 'Test build failed' }
        & "$dir\Checks.exe"
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
} finally { Pop-Location }

