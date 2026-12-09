# Programas Lumen (antes "Programas DLB") — Lumen Central + Lumen Baixador + site de downloads (pt-BR)

Dono: Danilo Bonani (não é programador: explicar em linguagem simples, tudo em português).
Criado em 13/11/2026. Migrado para a marca Lumen em 30/11/2026 (revisado em 01/12/2026 conferindo o código).

## Mudança para Lumen (30/11/2026)
- Central DLB → **Lumen Central**. Na 1ª instalação copia a config de `%APPDATA%\Central DLB` e tira os atalhos, a tarefa, o Run e a chave de desinstalação antigos (`Instalacao.cs`).
- DLB Baixador PC → **Lumen Baixador**. `Documentos\DLB Baixador PC` é renomeada para `Documentos\Lumen Baixador`.
- DLB Sistema → **Lumen Sistema** (código agora em `Documentos\Lumen\lumen-sistema`, recuperado por descompilação).
- Pasta de backup nos destinos: "Backup DLB" → **"Backup Lumen"** (renomeada sozinha).
- Visual Lumen (`central\Tema.cs`): preto e branco, cartões com borda fina, principal em branco, faixa de números.
- O site saiu da Netlify (o de lá não existe mais) e foi para o GitHub Pages.
- Lumen Studio, Lumen Criativo, Lumen Legendas e Lumen Baixador para Premiere aparecem com o nome Lumen na Central, mas os identificadores, as pastas de dados e os nomes dos pacotes continuam os antigos **de propósito**.
- Backup completo de antes da mudança: `D:\Backup DLB\Completo 2026-11-30`.

