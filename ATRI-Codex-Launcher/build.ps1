$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    if (!(Test-Path $compiler)) { throw 'The .NET Framework 4 x64 compiler is required.' }
    New-Item -ItemType Directory -Force -Path dist | Out-Null
    $sources = @('LauncherHD','Scene','Workspace','Follow','Fullscreen','Painted') | ForEach-Object { "src\$_.cs" }
    & $compiler /nologo /optimize+ /unsafe /target:winexe /platform:x64 /main:Atri /win32icon:assets\ATRI.ico "/lib:$framework\WPF" /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:assets\ATRI.png,source.png /out:dist\ATRI-Codex.exe @sources
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    Write-Output 'Built dist\ATRI-Codex.exe'
} finally {
    Pop-Location
}
