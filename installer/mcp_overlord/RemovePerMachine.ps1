param(
    [string]$Code,
    [string]$Msi,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Continue'
$upgrade = '{EA1684D4-1935-4FF8-8193-BB8098476FA6}'
$log = Join-Path $env:TEMP 'mcp-overlord-remove-machine.log'

function Write-Log([string]$message) {
    Add-Content -LiteralPath $log -Value ((Get-Date -Format 'HH:mm:ss') + ' ' + $message)
}

Write-Log 'start'
$installer = New-Object -ComObject WindowsInstaller.Installer
$codes = New-Object System.Collections.Generic.List[string]
try {
    foreach ($related in @($installer.RelatedProducts($upgrade))) {
        if ($related) {
            $codes.Add($related)
        }
    }
}
catch {
    Write-Log ('related-products-failed ' + $_.Exception.Message)
}

if ($Code) {
    foreach ($extra in $Code.Split(';')) {
        $extra = $extra.Trim()
        if ($extra -and -not $codes.Contains($extra)) {
            $codes.Add($extra)
        }
    }
}

$failed = $false
foreach ($productCode in $codes) {
    $machine = $true
    try {
        $machine = $installer.ProductInfo($productCode, 'AssignmentType') -eq '1'
    }
    catch {
        $machine = $true
    }

    if (-not $machine) {
        Write-Log ('skip-per-user ' + $productCode)
        continue
    }

    Write-Log ('remove ' + $productCode)
    if ($WhatIf) {
        continue
    }

    foreach ($attempt in 1, 2) {
        $proc = Start-Process -FilePath "$env:SystemRoot\System32\msiexec.exe" -ArgumentList '/x', $productCode, '/qn', '/norestart' -Wait -PassThru
        Write-Log ('msiexec-exit ' + $productCode + ' ' + $proc.ExitCode + ' attempt ' + $attempt)
        if ($proc.ExitCode -ne 1618) {
            if ($proc.ExitCode -notin 0, 1605, 1641, 3010) {
                $failed = $true
            }
            break
        }

        Start-Sleep -Seconds 3
    }
}

if ($failed) {
    Write-Log 'machine-products-remain'
}
elseif ($WhatIf) {
    Write-Log 'would-delete-hklm-key'
}
else {
    Remove-Item -LiteralPath 'HKLM:\SOFTWARE\MCP Overlord' -Recurse -Force -ErrorAction SilentlyContinue
    Write-Log 'deleted-hklm-key'
}

if ($WhatIf) {
    Write-Log ('would-install ' + $Msi)
    return
}

if (-not $Msi) {
    Write-Log 'missing-msi'
    return
}

Start-Process -FilePath "$env:SystemRoot\System32\msiexec.exe" -ArgumentList '/i', $Msi, 'ELEVATED_RELAUNCH=1'
Write-Log 'launched-install'