## O que tem aqui
- `central/`: **Lumen Central** (C# WinForms, **.NET Framework 4.8** de propósito: já vem no Windows 10/11, o .exe é pequeno e roda sem instalar nada). Arquivos: `Program.cs`, `Janela.cs`, `Programas.cs`, `Backup.cs`, `Instalacao.cs`, `Util.cs`, `Tema.cs`.
- `baixador-pc/`: **Lumen Baixador** (C# WinForms .NET 4.8, `LumenBaixador.exe`).
- `site/`: site estático (`index.html`, `icone.png`, `qr.js` = qrcode-generator MIT, `versoes.json`).
- `tools/`: `gerar-icone.ps1` e os `publicar-*.ps1`.
- `netlify.toml`: sobra da Netlify, não é mais usado.

## Lumen Central
- **Instalação.** Aberta de qualquer lugar, ela se instala sozinha:
  - programa em `%LOCALAPPDATA%\Programs\Lumen Central\Lumen Central.exe`;
  - atalhos "Lumen Central" na Área de Trabalho e no Menu Iniciar;
  - entrada em "Aplicativos" (`HKCU\...\Uninstall\LumenCentral`, desinstala com `--desinstalar`);
  - depois abre a cópia instalada (`--bemvindo`, ou `--atualizada` quando veio de `--atualizar`).
- **Argumentos.** `--portatil` não instala. `--auto` faz o backup silencioso. `--captura <pasta>` salva prog.png e bk.png e fecha (teste sem instalar).
- **Configuração e log:** `%APPDATA%\Lumen Central\config.json` e `log.txt`. Temporários em `%TEMP%\Lumen Central`.
- **Versão.** O Windows não aceita 20261113 numa parte da versão do .exe, então a data vai em InformationalVersion (`-p:VersaoDLB=1.AAAAMMDD.hhmm`), e `Versao.Atual` lê de lá.

### Aba Programas (`Programas.cs`)
Cada programa tem `Id`, `Nome`, `Processo` e `ProcessoAntigo`. Quando ainda está instalado o programa antigo (DLB), ele conta como instalado e a Central pede a atualização.

| Id | Nome | Como instala |
|---|---|---|
| `dlb` | Lumen Studio | Instalador NSIS `Studio-Instalador.exe` do latest de `studio-download`, roda com `/S`. A versão nova vem do `latest.yml` e a instalada do registro (Uninstall). |
| `criativo` | Lumen Criativo | Igual ao Studio, com `DLB-Criativo-Instalador.exe` de `dlb-criativo-download`. |
| `sistema` | Lumen Sistema | Baixa o zip (`versoes.json` → `sistema`) e extrai em `%LOCALAPPDATA%\Programs\Lumen Sistema\LumenSistema.exe` (+ `versao.txt`, atalhos). Reconhece o antigo em `Programs\DLB Sistema\DLBSistema.exe` ou em Downloads (`PastaAntiga`). Instala o .NET 8 Desktop Runtime se faltar (aka.ms, pede admin). |
| `legendas` | Lumen Legendas | `DLB-Legendas.zip` → `%APPDATA%\Adobe\CEP\extensions\com.dlb.legendas` (+ `versao.txt`) por `InstalarPainelCep`, que liga o PlayerDebugMode (`HKCU\Software\Adobe\CSXS.9–13`). Depois baixa só o que falta da transcrição em `Documentos\DLB Legendas\whisper`: `DLB-Legendas-Transcricao.zip` (whisper-cli/whisper-server Vulkan, de `bonanidanilo52-lang/dlb-whisper`) → `bin\`, mais o ggml-large-v3-turbo-q5_0 e o ggml-silero-v5.1.2 direto do Hugging Face. Pede para fechar o Premiere. "Abrir" abre o Premiere. |
| `baixador` | Lumen Baixador para Premiere | `DLB-Baixador.zip` → `...\extensions\com.dlb.baixador` pelo mesmo `InstalarPainelCep`. yt-dlp, Deno e ffmpeg não vão no pacote: o painel baixa na 1ª vez para `Documentos\DLB Baixador\bin`. |
| `baixadorpc` | Lumen Baixador | `Lumen-Baixador.zip` → `%LOCALAPPDATA%\Programs\Lumen Baixador\LumenBaixador.exe` (+ `versao.txt`, atalhos). Apaga o programa e os atalhos do antigo `Programs\DLB Baixador PC`. |

### Aba Backup (`Backup.cs`)
- **Destinos:** Google Drive (acha "Meu Drive"/"My Drive" em qualquer disco) e pastas/pendrive (guarda o nome do volume para achar se a letra mudar).
- **O que vai em cada destino:**
  - `Backup Lumen\dados\dados-AAAA-MM-DD.zip`: 30 dias, mínimo 3 cópias.
  - `Backup Lumen\codigo\codigo-AAAA-MM-DD-hhmm.zip`: 10 cópias, só quando algum arquivo de código mudou.
- **Dados (`FonteDados`):**
  - Lumen Studio: `Documentos\Studio-Backup` e `%APPDATA%\studio` (Local Storage/IndexedDB).
  - Lumen Criativo: `Documentos\DLB-Criativo-Backup` e `%APPDATA%\dlb-criativo` (Local Storage/IndexedDB).
  - Lumen Sistema: `%APPDATA%\Lumen Sistema` e a pasta antiga `%APPDATA%\DLB Sistema`.
  - Lumen Legendas: `Documentos\DLB Legendas\dados.json`.
  - Plano do Instagram: `Documentos\plano-instagram-dlb.json`.
  - Os prefixos dentro do zip continuam com os nomes antigos (`DLB/...`, `DLB Criativo/...`) para o Restaurar achar os backups velhos.
- **Restaurar.** O zip leva `_mapa.txt` (prefixo|pasta original). Antes de extrair, o Restaurar renomeia o que já existe para `.antes-AAAAMMDD-hhmm`. Pede para fechar os programas antes, e o Lumen Sistema fecha pelo ícone da bandeja › Sair.
- **Código.** A lista fica em `config.Codigo` e é preenchida uma vez por grupo, por flags na config (só entram pastas que existem):
  - `CodigoPadraoFeito`: as pastas antigas em Downloads (`studio-fonte`, `studio-computador`, `dlb-criativo`, `dlb-sistema`, `dlb-programas`, `Portif-lioDanilo`).
  - `CodigoLegendasFeito`: `dlb-legendas` e `dlb-whisper`.
  - `CodigoBaixadorFeito`: `dlb-baixador`.
  - `CodigoLumenFeito`: `Documentos\Lumen\studio`, `dlb-criativo`, `lumen-sistema`, `lumen-legendas` e `lumen-baixador-premiere`, mais `Documentos\Lumen Import`.
  - O backup ignora `node_modules`, `bin`, `obj`, `dist`, `out`, `build`, `.git`, caches etc. e arquivos maiores que 60 MB.
  - **Inclui `android/studio.keystore`** (a chave do APK). O código do Lumen Sistema só existe em `Documentos\Lumen\lumen-sistema`, então esse backup é a única cópia fora do PC.
- **Automático.** Roda com `--auto` pelo Run do usuário (valor "Lumen Central Backup", ao entrar no Windows) e pela tarefa agendada "Lumen Central - Backup", de hora em hora. Só faz o backup se faltar a cópia do dia em algum destino ligado. Mostra um balão no canto da tela.

## Lumen Baixador (`baixador-pc/`)
- Programa do Windows que baixa vídeo MP4 ou áudio MP3 por link, sem Premiere. Não confundir com o Lumen Baixador para Premiere (código em `Documentos\Lumen\lumen-baixador-premiere`).
- O yt-dlp ele baixa na 1ª vez para `Documentos\Lumen Baixador\bin`.
- ffmpeg e Deno ele reaproveita de `Documentos\DLB Baixador\bin` (do painel do Premiere) ou do PATH. Sem ffmpeg, baixa até 720p.
- O zip leva também uma cópia `DLBBaixadorPC.exe`, para a Central antiga (DLB) conseguir instalar.
- 09/12/2026 (problemas relatados pelo Danilo):
  - **"Diz que baixou mas não baixa"**: o nome era só `%(title)`, e no Instagram todo post de um perfil tem o mesmo
    título ("Video by nasa"). O yt-dlp via o arquivo com o mesmo nome, pulava e saía com código 0 → "Pronto!" sem baixar.
    Agora o nome leva o id: redes sociais `autor - começo da legenda [id]`, resto `título [id]`. Se o arquivo final é
    mais velho que o início do download (`--no-mtime`), avisa "Esse vídeo já estava na pasta". Sucesso só se o arquivo existe.
  - **"Trava no 2º link seguido"**: com download rodando o campo ficava travado e o botão grande virava "Cancelar".
    Agora há **fila**: o botão vira "Colocar na fila · N esperando", Cancelar fica no rodapé (cancela o atual e limpa a fila),
    resumo no fim. Ao voltar para a janela, cola sozinho um link novo copiado (antes só ao abrir o programa).
  - Espera o yt-dlp sair e as saídas terminarem (máx. 5 s) em vez de 150 ms fixos.
  - `Documentos\Lumen Baixador\registro.txt`: cada link, o comando, o arquivo e o erro completo do yt-dlp.
  - Testado no monitor 2 com 2 reels do mesmo perfil + 1 TikTok na fila (mensagens de janela, sem roubar o foco).

## Endereços
- **Repositório público:** `bonanidanilo52-lang/dlb-programas`. As releases têm tag fixa e são substituídas com `--clobber`:
  - `central`: `Lumen-Central.exe`;
  - `sistema`: `Lumen-Sistema.zip`;
  - `legendas`: `DLB-Legendas.zip` e `DLB-Legendas-Transcricao.zip`;
  - `baixador`: `DLB-Baixador.zip`;
  - `baixador-pc`: `Lumen-Baixador.zip`.
- **Versões:** a Central lê `https://raw.githubusercontent.com/bonanidanilo52-lang/dlb-programas/main/site/versoes.json`. Chaves: `central`, `sistema`, `legendas`, `legendas_whisper`, `baixador`, `baixador_pc`, cada uma com `{ver, url}`.
- **Site:** https://bonanidanilo52-lang.github.io/dlb-programas/ (constante `Locais.Site` em `Util.cs`). É publicado pelo `.github/workflows/site.yml` a cada push no main que mexa em `site/`. Mostra as versões ao vivo: `versoes.json`, o `version.json` do studio-download e a API do GitHub do dlb-criativo-download.

## Publicar
**Sempre pedir autorização ao Danilo antes de publicar.** Os scripts fazem commit + push, e o push no main atualiza o site.

| Programa | Comando | Observação |
|---|---|---|
| Lumen Central | `powershell -ExecutionPolicy Bypass -File tools\publicar-central.ps1` | |
| Lumen Sistema | `powershell -ExecutionPolicy Bypass -File tools\publicar-sistema.ps1` | Compila `Documentos\Lumen\lumen-sistema\src` numa pasta temporária, então pode rodar com o Lumen Sistema aberto. |
| Lumen Legendas | `powershell -ExecutionPolicy Bypass -File tools\publicar-legendas.ps1` | Empacota `Documentos\Lumen\lumen-legendas\ext` e junta o whisper de `Documentos\DLB Legendas\whisper\bin`. |
| Lumen Baixador para Premiere | `powershell -ExecutionPolicy Bypass -File tools\publicar-baixador.ps1` | Empacota `Documentos\Lumen\lumen-baixador-premiere\ext`. `BX_SO_EMPACOTAR=1` só monta o .zip. |
| Lumen Baixador | `powershell -ExecutionPolicy Bypass -File tools\publicar-baixador-pc.ps1` | `BXPC_SO_EMPACOTAR=1` só monta o .zip. |

- Depois de publicar um programa novo ou mudar algo que a Central mostra, publique a Central também.
- **Ordem na migração para Lumen.** Lumen Baixador primeiro (o zip leva a cópia `DLBBaixadorPC.exe`, então a Central antiga instala) e depois a Central. Já o Lumen Sistema exige a Central publicada **antes**, porque as Centrais antigas procuram `DLBSistema.exe` dentro do zip. Se um dia mudar de novo o nome de um pacote ou exe, pense em qual Central vai ler o pacote.
- Lumen Studio e Lumen Criativo são publicados pelos próprios repositórios (studio-download, dlb-criativo-download).
