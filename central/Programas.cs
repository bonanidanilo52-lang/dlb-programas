using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;

namespace CentralDlb
{
    /// <summary>Um dos programas que a Central instala.</summary>
    class Programa
    {
        public string Id, Nome, Descricao, Processo, ProcessoAntigo;   // ProcessoAntigo: nome de antes de virar Lumen
        public System.Drawing.Color Cor;

        // situação (preenchida por Verificar)
        public string VersaoInstalada, ExeInstalado, VersaoNova, UrlInstalador;
        public bool PastaAntiga;   // DLB Sistema rodando da pasta de Downloads (antes da Central)
        public string ErroVerificar;

        public bool Instalado => ExeInstalado != null;
        public bool TemAtualizacao => Instalado && VersaoNova != null && (PastaAntiga || Versao.Maior(VersaoNova, VersaoInstalada));

        public Func<Task> Checar;                          // descobre versão instalada e a mais nova
        public Func<Action<string, int>, Task> Instalar;   // baixa e instala (texto, %)
    }

    static class Catalogo
    {
        public static Dictionary<string, object> Versoes;   // site/versoes.json (DLB Sistema e a própria Central)

        public static async Task CarregarVersoes()
        {
            try { Versoes = Json.Obj(await Rede.Texto(Locais.Versoes)); }
            catch (Exception e) { Log.Info("versoes.json: " + e.Message); Versoes = null; }
        }

        public static (string ver, string url) Item(string chave)
        {
            if (Versoes != null && Versoes.TryGetValue(chave, out var o) && o is Dictionary<string, object> d)
                return (d.TryGetValue("ver", out var v) ? v as string : null, d.TryGetValue("url", out var u) ? u as string : null);
            return (null, null);
        }

        static async Task<string> VersaoYml(string repo)
        {
            var yml = await Rede.Texto($"https://github.com/{Locais.Dono}/{repo}/releases/latest/download/latest.yml");
            foreach (var l in yml.Split('\n'))
                if (l.StartsWith("version:")) return l.Substring(8).Trim().Trim('\'', '"');
            return null;
        }

