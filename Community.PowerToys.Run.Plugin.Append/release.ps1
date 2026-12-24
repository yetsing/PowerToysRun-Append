$ErrorActionPreference = 'Stop'

Push-Location $PSScriptRoot
try {
    $name = 'Append'
    $assembly = "Community.PowerToys.Run.Plugin.$name"
    $version = "v$((Get-Content ./plugin.json | ConvertFrom-Json).Version)"
    $archs = @('x64', 'ARM64')
    $tempDir = "./out/$name"

    Remove-Item ./out/*.zip -Recurse -Force -ErrorAction Ignore
    foreach ($arch in $archs) {
        $releasePath = "./bin/$arch/Release/net9.0-windows"

        dotnet build -c Release -p:Platform=$arch
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet build failed for $arch"
        }

        if (Test-Path $tempDir) {
            Remove-Item "$tempDir/*" -Recurse -Force -ErrorAction Ignore
        }
        New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

        $items = @(
            "$releasePath/$assembly.deps.json",
            "$releasePath/$assembly.dll",
            "$releasePath/plugin.json",
            "$releasePath/Images"
        )
        Copy-Item $items "$tempDir" -Recurse -Force
        Compress-Archive "$tempDir" "./out/$name-$version-$arch.zip" -Force
    }

    Write-Host "Release archives created in ./out:"
    Get-ChildItem ./out/*.zip | Select-Object Name, Length
}
finally {
    Pop-Location
}
