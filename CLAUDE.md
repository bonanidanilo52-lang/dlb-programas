# Programas Lumen (antes "Programas DLB") — Lumen Central + site de downloads (pt-BR)

> **30/11/2026 — mudança para Lumen** (branch `lumen/central-baixador`): Central DLB → **Lumen Central** (Programs\Lumen Central\Lumen Central.exe, %APPDATA%\Lumen Central, tarefa "Lumen Central - Backup", chave Uninstall\LumenCentral; na 1ª instalação copia a config de %APPDATA%\Central DLB e tira atalhos/tarefa/registro antigos). DLB Baixador PC → **Lumen Baixador** (LumenBaixador.exe em Programs\Lumen Baixador; Documentos\DLB Baixador PC é renomeada para Documentos\Lumen Baixador; o .zip leva também uma cópia DLBBaixadorPC.exe para a Central antiga conseguir instalar). Pasta de backup nos destinos: "Backup DLB" → **"Backup Lumen"** (renomeada sozinha). Visual Lumen (Tema.cs: preto e branco, cartões com borda fina, principal em branco, faixa de números). Os outros programas aparecem com nome Lumen na Central, mas ainda não foram migrados (pastas/processos continuam os antigos). O site saiu da Netlify (o site de lá não existe mais): agora é o GitHub Pages, publicado pelo `.github/workflows/site.yml` a cada push no main em https://bonanidanilo52-lang.github.io/dlb-programas/ (`Locais.Site`).
> Ordem para publicar: 1) `publicar-baixador-pc.ps1`, 2) `publicar-central.ps1`. Backup completo de antes da mudança: D:\Backup DLB\Completo 2026-11-30.

Dono: Danilo Bonani (não é programador: explicar em linguagem simples, tudo em português).
Criado em 13/11/2026.

