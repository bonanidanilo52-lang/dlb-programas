# Publica o Lumen Sistema (antes DLB Sistema): compila Documentos\Lumen\lumen-sistema\src, faz o Lumen-Sistema.zip,
# sobe na release "sistema" do dlb-programas e atualiza site/versoes.json (a Lumen Central avisa que tem versão nova).
# O código do DLB Sistema foi perdido e recuperado do programa compilado em 30/11/2026 (ver CLAUDE.md de lumen-sistema).
# Uso: powershell -ExecutionPolicy Bypass -File tools\publicar-sistema.ps1
# Publique a Lumen Central ANTES da primeira vez: as Centrais antigas procuram DLBSistema.exe dentro do zip.
$ErrorActionPreference = 'Stop'
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
$raiz = Split-Path $PSScriptRoot -Parent
$repo = 'bonanidanilo52-lang/dlb-programas'
$ver = '1.' + (Get-Date -Format 'yyyyMMdd') + '.' + (Get-Date -Format 'HHmm')
$src = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Lumen\lumen-sistema\src'
$tmp = Join-Path $env:TEMP 'publicar-lumen-sistema'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
$pasta = Join-Path $tmp 'Lumen Sistema'
Write-Host "Compilando o Lumen Sistema $ver..."
dotnet publish "$src\LumenSistema.csproj" -c Release -o $pasta --self-contained false "-p:InformationalVersion=$ver" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'A compilação falhou.' }
if (-not (Test-Path "$pasta\LumenSistema.exe")) { throw 'A compilação não gerou o LumenSistema.exe.' }
Remove-Item "$pasta\*.pdb" -ErrorAction SilentlyContinue
$zip = Join-Path $tmp 'Lumen-Sistema.zip'
Compress-Archive -Path $pasta -DestinationPath $zip
Write-Host ("Pacote: {0:N1} MB" -f ((Get-Item $zip).Length / 1MB))
if ($env:SIS_SO_EMPACOTAR) { Write-Host "Pacote em $zip (não publicado)."; return }

$ErrorActionPreference = 'Continue'
gh release view sistema -R $repo 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
  gh release create sistema -R $repo --title 'Lumen Sistema' --notes 'Monitor leve do PC. Instale pela Lumen Central (ela também instala o .NET 8 se faltar).' --latest=false 2>&1 | Out-Host
}
Write-Host 'Enviando para o GitHub...'
gh release upload sistema $zip -R $repo --clobber 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Não consegui enviar o arquivo.' }
gh release edit sistema -R $repo --title 'Lumen Sistema' 2>&1 | Out-Null
$ErrorActionPreference = 'Stop'

$vj = "$raiz\site\versoes.json"
$v = Get-Content $vj -Raw -Encoding UTF8 | ConvertFrom-Json
$v.sistema.ver = $ver
$v.sistema.url = "https://github.com/$repo/releases/download/sistema/Lumen-Sistema.zip"
[IO.File]::WriteAllText($vj, ($v | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
$ErrorActionPreference = 'Continue'
git -C $raiz add -A 2>&1 | Out-Null
git -C $raiz commit -m "Lumen Sistema $ver" 2>&1 | Out-Null
git -C $raiz push 2>&1 | Out-Host
Write-Host "Pronto: Lumen Sistema $ver publicado."
Remove-Item $tmp -Recurse -Force
