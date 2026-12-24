param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [ValidateSet('x64', 'ARM64')]
    [string]$Platform = 'x64'
)

$ErrorActionPreference = 'Stop'

Push-Location $PSScriptRoot
try {
    $projectName = 'Append'
    $assembly = "Community.PowerToys.Run.Plugin.$projectName"
    $outputDir = Join-Path $PSScriptRoot "bin\$Platform\$Configuration\net9.0-windows"
    $dest = Join-Path $env:LOCALAPPDATA "Microsoft\PowerToys\PowerToys Run\Plugins\$projectName"

    if (-not (Test-Path (Join-Path $outputDir "$assembly.dll"))) {
        throw "Build output not found: $outputDir. Run 'dotnet build -c $Configuration -p:Platform=$Platform' first."
    }

    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'PowerToys'),
        (Join-Path $env:ProgramFiles 'PowerToys')
    )
    $ptPath = $candidates | Where-Object { Test-Path (Join-Path $_ 'PowerToys.exe') } | Select-Object -First 1
    if (-not $ptPath) {
        throw "PowerToys.exe not found in default installation directories."
    }

    $needsElevation = $ptPath.StartsWith($env:ProgramFiles, [System.StringComparison]::OrdinalIgnoreCase)

    $deployAction = {
        param($ptExe, $srcDir, $dstDir, $asmName)

        Get-Process -Name 'PowerToys*' -ErrorAction SilentlyContinue | Stop-Process -Force
        Start-Sleep -Milliseconds 500

        New-Item -ItemType Directory -Path $dstDir -Force | Out-Null
        $items = @(
            "$asmName.deps.json",
            "$asmName.dll",
            'plugin.json',
            'Images'
        )
        foreach ($item in $items) {
            Copy-Item (Join-Path $srcDir $item) $dstDir -Force -Recurse
        }

        Start-Process -FilePath $ptExe
    }

    $ptExe = Join-Path $ptPath 'PowerToys.exe'
    if ($needsElevation) {
        if (-not (Get-Command gsudo -ErrorAction SilentlyContinue)) {
            throw "PowerToys is installed under Program Files and requires elevation (install gsudo or run PowerShell as Administrator)."
        }
        gsudo {
            & $using:deployAction $using:ptExe $using:outputDir $using:dest $using:assembly
        }
    }
    else {
        & $deployAction $ptExe $outputDir $dest $assembly
    }

    Write-Host "Deployed $projectName ($Platform/$Configuration) to $dest and restarted PowerToys."
}
finally {
    Pop-Location
}