        public static List<Programa> Todos()
        {
            var dlb = new Programa
            {
                Id = "dlb", Nome = "Lumen Studio", Processo = "Lumen Studio", ProcessoAntigo = "DLB",
                Descricao = "Gestão da empresa: clientes, trabalhos, agenda, financeiro, orçamentos, relatórios e Instagram.",
                Cor = Tema.Laranja,
            };
            dlb.Checar = async () =>
            {
                var (v, exe) = Sistema.Instalado(n => n == "DLB" || n.StartsWith("DLB 1") || n.StartsWith("Studio") || n.StartsWith("Lumen Studio"));
                dlb.VersaoInstalada = v; dlb.ExeInstalado = exe;
                dlb.UrlInstalador = $"https://github.com/{Locais.Dono}/studio-download/releases/latest/download/Studio-Instalador.exe";
                dlb.VersaoNova = await VersaoYml("studio-download");
            };
            dlb.Instalar = (av) => InstalarNsis(dlb, "Studio-Instalador.exe", av);

            var cri = new Programa
            {
                Id = "criativo", Nome = "Lumen Criativo", Processo = "Lumen Criativo", ProcessoAntigo = "DLB Criativo",
                Descricao = "Quadros de ideias, roteiros e storyboard (estilo Milanote).",
                Cor = Tema.Azul,
            };
            cri.Checar = async () =>
            {
                var (v, exe) = Sistema.Instalado(n => n.StartsWith("DLB Criativo") || n.StartsWith("Lumen Criativo"));
                cri.VersaoInstalada = v; cri.ExeInstalado = exe;
                cri.UrlInstalador = $"https://github.com/{Locais.Dono}/dlb-criativo-download/releases/latest/download/DLB-Criativo-Instalador.exe";
                cri.VersaoNova = await VersaoYml("dlb-criativo-download");
            };
            cri.Instalar = (av) => InstalarNsis(cri, "DLB-Criativo-Instalador.exe", av);

            var sis = new Programa
            {
                Id = "sistema", Nome = "Lumen Sistema", Processo = "LumenSistema", ProcessoAntigo = "DLBSistema",
                Descricao = "Monitor do PC: temperatura, FPS no jogo, Modo Jogo, Modo Render e manutenção.",
                Cor = Tema.Creme,
            };
            sis.Checar = () =>
            {
                var exe = Path.Combine(SistemaPasta, SistemaExe);
                var instaladoAntigo = Path.Combine(SistemaPastaAntiga, "DLBSistema.exe");
                var antigo = Path.Combine(Locais.Downloads, "dlb-sistema", "DLB Sistema", "DLBSistema.exe");
                sis.PastaAntiga = false;
                if (File.Exists(exe))
                {
                    sis.ExeInstalado = exe;
                    var vt = Path.Combine(SistemaPasta, "versao.txt");
                    sis.VersaoInstalada = File.Exists(vt) ? File.ReadAllText(vt).Trim() : null;
                }
                else if (File.Exists(instaladoAntigo)) { sis.ExeInstalado = instaladoAntigo; sis.VersaoInstalada = null; sis.PastaAntiga = true; }
                else if (File.Exists(antigo)) { sis.ExeInstalado = antigo; sis.VersaoInstalada = null; sis.PastaAntiga = true; }
                else { sis.ExeInstalado = null; sis.VersaoInstalada = null; }
                var (ver, url) = Item("sistema");
                sis.VersaoNova = ver; sis.UrlInstalador = url;
                return Task.CompletedTask;
            };
            sis.Instalar = (av) => InstalarSistema(sis, av);

            var leg = new Programa
            {
                Id = "legendas", Nome = "Lumen Legendas", Processo = "Adobe Premiere Pro",
                Descricao = "Plugin do Premiere: textos e legendas animadas, com legenda automática que ouve o vídeo.",
                Cor = Tema.Laranja,
            };
            leg.Checar = () =>
            {
                var man = Path.Combine(LegendasPasta, "CSXS", "manifest.xml");
                if (File.Exists(man))
                {
                    leg.ExeInstalado = AcharPremiere() ?? LegendasPasta; // "Abrir" abre o Premiere
                    var vt = Path.Combine(LegendasPasta, "versao.txt");
                    leg.VersaoInstalada = File.Exists(vt) ? File.ReadAllText(vt).Trim() : null;
                }
                else { leg.ExeInstalado = null; leg.VersaoInstalada = null; }
                var (ver, url) = Item("legendas");
                leg.VersaoNova = ver; leg.UrlInstalador = url;
                return Task.CompletedTask;
            };
            leg.Instalar = (av) => InstalarLegendas(leg, av);

            var bx = new Programa
            {
                Id = "baixador", Nome = "Lumen Baixador para Premiere", Processo = "Adobe Premiere Pro",
                Descricao = "Plugin do Premiere: baixa vídeo ou só o áudio por link (YouTube, Instagram, Vimeo…) e já importa no projeto.",
                Cor = Tema.Azul,
            };
            bx.Checar = () =>
            {
                var man = Path.Combine(BaixadorPasta, "CSXS", "manifest.xml");
                if (File.Exists(man))
                {
                    bx.ExeInstalado = AcharPremiere() ?? BaixadorPasta; // "Abrir" abre o Premiere
                    var vt = Path.Combine(BaixadorPasta, "versao.txt");
                    bx.VersaoInstalada = File.Exists(vt) ? File.ReadAllText(vt).Trim() : null;
                }
                else { bx.ExeInstalado = null; bx.VersaoInstalada = null; }
                var (ver, url) = Item("baixador");
                bx.VersaoNova = ver; bx.UrlInstalador = url;
                return Task.CompletedTask;
            };
            bx.Instalar = (av) => InstalarBaixador(bx, av);

            var bxpc = new Programa
            {
                Id = "baixadorpc", Nome = "Lumen Baixador", Processo = "LumenBaixador", ProcessoAntigo = "DLBBaixadorPC",
                Descricao = "Programa do PC (sem Premiere): cola o link e baixa o vídeo em MP4 ou só o áudio em MP3.",
                Cor = Tema.Verde,
            };
            bxpc.Checar = () =>
            {
                var exe = Path.Combine(BaixadorPcPasta, BaixadorExe);
                var velho = Path.Combine(BaixadorPcPastaAntiga, "DLBBaixadorPC.exe");
                bxpc.PastaAntiga = false;
                if (File.Exists(exe))
                {
                    bxpc.ExeInstalado = exe;
                    var vt = Path.Combine(BaixadorPcPasta, "versao.txt");
                    bxpc.VersaoInstalada = File.Exists(vt) ? File.ReadAllText(vt).Trim() : null;
                }
                else if (File.Exists(velho))
                {
                    // ainda é o "DLB Baixador PC": conta como instalado, mas pede a atualização para o Lumen Baixador
                    bxpc.ExeInstalado = velho; bxpc.VersaoInstalada = null; bxpc.PastaAntiga = true;
                }
                else { bxpc.ExeInstalado = null; bxpc.VersaoInstalada = null; }
                var (ver, url) = Item("baixador_pc");
                bxpc.VersaoNova = ver; bxpc.UrlInstalador = url;
                return Task.CompletedTask;
            };
            bxpc.Instalar = (av) => InstalarBaixadorPc(bxpc, av);

            return new List<Programa> { dlb, cri, sis, leg, bx, bxpc };
        }

