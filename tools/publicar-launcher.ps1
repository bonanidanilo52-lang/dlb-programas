# Publica o Lumen Launcher: monta o APK (Documents\Lumen\lumen-launcher), sobe
# Lumen-Launcher.apk na release "launcher" do dlb-programas e atualiza site/versoes.json (chave
# "launcher"). O app instalado lê essa chave, mostra "Versão nova" e se atualiza sozinho (igual ao Studio).
# Uso: powershell -ExecutionPolicy Bypass -File tools\publicar-launcher.ps1   (BXAN_SO_MONTAR=1 só monta o APK)
# Precisa rodar FORA do sandbox do terminal (o Java/Gradle abre conexões locais).
# Só publicar com autorização do Danilo.
$ErrorActionPreference = 'Stop'
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
$raiz = Split-Path $PSScriptRoot -Parent
$repo = 'bonanidanilo52-lang/dlb-programas'
$proj = Join-Path $env:USERPROFILE 'Documents\Lumen\lumen-launcher'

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
$dist = Join-Path $proj 'dist\Lumen-Launcher.apk'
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
gh release view launcher -R $repo 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
  gh release create launcher -R $repo --title 'Lumen Launcher' --notes 'Launcher Android pessoal (tela inicial escura, só texto).' --latest=false 2>&1 | Out-Host
}
Write-Host 'Enviando para o GitHub...'
gh release upload launcher $dist -R $repo --clobber 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Não consegui enviar o arquivo.' }
$ErrorActionPreference = 'Stop'

$vj = "$raiz\site\versoes.json"
$v = Get-Content $vj -Raw -Encoding UTF8 | ConvertFrom-Json
$v | Add-Member -NotePropertyName launcher -NotePropertyValue ([pscustomobject]@{ ver = $ver; url = "https://github.com/$repo/releases/download/launcher/Lumen-Launcher.apk" }) -Force
[IO.File]::WriteAllText($vj, ($v | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
$ErrorActionPreference = 'Continue'
git -C $raiz add site/versoes.json tools/publicar-launcher.ps1 2>&1 | Out-Null
git -C $raiz commit -m "Lumen Launcher $ver" 2>&1 | Out-Null
git -C $raiz push 2>&1 | Out-Host
Write-Host "Pronto: Lumen Launcher $ver publicado. O celular avisa em Ajustes na próxima vez que procurar."