## O que tem aqui
- `central/` — **Central DLB** (C# WinForms, **.NET Framework 4.8** de propósito: já vem no Windows 10/11, o .exe tem ~300 KB e roda sem instalar nada).
  - Aberta de qualquer lugar, ela se instala sozinha em `%LOCALAPPDATA%\Programs\Central DLB\Central DLB.exe` (atalhos, entrada em "Aplicativos" com `--desinstalar`) e abre a cópia instalada (`--bemvindo`). `--portatil` não instala.
  - Aba Programas (Programas.cs): DLB e DLB Criativo = baixa o instalador NSIS do "latest" do repositório de download e roda com `/S`; versão nova lida do `latest.yml`, instalada lida do registro (Uninstall). DLB Sistema = baixa `DLB-Sistema.zip`, extrai em `%LOCALAPPDATA%\Programs\DLB Sistema` (+ versao.txt, atalhos); instala o .NET 8 Desktop Runtime se faltar (aka.ms, pede admin).
  - Aba Backup (Backup.cs): destinos = Google Drive (acha "Meu Drive"/"My Drive" em qualquer disco) e pastas/pendrive (guarda o nome do volume para achar se a letra mudar). Em cada destino: `Backup DLB\dados\dados-AAAA-MM-DD.zip` (30 dias, mínimo 3) e `Backup DLB\codigo\codigo-AAAA-MM-DD-hhmm.zip` (10 cópias, só quando algum arquivo de código mudou).
  - Dados que entram: Documentos\Studio-Backup, %APPDATA%\studio (Local Storage/IndexedDB), Documentos\DLB-Criativo-Backup, %APPDATA%\dlb-criativo (Local Storage/IndexedDB), %APPDATA%\DLB Sistema, Documentos\plano-instagram-dlb.json. O zip leva `_mapa.txt` (prefixo|pasta original) usado pelo Restaurar, que renomeia o que existe para `.antes-AAAAMMDD-hhmm` antes de extrair.
  - Código: pastas em Downloads (studio-fonte, studio-computador, dlb-criativo, dlb-sistema, dlb-programas, Portif-lioDanilo), sem node_modules/bin/obj/build/.git e arquivos > 60 MB. **Inclui android/studio.keystore** (chave do APK).
  - Automático: `--auto` pelo Run do usuário (ao entrar no Windows) e tarefa agendada "Central DLB - Backup" de hora em hora; só faz se faltar a cópia do dia em algum destino ligado; balão no canto da tela.
  - Configuração e log: `%APPDATA%\Central DLB\config.json` e `log.txt`.
  - Teste sem instalar: `CentralDLB.exe --captura <pasta>` salva prog.png e bk.png e fecha.
  - Versão: o Windows não aceita 20261113 numa parte da versão do .exe, então a data vai em InformationalVersion (`-p:VersaoDLB=1.AAAAMMDD.hhmm`); `Versao.Atual` lê de lá.
- `site/` — site estático (index.html, icone.png, qr.js = qrcode-generator MIT, versoes.json). Netlify publica a pasta `site` (netlify.toml). Mostra as versões ao vivo (versoes.json, version.json do studio-download e API do GitHub do dlb-criativo-download).
- DLB Legendas (Programas.cs, 16/11/2026): plugin CEP do Premiere. Instalar = baixa `DLB-Legendas.zip` (pasta com.dlb.legendas) e extrai em `%APPDATA%\Adobe\CEP\extensions\com.dlb.legendas` (+ versao.txt), liga PlayerDebugMode (HKCU\Software\Adobe\CSXS.9–13) e baixa só o que faltar da transcrição em `Documentos\DLB Legendas\whisper`: `DLB-Legendas-Transcricao.zip` (whisper-cli/whisper-server Vulkan, de bonanidanilo52-lang/dlb-whisper) → bin\, e o modelo ggml-large-v3-turbo-q5_0 + ggml-silero-v5.1.2 direto do Hugging Face. Pede para fechar o Premiere. "Abrir" abre o Premiere (App Paths ou pasta Adobe Premiere Pro*). versoes.json: chaves `legendas` e `legendas_whisper`. Backup: Documentos\DLB Legendas\dados.json + código dlb-legendas e dlb-whisper (flag CodigoLegendasFeito).
- DLB Baixador (Programas.cs, 16/11/2026): plugin CEP do Premiere que baixa vídeo/áudio por link (código em ..\dlb-baixador). Instalar = baixa `DLB-Baixador.zip` (pasta com.dlb.baixador) e extrai em `%APPDATA%\Adobe\CEP\extensions\com.dlb.baixador` (+ versao.txt) pelo mesmo `InstalarPainelCep` do Legendas (liga PlayerDebugMode). yt-dlp/Deno/ffmpeg NÃO vão no pacote: o painel baixa na 1ª vez para Documentos\DLB Baixadorin. versoes.json: chave `baixador`. Backup: código dlb-baixador (flag CodigoBaixadorFeito).
- DLB Baixador PC (`baixador-pc/`, Programas.cs, 27/11/2026): programa do Windows (C# WinForms .NET 4.8, `DLBBaixadorPC.exe`) que baixa vídeo MP4 / áudio MP3 por link, sem Premiere. Instalar = baixa `DLB-Baixador-PC.zip` (release `baixador-pc`), extrai em `%LOCALAPPDATA%\Programs\DLB Baixador PC` (+ versao.txt, atalhos). O yt-dlp ele baixa na 1ª vez para `Documentos\DLB Baixador PC\bin`; ffmpeg/Deno reaproveita de `Documentos\DLB Baixador\bin` (plugin do Premiere) ou do PATH — sem ffmpeg baixa até 720p. versoes.json: chave `baixador_pc`. Publicar: `tools\publicar-baixador-pc.ps1` e depois a Central.
- `tools/` — `gerar-icone.ps1`, `publicar-central.ps1`, `publicar-sistema.ps1`, `publicar-legendas.ps1`, `publicar-baixador.ps1` (com `BX_SO_EMPACOTAR=1` só monta o .zip, sem publicar).

## Endereços
- Repositório público: bonanidanilo52-lang/dlb-programas. Releases com tag fixa: `central` (Central-DLB.exe) e `sistema` (DLB-Sistema.zip), substituídas com `--clobber`.
- A Central lê `https://raw.githubusercontent.com/bonanidanilo52-lang/dlb-programas/main/site/versoes.json` ({central:{ver,url}, sistema:{ver,url}}).
- Site: https://dlb-programas.netlify.app (constante `Locais.Site` em Util.cs).

## Publicar
- Central: `powershell -ExecutionPolicy Bypass -File tools\publicar-central.ps1`
- DLB Sistema: `powershell -ExecutionPolicy Bypass -File tools\publicar-sistema.ps1`
- DLB Baixador: `powershell -ExecutionPolicy Bypass -File tools\publicar-baixador.ps1` (depois publicar a Central também)
- DLB Legendas: `powershell -ExecutionPolicy Bypass -File tools\publicar-legendas.ps1` (depois publicar a Central também, para ela mostrar o DLB Legendas) (compila ..\dlb-sistema\src numa pasta temporária, então pode rodar com o DLB Sistema aberto)
- Os dois fazem commit + push (o push no main atualiza o site). Sempre pedir autorização ao Danilo antes de publicar.
- DLB e DLB Criativo continuam sendo publicados pelos próprios repositórios (studio-download, dlb-criativo-download).