        // ---------- Lumen Baixador (programa do Windows, sem Premiere; antes "DLB Baixador PC") ----------
        // Só o .exe: o yt-dlp ele mesmo baixa na 1ª vez; ffmpeg/Deno ele reaproveita do plugin do Premiere se tiver.
        public const string BaixadorExe = "LumenBaixador.exe";
        public static string BaixadorPcPasta => Path.Combine(Locais.Local, "Programs", "Lumen Baixador");
        public static string BaixadorPcPastaAntiga => Path.Combine(Locais.Local, "Programs", "DLB Baixador PC");

        static async Task InstalarBaixadorPc(Programa p, Action<string, int> av)
        {
            if (p.UrlInstalador == null) throw new Exception("Sem internet ou o Lumen Baixador ainda não foi publicado no site.");
            if (Sistema.Aberto(p.Processo) || Sistema.Aberto("DLBBaixadorPC"))
                throw new Exception("Feche o Lumen Baixador primeiro e tente de novo.");
            var zip = Path.Combine(Locais.Temp, "Lumen-Baixador.zip");
            av("Baixando Lumen Baixador…", 0);
            await Rede.Baixar(p.UrlInstalador, zip, pc => av($"Baixando Lumen Baixador… {pc}%", pc));
            av("Instalando Lumen Baixador…", -1);
            await Task.Run(() =>
            {
                var novo = BaixadorPcPasta + ".novo";
                if (Directory.Exists(novo)) Directory.Delete(novo, true);
                ZipFile.ExtractToDirectory(zip, novo);
                // aceita o pacote novo (LumenBaixador.exe) e o antigo (DLBBaixadorPC.exe)
                var dentro = Directory.GetFiles(novo, BaixadorExe, SearchOption.AllDirectories).FirstOrDefault()
                             ?? Directory.GetFiles(novo, "DLBBaixadorPC.exe", SearchOption.AllDirectories).FirstOrDefault()
                             ?? throw new Exception("O pacote do Lumen Baixador veio sem o programa dentro.");
                var raiz = Path.GetDirectoryName(dentro);
                Directory.CreateDirectory(Path.GetDirectoryName(BaixadorPcPasta));
                if (Directory.Exists(BaixadorPcPasta)) Directory.Delete(BaixadorPcPasta, true);
                Directory.Move(raiz, BaixadorPcPasta);
                if (Directory.Exists(novo)) Directory.Delete(novo, true);
                if (Path.GetFileName(dentro) != BaixadorExe)
                    File.Move(Path.Combine(BaixadorPcPasta, Path.GetFileName(dentro)), Path.Combine(BaixadorPcPasta, BaixadorExe));
                File.WriteAllText(Path.Combine(BaixadorPcPasta, "versao.txt"), p.VersaoNova ?? "");
                var exe = Path.Combine(BaixadorPcPasta, BaixadorExe);
                Sistema.Atalho(Path.Combine(Sistema.AreaDeTrabalho, "Lumen Baixador.lnk"), exe);
                Sistema.Atalho(Path.Combine(Sistema.MenuIniciar, "Lumen Baixador.lnk"), exe);

                // tira o "DLB Baixador PC" antigo (só o programa e os atalhos; as ferramentas e a pasta de vídeos ficam)
                foreach (var l in new[] { Path.Combine(Sistema.AreaDeTrabalho, "DLB Baixador PC.lnk"), Path.Combine(Sistema.MenuIniciar, "DLB Baixador PC.lnk") })
                    try { File.Delete(l); } catch { }
                try { if (Directory.Exists(BaixadorPcPastaAntiga)) Directory.Delete(BaixadorPcPastaAntiga, true); } catch (Exception e) { Log.Info("apagar Baixador antigo: " + e.Message); }
                try { File.Delete(zip); } catch { }
            });
            Log.Info($"Lumen Baixador instalado ({p.VersaoNova}).");
        }

