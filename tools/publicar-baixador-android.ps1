# Publica o Lumen Baixador para Android: monta o APK (Documents\Lumen\lumen-baixador-android), sobe
# Lumen-Baixador.apk na release "baixador-android" do dlb-programas e atualiza site/versoes.json (chave
# "baixador_android"). O app instalado lê essa chave, mostra "Versão nova" e se atualiza sozinho (igual ao Studio).
# Uso: powershell -ExecutionPolicy Bypass -File tools\publicar-baixador-android.ps1   (BXAN_SO_MONTAR=1 só monta o APK)
# Precisa rodar FORA do sandbox do terminal (o Java/Gradle abre conexões locais).
# Só publicar com autorização do Danilo.
$ErrorActionPreference = 'Stop'
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
$raiz = Split-Path $PSScriptRoot -Parent
$repo = 'bonanidanilo52-lang/dlb-programas'
$proj = Join-Path $env:USERPROFILE 'Documents\Lumen\lumen-baixador-android'

# Java 17 + Gradle 8.9 instalados na conta do usuário (veja o CLAUDE.md do projeto)
$env:JAVA_HOME = "$env:LOCALAPPDATA\Programs\jdk17"
$jtmp = Join-Path $env:USERPROFILE 'jtmp'
New-Item -ItemType Directory -Force $jtmp | Out-Null
$env:JAVA_TOOL_OPTIONS = "-Djdk.net.unixdomain.tmpdir=$jtmp"
Write-Host 'Montando o APK...'
Push-Location $proj
& "$env:LOCALAPPDATA\Programs\gradle-8.9\bin\gradle.bat" assembleRelease --no-daemon -q
$ok = $LASTEXITCODE
Pop-Location
if ($ok -ne 0) { throw 'A montagem do APK falhou.' }

$apk = Join-Path $proj 'app\build\outputs\apk\release\app-release.apk'
$dist = Join-Path $proj 'dist\Lumen-Baixador.apk'
New-Item -ItemType Directory -Force (Split-Path $dist) | Out-Null
Copy-Item $apk $dist -Force

# a versão publicada tem que ser exatamente a que está dentro do APK (o app compara com ela)
$aapt = "$env:LOCALAPPDATA\Android\Sdk\build-tools\35.0.0\aapt2.exe"
$info = & $aapt dump badging $dist 2>$null | Select-String "versionName='([^']+)'"
if (-not $info) { throw 'Não consegui ler a versão do APK.' }
$ver = $info.Matches[0].Groups[1].Value
Write-Host ("APK {0}: {1:N1} MB" -f $ver, ((Get-Item $dist).Length / 1MB))
if ($env:BXAN_SO_MONTAR) { Write-Host "APK em $dist (não publicado)."; return }

$ErrorActionPreference = 'Continue'
gh release view baixador-android -R $repo 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
  gh release create baixador-android -R $repo --title 'Lumen Baixador para Android' --notes 'App Android que baixa vídeo ou só o áudio por link (Instagram, TikTok, YouTube…) e salva na Galeria. Usa o yt-dlp (Unlicense) e o ffmpeg pela biblioteca youtubedl-android.' --latest=false 2>&1 | Out-Host
}
Write-Host 'Enviando para o GitHub...'
gh release upload baixador-android $dist -R $repo --clobber 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Não consegui enviar o arquivo.' }
$ErrorActionPreference = 'Stop'

$vj = "$raiz\site\versoes.json"
$v = Get-Content $vj -Raw -Encoding UTF8 | ConvertFrom-Json
$v | Add-Member -NotePropertyName baixador_android -NotePropertyValue ([pscustomobject]@{ ver = $ver; url = "https://github.com/$repo/releases/download/baixador-android/Lumen-Baixador.apk" }) -Force
[IO.File]::WriteAllText($vj, ($v | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
$ErrorActionPreference = 'Continue'
git -C $raiz add site/versoes.json tools/publicar-baixador-android.ps1 2>&1 | Out-Null
git -C $raiz commit -m "Lumen Baixador Android $ver" 2>&1 | Out-Null
git -C $raiz push 2>&1 | Out-Host
Write-Host "Pronto: Lumen Baixador Android $ver publicado. Os celulares veem o aviso na próxima vez que abrirem o app."
