<#
.SYNOPSIS
    Creates a new WPF solution from the wpf-new-app template.

.DESCRIPTION
    Copies assets/template to <Destination>\<Name>, replaces the "MyApp" token in file
    contents and paths with <Name>, and creates <Name>.sln when the dotnet CLI is available.
    Works in Windows PowerShell 5.1 and PowerShell 7.

.EXAMPLE
    .\New-WpfApp.ps1 -Name Contoso.BeamTool -Destination <projects-folder>
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$')]
    [string]$Name,

    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$token = 'MyApp'
$templateRoot = Join-Path $PSScriptRoot '..\assets\template' | Resolve-Path
$target = Join-Path $Destination $Name

if (Test-Path $target) {
    throw "Folder already exists: $target"
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$textExtensions = @('.cs', '.xaml', '.csproj', '.props', '.targets', '.json', '.md', '.config', '.editorconfig')

Get-ChildItem -Path $templateRoot -Recurse -File -Force | ForEach-Object {
    $relative = $_.FullName.Substring($templateRoot.Path.Length).TrimStart('\', '/')
    $outPath = Join-Path $target ($relative -replace [regex]::Escape($token), $Name)
    $outDir = Split-Path $outPath -Parent
    if (-not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    }

    if ($textExtensions -contains $_.Extension.ToLowerInvariant()) {
        $text = [System.IO.File]::ReadAllText($_.FullName)
        $text = $text.Replace($token, $Name)
        [System.IO.File]::WriteAllText($outPath, $text, $utf8NoBom)
    } else {
        Copy-Item -Path $_.FullName -Destination $outPath
    }
}

Write-Host "Created $target"

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($null -ne $dotnet) {
    Push-Location $target
    try {
        & dotnet new sln -n $Name | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw 'dotnet new sln failed.'
        }
        $solution = Get-ChildItem -Path . -Filter "$Name.sln*" | Select-Object -First 1

        # One project per call: .NET 10+ SDKs also add referenced projects (--include-references),
        # so adding both projects in one call fails with "already contains a project".
        foreach ($project in @("src\$Name\$Name.csproj", "src\$Name.Wpf\$Name.Wpf.csproj")) {
            $listed = & dotnet sln $solution.Name list
            if ($listed -contains $project) {
                continue
            }
            & dotnet sln $solution.Name add $project | Out-Null
            if ($LASTEXITCODE -ne 0) {
                throw "dotnet sln add failed for $project."
            }
        }
        Write-Host "Created $($solution.Name). Open it in Visual Studio, or build with: dotnet build"
    } finally {
        Pop-Location
    }
} else {
    Write-Host 'dotnet CLI not found: create the solution in Visual Studio and add both projects under src.'
}