        // ---------- DLB Baixador (plugin do Premiere) ----------
        // Só o painel: o yt-dlp, o Deno e o ffmpeg o próprio painel baixa na 1ª vez ("Preparar agora").
        public static string BaixadorPasta => Path.Combine(Locais.Roaming, "Adobe", "CEP", "extensions", "com.dlb.baixador");

        static async Task InstalarBaixador(Programa p, Action<string, int> av)
        {
            if (p.UrlInstalador == null) throw new Exception("Sem internet ou o Lumen Baixador para Premiere ainda não foi publicado no site.");
            if (Sistema.Aberto(p.Processo))
                throw new Exception("Feche o Premiere primeiro e tente de novo.");
            var zip = Path.Combine(Locais.Temp, "DLB-Baixador.zip");
            av("Baixando Lumen Baixador para Premiere…", 0);
            await Rede.Baixar(p.UrlInstalador, zip, pc => av($"Baixando Lumen Baixador para Premiere… {pc}%", pc));
            av("Instalando o plugin no Premiere…", -1);
            await Task.Run(() => InstalarPainelCep(zip, BaixadorPasta, p.VersaoNova, "Lumen Baixador para Premiere"));
            Log.Info($"DLB Baixador instalado ({p.VersaoNova}).");
        }

        /// <summary>Extrai um painel CEP (.zip com CSXS\manifest.xml) na pasta de extensões e liga o PlayerDebugMode.</summary>
        static void InstalarPainelCep(string zip, string pasta, string versao, string nome)
        {
            var novo = pasta + ".novo";
            if (Directory.Exists(novo)) Directory.Delete(novo, true);
            ZipFile.ExtractToDirectory(zip, novo);
            var man = Directory.GetFiles(novo, "manifest.xml", SearchOption.AllDirectories).FirstOrDefault()
                      ?? throw new Exception($"O pacote do {nome} veio sem o manifest.xml.");
            var raiz = Path.GetDirectoryName(Path.GetDirectoryName(man)); // ...\CSXS\manifest.xml → pasta do plugin
            Directory.CreateDirectory(Path.GetDirectoryName(pasta));
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
            Directory.Move(raiz, pasta);
            if (Directory.Exists(novo)) Directory.Delete(novo, true);
            File.WriteAllText(Path.Combine(pasta, "versao.txt"), versao ?? "");
            try { File.Delete(zip); } catch { }
            // deixa o Premiere abrir painéis que não vieram da loja da Adobe (só para este usuário)
            for (int n = 9; n <= 13; n++)
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey($@"Software\Adobe\CSXS.{n}"))
                    k?.SetValue("PlayerDebugMode", "1");
        }

        // ---------- DLB Legendas (plugin do Premiere + transcrição) ----------
        public static string LegendasPasta => Path.Combine(Locais.Roaming, "Adobe", "CEP", "extensions", "com.dlb.legendas");
        public static string WhisperPasta => Path.Combine(Locais.Documentos, "DLB Legendas", "whisper");

