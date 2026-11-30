# Publica o Lumen Baixador (programa do Windows, sem Premiere; antes "DLB Baixador PC"): compila baixador-pc\, empacota
# Lumen-Baixador.zip e sobe na release "baixador-pc" do dlb-programas. Atualiza site/versoes.json (chave "baixador_pc").
# O yt-dlp não vai no pacote: o próprio programa baixa na 1ª vez.
# Uso: powershell -ExecutionPolicy Bypass -File tools\publicar-baixador-pc.ps1   (BXPC_SO_EMPACOTAR=1 só monta o .zip)
# O pacote leva também uma cópia DLBBaixadorPC.exe, para a Central DLB antiga (antes de virar Lumen Central) conseguir instalar.
# Depois publicar a Central também.
$ErrorActionPreference = 'Stop'
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
$raiz = Split-Path $PSScriptRoot -Parent
$repo = 'bonanidanilo52-lang/dlb-programas'
$ver = '1.' + (Get-Date -Format 'yyyyMMdd') + '.' + (Get-Date -Format 'HHmm')

$tmp = Join-Path $env:TEMP 'publicar-lumen-baixador'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
$pasta = Join-Path $tmp 'Lumen Baixador'
Write-Host "Compilando o Lumen Baixador $ver..."
dotnet build "$raiz\baixador-pc\BaixadorPC.csproj" -c Release -o $pasta "-p:VersaoDLB=$ver" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'A compilação falhou.' }
Copy-Item (Join-Path $pasta 'LumenBaixador.exe') (Join-Path $pasta 'DLBBaixadorPC.exe')
$zip = Join-Path $tmp 'Lumen-Baixador.zip'
Compress-Archive -Path $pasta -DestinationPath $zip
Write-Host ("Pacote: {0:N2} MB" -f ((Get-Item $zip).Length / 1MB))
if ($env:BXPC_SO_EMPACOTAR) { Write-Host "Pacote em $zip (não publicado)."; return }

$ErrorActionPreference = 'Continue'
gh release view baixador-pc -R $repo 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
  gh release create baixador-pc -R $repo --title 'Lumen Baixador' --notes 'Programa do Windows que baixa vídeo (MP4) ou só o áudio (MP3) por link, sem precisar do Premiere. Instale pela Lumen Central. Usa o yt-dlp (Unlicense), baixado pelo próprio programa.' --latest=false 2>&1 | Out-Host
}
Write-Host 'Enviando para o GitHub...'
gh release upload baixador-pc $zip -R $repo --clobber 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Não consegui enviar o arquivo.' }
$ErrorActionPreference = 'Stop'

$vj = "$raiz\site\versoes.json"
$v = Get-Content $vj -Raw -Encoding UTF8 | ConvertFrom-Json
$v | Add-Member -NotePropertyName baixador_pc -NotePropertyValue ([pscustomobject]@{ ver = $ver; url = "https://github.com/$repo/releases/download/baixador-pc/Lumen-Baixador.zip" }) -Force
[IO.File]::WriteAllText($vj, ($v | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
$ErrorActionPreference = 'Continue'
git -C $raiz add -A 2>&1 | Out-Null
git -C $raiz commit -m "Lumen Baixador $ver" 2>&1 | Out-Null
git -C $raiz push 2>&1 | Out-Host
Write-Host "Pronto: Lumen Baixador $ver publicado."
Remove-Item $tmp -Recurse -Force
