param(
    [string]$Configuration = "Release"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$appSrc = Join-Path $root "src\App"
$setupSrc = Join-Path $root "src\Setup"
$assets = Join-Path $root "assets"
$build = Join-Path $root "build"
$dist = Join-Path $root "dist"
$payload = Join-Path $build "payload"
$version = "1.0.0"
$appName = "T-RAR"
$env:Path = "$env:USERPROFILE\.cargo\bin;$env:Path"

function Invoke-Csc([string[]]$arguments) {
    $out = & $csc @arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        $out | Out-String | Write-Host
        throw "C# build failed (exit $LASTEXITCODE)"
    }
    return $out
}

Write-Host "[1/7] Cleaning output..."
Get-Process | Where-Object { $_.ProcessName -like 'T-RAR-Setup*' } | Stop-Process -Force
Get-Process 'T-RAR' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
if (Test-Path $payload) { Remove-Item $payload -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload | Out-Null
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Get-ChildItem $dist -ErrorAction SilentlyContinue | Where-Object { $_.Name -like "T-RAR-*" } | Remove-Item -Recurse -Force

Write-Host "[2/7] Compiling main application..."
$appSources = Get-ChildItem -Path $appSrc -Recurse -Filter *.cs | ForEach-Object { $_.FullName }
$appRefs = @(
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Security.dll"
)
$appArgs = @("/nologo", "/target:winexe", "/codepage:65001", "/utf8output", "/optimize+",
    "/out:$payload\$appName.exe",
    "/win32icon:$assets\app.ico",
    "/win32manifest:$appSrc\app.manifest") + $appRefs + $appSources
Invoke-Csc $appArgs | Out-Null

Write-Host "[3/7] Building native RAR5 engine..."
$librar5Dir = Join-Path $root "src\Native\librar5"
$librar5Dll = Join-Path $librar5Dir "target\release\librar5.dll"
$librar5Win7Dll = Join-Path $librar5Dir "target-win7\x86_64-win7-windows-gnu\release\librar5.dll"
if (Test-Path $librar5Win7Dll) { $librar5Dll = $librar5Win7Dll }
if (-not (Test-Path $librar5Dll)) {
    Push-Location $librar5Dir
    try {
        & cargo build --release
        if ($LASTEXITCODE -ne 0) { throw "librar5.dll build failed" }
    } finally { Pop-Location }
}
Copy-Item $librar5Dll (Join-Path $payload "librar5.dll") -Force
Copy-Item $librar5Dll (Join-Path $build "librar5.dll") -Force

Write-Host "[4/7] Staging portable payload..."
Copy-Item $assets\engine -Destination $payload -Recurse -Force
Copy-Item $assets\icons -Destination $payload -Recurse -Force
if (Test-Path (Join-Path $build "engine")) { Remove-Item (Join-Path $build "engine") -Recurse -Force }
Copy-Item $assets\engine -Destination (Join-Path $build "engine") -Recurse -Force
New-Item -ItemType Directory -Force -Path (Join-Path $payload "LICENSES") | Out-Null
Copy-Item $assets\README.txt (Join-Path $payload "README.txt") -Force
Copy-Item $assets\COPYRIGHT.txt (Join-Path $payload "LICENSES\Copyright.txt") -Force
Copy-Item $assets\RAR-ENGINE-NOTICE.txt (Join-Path $payload "LICENSES\RAR-Engine-Notice.txt") -Force
Copy-Item $assets\engine\7-Zip-License.txt (Join-Path $payload "LICENSES\7-Zip-License.txt") -Force
Copy-Item (Join-Path $assets "rars-Apache-2.0.txt") (Join-Path $payload "LICENSES\rars-Apache-2.0.txt") -Force
Copy-Item (Join-Path $assets "New7z-LICENSE.txt") (Join-Path $payload "LICENSES\New7z-MIT.txt") -Force
Copy-Item (Join-Path $assets "New7z-ICON-NOTICE.txt") (Join-Path $payload "LICENSES\New7z-Icon-Notice.txt") -Force

Write-Host "[5/7] Creating installer payload..."
$zip = Join-Path $setupSrc "payload.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $payload "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("       payload.zip = {0} MB" -f [math]::Round((Get-Item $zip).Length/1MB,2))

Write-Host "[6/7] Compiling installer..."
$setupSources = @(
    (Join-Path $setupSrc "Setup.cs"),
    (Join-Path $setupSrc "AssemblyInfo.cs"),
    (Join-Path $appSrc "Theme.cs"),
    (Join-Path $appSrc "VectorIcons.cs"),
    (Join-Path $appSrc "Controls\BasicControls.cs")
)
$setupArgs = @("/nologo", "/target:winexe", "/codepage:65001", "/utf8output", "/optimize+",
    "/out:$dist\T-RAR-Setup-$version.exe",
    "/win32icon:$assets\app.ico",
    "/win32manifest:$setupSrc\setup.manifest",
    "/resource:$zip,Payload.zip",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.IO.Compression.dll",
    "/reference:System.IO.Compression.FileSystem.dll") + $setupSources
Invoke-Csc $setupArgs | Out-Null

Write-Host "[7/7] Creating portable ZIP..."
$portableName = "T-RAR-Portable-$version"
$portableDir = Join-Path $dist $portableName
if (Test-Path $portableDir) { Remove-Item $portableDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $portableDir | Out-Null
Copy-Item "$payload\*" $portableDir -Recurse -Force
[System.IO.File]::WriteAllText((Join-Path $portableDir "portable.flag"), "T-RAR portable", [System.Text.Encoding]::ASCII)
$portableZip = Join-Path $dist ($portableName + ".zip")
if (Test-Path $portableZip) { Remove-Item $portableZip -Force }
Compress-Archive -Path $portableDir -DestinationPath $portableZip -CompressionLevel Optimal

Write-Host ""
Write-Host "Build complete:"
Get-ChildItem $dist | Select-Object Name, @{n="SizeMB";e={[math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "Installer: $dist\T-RAR-Setup-$version.exe"
Write-Host "Portable : $portableZip"
