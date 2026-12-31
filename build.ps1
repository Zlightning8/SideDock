param([switch]$SelfContained)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    dotnet build SideDock.sln -c Release
    if ($LASTEXITCODE) { throw "Build failed" }
    dotnet run --project tests -c Release --no-build
    if ($LASTEXITCODE) { throw "Tests failed" }
    $publish = @("-c","Release","-r","win-x64","-p:PublishSingleFile=true","-p:DebugType=None",
        "-p:EnableSingleFileAnalyzer=false","-p:IncludeNativeLibrariesForSelfExtract=true")
    if ($SelfContained) {
        # Let Windows map bundled assemblies from disk instead of decompressing them into private memory.
        $publish += @("--self-contained","true","-p:EnableCompressionInSingleFile=false")
    } else {
        $publish += @("--self-contained","false")
    }
    dotnet publish src @publish -o dist
    if ($LASTEXITCODE) { throw "Publish failed" }
    dotnet publish sample @publish -o dist/sample
    if ($LASTEXITCODE) { throw "Sample publish failed" }
    New-Item -ItemType Directory -Force -Path dist/controls | Out-Null
    Copy-Item -LiteralPath controls/bin/Release/net9.0-windows/SideDock.Controls.dll -Destination dist/controls/
    Write-Host "Built $PSScriptRoot\dist\SideDock.exe"
} finally { Pop-Location }
