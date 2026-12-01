# Gera o ícone da Lumen Central e do site a partir do ícone do Lumen Import (a mesma identidade Lumen de todos).
# Saída: central\icone.ico (também usado pelo Lumen Baixador: baixador-pc\BaixadorPC.csproj) e site\icone.png (512x512).
# Uso: powershell -ExecutionPolicy Bypass -File tools\gerar-icone.ps1
#      powershell -ExecutionPolicy Bypass -File tools\gerar-icone.ps1 -Saida C:\pasta-de-teste   (não mexe no repositório)
# Antes (até 30/11/2026) este script desenhava o ícone antigo da Central DLB (laranja/azul com "DLB"): não usar mais.
param([string]$Saida)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$raiz = Split-Path $PSScriptRoot -Parent
$icones = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Lumen Import\src-tauri\icons'
$origemIco = Join-Path $icones 'icon.ico'
$origemPng = Join-Path $icones 'icon.png'
foreach ($a in $origemIco, $origemPng) { if (-not (Test-Path $a)) { throw "Não achei o ícone do Lumen em $a" } }

if ($Saida) { $destIco = Join-Path $Saida 'icone.ico'; $destPng = Join-Path $Saida 'icone.png'; New-Item -ItemType Directory -Force $Saida | Out-Null }
else { $destIco = Join-Path $raiz 'central\icone.ico'; $destPng = Join-Path $raiz 'site\icone.png' }

# .ico: cópia exata (já vem com todos os tamanhos que o Windows usa)
Copy-Item $origemIco $destIco -Force

# .png do site: 512x512 em alta qualidade
$S = 512
$src = [Drawing.Image]::FromFile($origemPng)
try {
    $bmp = New-Object Drawing.Bitmap $S, $S
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([Drawing.Color]::Transparent)
    $g.DrawImage($src, 0, 0, $S, $S)
    $g.Dispose()
    $bmp.Save($destPng, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
} finally { $src.Dispose() }
"Ícone gerado a partir do Lumen Import: $destIco e $destPng"