        static string AcharPremiere()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Adobe Premiere Pro.exe"))
                { var v = k?.GetValue("") as string; if (!string.IsNullOrEmpty(v) && File.Exists(v.Trim('"'))) return v.Trim('"'); }
            }
            catch { }
            var bases = new List<string> { Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles") ?? @"C:\Program Files", "Adobe") };
            foreach (var d in DriveInfo.GetDrives())
                try { if (d.DriveType == DriveType.Fixed && d.IsReady) { bases.Add(Path.Combine(d.RootDirectory.FullName, "premiere")); bases.Add(Path.Combine(d.RootDirectory.FullName, "Adobe")); } } catch { }
            foreach (var b in bases)
                try
                {
                    if (!Directory.Exists(b)) continue;
                    var achou = Directory.GetDirectories(b, "Adobe Premiere Pro*").OrderByDescending(x => x)
                        .Select(x => Path.Combine(x, "Adobe Premiere Pro.exe")).FirstOrDefault(File.Exists);
                    if (achou != null) return achou;
                }
                catch { }
            return null;
        }

        static async Task InstalarLegendas(Programa p, Action<string, int> av)
        {
            if (p.UrlInstalador == null) throw new Exception("Sem internet ou o Lumen Legendas ainda não foi publicado no site.");
            if (Sistema.Aberto(p.Processo))
                throw new Exception("Feche o Premiere primeiro e tente de novo.");

            // 1) o plugin
            var zip = Path.Combine(Locais.Temp, "DLB-Legendas.zip");
            av("Baixando Lumen Legendas…", 0);
            await Rede.Baixar(p.UrlInstalador, zip, pc => av($"Baixando Lumen Legendas… {pc}%", pc));
            av("Instalando o plugin no Premiere…", -1);
            await Task.Run(() => InstalarPainelCep(zip, LegendasPasta, p.VersaoNova, "Lumen Legendas"));

            // 2) a transcrição (Whisper na placa de vídeo) — só baixa o que faltar
            Directory.CreateDirectory(Path.Combine(WhisperPasta, "bin"));
            var (_, urlW) = Item("legendas_whisper");
            if (urlW != null && !File.Exists(Path.Combine(WhisperPasta, "bin", "whisper-server.exe")))
            {
                var wz = Path.Combine(Locais.Temp, "DLB-Legendas-Transcricao.zip");
                av("Baixando a transcrição automática…", 0);
                await Rede.Baixar(urlW, wz, pc => av($"Baixando a transcrição automática… {pc}%", pc));
                await Task.Run(() =>
                {
                    using (var z = ZipFile.OpenRead(wz))
                        foreach (var e in z.Entries)
                            if (e.Name != "") e.ExtractToFile(Path.Combine(WhisperPasta, "bin", e.Name), true);
                    try { File.Delete(wz); } catch { }
                });
            }
            var modelos = new[] {
                ("ggml-large-v3-turbo-q5_0.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin", "o \"cérebro\" da transcrição (~550 MB)"),
                ("ggml-silero-v5.1.2.bin", "https://huggingface.co/ggml-org/whisper-vad/resolve/main/ggml-silero-v5.1.2.bin", "o filtro de silêncio") };
            foreach (var (arq, url, nome) in modelos)
            {
                var dest = Path.Combine(WhisperPasta, arq);
                if (File.Exists(dest)) continue;
                av($"Baixando {nome}…", 0);
                await Rede.Baixar(url, dest, pc => av($"Baixando {nome}… {pc}%", pc));
            }
            Log.Info($"DLB Legendas instalado ({p.VersaoNova}).");
        }

        public const string SistemaExe = "LumenSistema.exe";
        public static string SistemaPasta => Path.Combine(Locais.Local, "Programs", "Lumen Sistema");
        public static string SistemaPastaAntiga => Path.Combine(Locais.Local, "Programs", "DLB Sistema");

        // ---------- instaladores do DLB e do DLB Criativo (Electron/NSIS) ----------
        static async Task InstalarNsis(Programa p, string arquivo, Action<string, int> av)
        {
            if (p.UrlInstalador == null) throw new Exception("Sem internet ou endereço do instalador indisponível.");
            var dest = Path.Combine(Locais.Temp, arquivo);
            av($"Baixando {p.Nome}…", 0);
            await Rede.Baixar(p.UrlInstalador, dest, pc => av($"Baixando {p.Nome}… {pc}%", pc));
            av($"Instalando {p.Nome}…", -1);
            // /S = instala sem perguntas, no mesmo lugar de antes (por usuário, sem pedir administrador)
            var cod = await Task.Run(() => Sistema.Rodar(dest, "/S"));
            try { File.Delete(dest); } catch { }
            if (cod != 0) throw new Exception($"O instalador do {p.Nome} terminou com erro ({cod}).");
            Log.Info($"{p.Nome} instalado ({p.VersaoNova}).");
        }

        // ---------- DLB Sistema (.zip + .NET 8) ----------
        static bool TemNet8Desktop()
        {
            foreach (var pf in new[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramW6432") })
            {
                if (string.IsNullOrEmpty(pf)) continue;
                var d = Path.Combine(pf, "dotnet", "shared", "Microsoft.WindowsDesktop.App");
                if (Directory.Exists(d) && Directory.GetDirectories(d, "8.*").Length > 0) return true;
            }
            return false;
        }

        static async Task InstalarSistema(Programa p, Action<string, int> av)
        {
            if (p.UrlInstalador == null) throw new Exception("Sem internet ou o Lumen Sistema ainda não foi publicado no site.");
            if (Sistema.Aberto(p.Processo) || Sistema.Aberto(p.ProcessoAntigo))
                throw new Exception("Feche o Lumen Sistema primeiro (clique com o botão direito no ícone perto do relógio › Sair) e tente de novo.");

            if (!TemNet8Desktop())
            {
                var rt = Path.Combine(Locais.Temp, "dotnet8-desktop.exe");
                av("Baixando o .NET 8 (necessário para o Lumen Sistema)…", 0);
                await Rede.Baixar("https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe", rt, pc => av($"Baixando o .NET 8… {pc}%", pc));
                av("Instalando o .NET 8 (o Windows vai pedir permissão)…", -1);
                await Task.Run(() =>
                {
                    var pr = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(rt, "/install /quiet /norestart") { UseShellExecute = true, Verb = "runas" });
                    pr.WaitForExit();
                });
                try { File.Delete(rt); } catch { }
                if (!TemNet8Desktop()) throw new Exception("O .NET 8 não foi instalado. Tente de novo e aceite a permissão do Windows.");
            }

            var zip = Path.Combine(Locais.Temp, "Lumen-Sistema.zip");
            av("Baixando Lumen Sistema…", 0);
            await Rede.Baixar(p.UrlInstalador, zip, pc => av($"Baixando Lumen Sistema… {pc}%", pc));
            av("Instalando Lumen Sistema…", -1);
            await Task.Run(() =>
            {
                var novo = SistemaPasta + ".novo";
                if (Directory.Exists(novo)) Directory.Delete(novo, true);
                ZipFile.ExtractToDirectory(zip, novo);
                // o .zip pode ter tudo dentro de uma pasta só
                var dentro = Directory.GetFiles(novo, SistemaExe, SearchOption.AllDirectories).FirstOrDefault()
                             ?? Directory.GetFiles(novo, "DLBSistema.exe", SearchOption.AllDirectories).FirstOrDefault()
                             ?? throw new Exception("O pacote do Lumen Sistema veio sem o programa dentro.");
                var raiz = Path.GetDirectoryName(dentro);
                if (Directory.Exists(SistemaPasta)) Directory.Delete(SistemaPasta, true);
                Directory.Move(raiz, SistemaPasta);
                if (Directory.Exists(novo)) Directory.Delete(novo, true);
                File.WriteAllText(Path.Combine(SistemaPasta, "versao.txt"), p.VersaoNova ?? "");
                var exe = Path.Combine(SistemaPasta, Path.GetFileName(dentro));
                Sistema.Atalho(Path.Combine(Sistema.AreaDeTrabalho, "Lumen Sistema.lnk"), exe);
                Sistema.Atalho(Path.Combine(Sistema.MenuIniciar, "Lumen Sistema.lnk"), exe);
                // tira o DLB Sistema antigo (programa e atalhos; os dados ficam e o Lumen Sistema copia na 1ª vez)
                foreach (var l in new[] { Path.Combine(Sistema.AreaDeTrabalho, "DLB Sistema.lnk"), Path.Combine(Sistema.MenuIniciar, "DLB Sistema.lnk") })
                    try { File.Delete(l); } catch { }
                try { if (Directory.Exists(SistemaPastaAntiga)) Directory.Delete(SistemaPastaAntiga, true); } catch (Exception e) { Log.Info("apagar Sistema antigo: " + e.Message); }
                try { File.Delete(zip); } catch { }
            });
            Log.Info($"DLB Sistema instalado ({p.VersaoNova}).");
        }
    }
}
