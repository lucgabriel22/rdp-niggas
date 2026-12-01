param([string]$Destino = (Join-Path $PSScriptRoot 'AcessoRemoto.exe'))

$ErrorActionPreference = 'Stop'
$compiler = Join-Path ([Environment]::GetFolderPath('Windows')) 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$sources = @('Program.cs', 'MainWindow.cs', 'HostInfo.cs', 'RdpView.cs') |
    ForEach-Object { Join-Path $PSScriptRoot $_ }

$references = @(
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.ServiceProcess.dll'
    '/reference:Microsoft.CSharp.dll'
)
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /codepage:65001 /utf8output "/out:$Destino" @references @sources

if ($LASTEXITCODE -ne 0) {
    throw "O compilador retornou o código $LASTEXITCODE."
}

Write-Output $Destino
