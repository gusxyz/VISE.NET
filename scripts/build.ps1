[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [ValidateSet('windows-x64-vs2026', 'windows-x64-vs2022')]
    [string]$Preset = 'windows-x64-vs2026',

    [switch]$OfflineSmoke
)

$ErrorActionPreference = 'Stop'

function Invoke-BuildCommand {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed with exit code $LASTEXITCODE."
    }
}

Push-Location (Join-Path $PSScriptRoot '..')
try {
    $buildDirectory = Join-Path 'out/native' $Preset
    $smokeOption = 'OFF'
    if ($OfflineSmoke) {
        $smokeOption = 'ON'
    }

    Invoke-BuildCommand cmake @('--preset', $Preset, "-DVISE_NET_BUILD_OFFLINE_SMOKE=$smokeOption")
    Invoke-BuildCommand cmake @('--build', $buildDirectory, '--config', $Configuration, '--parallel')

    if ($OfflineSmoke) {
        Invoke-BuildCommand ctest @('--test-dir', $buildDirectory, '-C', $Configuration,
            '--output-on-failure', '--no-tests=error')
    }
}
finally {
    Pop-Location
}
