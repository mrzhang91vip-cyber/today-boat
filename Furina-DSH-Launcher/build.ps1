$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path dist | Out-Null
    python pack.py
    if ($LASTEXITCODE) { throw 'Frame rendering failed' }
    $fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
    & "$fx\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /resource:frames.bin,Furina.frames /out:dist\Furina-DSH.exe /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:Microsoft.CSharp.dll "/reference:$fx\WPF\UIAutomationClient.dll" "/reference:$fx\WPF\UIAutomationTypes.dll" "/reference:$fx\WPF\WindowsBase.dll" src\Launcher.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
} finally { Pop-Location }
