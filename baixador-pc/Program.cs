using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BaixadorPc
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela());
        }
    }

    /// <summary>Janela única: cola o link, escolhe o formato, baixa.</summary>
    class Janela : Form
    {
        // mesmas cores da Central DLB
        static readonly Color Fundo = Color.FromArgb(0x17, 0x17, 0x19), Cartao = Color.FromArgb(0x22, 0x22, 0x26),
            Texto = Color.FromArgb(0xEC, 0xEB, 0xE7), Apagado = Color.FromArgb(0x9A, 0x9A, 0xA0),
            Azul = Color.FromArgb(0x3B, 0x8B, 0xEB), Verde = Color.FromArgb(0x3E, 0xCF, 0x9A), Vermelho = Color.FromArgb(0xFF, 0x6B, 0x6B);

        static readonly string Docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        static readonly string Bin = Path.Combine(Docs, "DLB Baixador PC", "bin");
        static readonly string BinPremiere = Path.Combine(Docs, "DLB Baixador", "bin"); // o plugin do Premiere já pode ter ffmpeg/Deno
        static readonly string Ytdlp = Path.Combine(Bin, "yt-dlp.exe");
        static readonly string Config = Path.Combine(Docs, "DLB Baixador PC", "pasta.txt");

        readonly TextBox link = new TextBox(), pasta = new TextBox();
        readonly ComboBox formato = new ComboBox();
        readonly Button baixar, colar, procurar, abrir, atualizar;
        readonly ProgressBar barra = new ProgressBar();
        readonly Label status;
        Process proc;
        string ultimoErro, ultimoArquivo;

        public Janela()
        {
            Text = "DLB Baixador PC";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Fundo; ForeColor = Texto;
            Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(600, 330);

            Controls.Add(Rotulo("Link do vídeo (YouTube, Instagram, TikTok, Vimeo…)", 20, 16));
            Campo(link, 20, 40, 460);
            colar = Botao("Colar", 490, 38, 90); colar.Click += (s, e) => { link.Text = (Clipboard.GetText() ?? "").Trim(); };

            Controls.Add(Rotulo("Formato", 20, 82));
            formato.DropDownStyle = ComboBoxStyle.DropDownList;
            formato.Items.AddRange(new object[] { "Vídeo MP4 — melhor qualidade", "Vídeo MP4 — até 1080p", "Vídeo MP4 — até 720p", "Só o áudio (MP3)" });
            formato.SelectedIndex = 0; formato.Location = new Point(20, 104); formato.Width = 260;
            formato.BackColor = Cartao; formato.ForeColor = Texto; formato.FlatStyle = FlatStyle.Flat;
            Controls.Add(formato);

            Controls.Add(Rotulo("Salvar em", 300, 82));
            Campo(pasta, 300, 104, 180);
            pasta.Text = File.Exists(Config) ? File.ReadAllText(Config).Trim() : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "DLB Baixador");
            procurar = Botao("Procurar", 490, 102, 90);
            procurar.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { SelectedPath = pasta.Text })
                    if (d.ShowDialog(this) == DialogResult.OK) pasta.Text = d.SelectedPath;
            };

            baixar = Botao("BAIXAR", 20, 150, 560, 46);
            baixar.BackColor = Azul; baixar.ForeColor = Color.White; baixar.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            baixar.Click += async (s, e) => await Baixar();
            AcceptButton = baixar;

            barra.Location = new Point(20, 210); barra.Size = new Size(560, 14); barra.Maximum = 1000;
            Controls.Add(barra);
            status = Rotulo("Cole um link e clique em BAIXAR.", 20, 232); status.ForeColor = Apagado;
            status.AutoSize = false; status.Size = new Size(560, 40);
            Controls.Add(status);

            abrir = Botao("Abrir pasta", 20, 280, 130);
            abrir.Click += (s, e) =>
            {
                Directory.CreateDirectory(pasta.Text);
                if (ultimoArquivo != null && File.Exists(ultimoArquivo)) Process.Start("explorer.exe", $"/select,\"{ultimoArquivo}\"");
                else Process.Start("explorer.exe", $"\"{pasta.Text}\"");
            };
            atualizar = Botao("Atualizar o motor", 160, 280, 160);
            atualizar.Click += async (s, e) => { Travar(true); try { await PrepararYtdlp(true); Status("Motor atualizado.", Verde); } catch (Exception ex) { Status(ex.Message, Vermelho); } Travar(false); };

            Shown += (s, e) =>
            {
                var c = (Clipboard.GetText() ?? "").Trim();
                if (c.StartsWith("http")) link.Text = c;
                link.Focus();
            };
            FormClosing += (s, e) => { try { if (proc != null && !proc.HasExited) proc.Kill(); } catch { } };
        }

        // ---------- montagem da tela ----------
        Label Rotulo(string t, int x, int y) => new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = Apagado };
        void Campo(TextBox t, int x, int y, int w)
        {
            t.Location = new Point(x, y); t.Width = w; t.BackColor = Cartao; t.ForeColor = Texto; t.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(t);
        }
        Button Botao(string t, int x, int y, int w, int h = 30)
        {
            var b = new Button { Text = t, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.Flat, BackColor = Cartao, ForeColor = Texto, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = Color.FromArgb(0x33, 0x33, 0x38);
            Controls.Add(b);
            return b;
        }
        void Status(string t, Color? cor = null) { status.Text = t; status.ForeColor = cor ?? Apagado; }
        void Travar(bool sim) { foreach (var b in new[] { baixar, colar, procurar, atualizar }) b.Enabled = !sim; formato.Enabled = link.Enabled = pasta.Enabled = !sim; }

        // ---------- motor (yt-dlp) ----------
        /// <summary>Deixa pronto o que o download precisa (só na 1ª vez ou ao "Atualizar o motor"):
        /// yt-dlp (o motor), ffmpeg (junta vídeo + áudio — o YouTube manda separado) e Deno (o YouTube exige para liberar os formatos).</summary>
        async Task PrepararYtdlp(bool forcar)
        {
            Directory.CreateDirectory(Bin);
            if (forcar || !File.Exists(Ytdlp))
                await BaixarArquivo("https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe", Ytdlp, "o motor de download");
            if (Achar("ffmpeg.exe") == null)
                await BaixarDoZip("https://github.com/yt-dlp/FFmpeg-Builds/releases/latest/download/ffmpeg-master-latest-win64-gpl.zip",
                    new[] { "ffmpeg.exe", "ffprobe.exe" }, "o ffmpeg (junta vídeo e áudio, ~140 MB)");
            if (forcar || Achar("deno.exe") == null)
                await BaixarDoZip("https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip",
                    new[] { "deno.exe" }, "o Deno (exigido pelo YouTube, ~45 MB)");
        }

        async Task BaixarArquivo(string url, string destino, string nome)
        {
            var tmp = destino + ".baixando";
            using (var h = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
            {
                h.DefaultRequestHeaders.UserAgent.ParseAdd("DLB-Baixador-PC");
                using (var r = await h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    r.EnsureSuccessStatusCode();
                    var total = r.Content.Headers.ContentLength ?? 0;
                    using (var de = await r.Content.ReadAsStreamAsync())
                    using (var para = File.Create(tmp))
                    {
                        var buf = new byte[81920]; long lido = 0; int n, ultimo = -1;
                        while ((n = await de.ReadAsync(buf, 0, buf.Length)) > 0)
                        {
                            await para.WriteAsync(buf, 0, n); lido += n;
                            int pc = total > 0 ? (int)(lido * 100 / total) : -1;
                            if (pc != ultimo)
                            {
                                ultimo = pc;
                                if (pc >= 0) barra.Value = pc * 10;
                                Status($"Preparando (só na primeira vez): baixando {nome}… {(pc >= 0 ? pc + "%" : (lido / 1048576) + " MB")}");
                            }
                        }
                    }
                }
            }
            if (File.Exists(destino)) File.Delete(destino);
            File.Move(tmp, destino);
            barra.Value = 0;
        }

        async Task BaixarDoZip(string url, string[] arquivos, string nome)
        {
            var zip = Path.Combine(Bin, "temp.zip");
            await BaixarArquivo(url, zip, nome);
            Status($"Preparando: instalando {nome.Split('(')[0].Trim()}…");
            await Task.Run(() =>
            {
                using (var z = System.IO.Compression.ZipFile.OpenRead(zip))
                    foreach (var e in z.Entries)
                        if (arquivos.Contains(e.Name, StringComparer.OrdinalIgnoreCase))
                            System.IO.Compression.ZipFileExtensions.ExtractToFile(e, Path.Combine(Bin, e.Name), true);
                File.Delete(zip);
            });
        }

        /// <summary>Procura uma ferramenta (ffmpeg, deno) na nossa pasta, na do plugin do Premiere ou no PATH.</summary>
        static string Achar(string exe)
        {
            foreach (var d in new[] { Bin, BinPremiere })
            {
                var achou = Directory.Exists(d) ? Directory.GetFiles(d, exe, SearchOption.AllDirectories).FirstOrDefault() : null;
                if (achou != null) return achou;
            }
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                try { var c = Path.Combine(d.Trim(), exe); if (File.Exists(c)) return c; } catch { }
            return null;
        }

        static string Aspas(string s) => "\"" + s.Replace("\"", "\\\"") + "\"";

        async Task Baixar()
        {
            var url = link.Text.Trim();
            if (!url.StartsWith("http")) { Status("Cole um link que comece com http.", Vermelho); link.Focus(); return; }
            Travar(true); barra.Value = 0; ultimoErro = null; ultimoArquivo = null;
            try
            {
                Directory.CreateDirectory(pasta.Text);
                File.WriteAllText(Config, pasta.Text);
                await PrepararYtdlp(false);

                var ffmpeg = Achar("ffmpeg.exe");
                var deno = Achar("deno.exe");
                bool ff = ffmpeg != null;
                string sel;
                switch (formato.SelectedIndex)
                {
                    case 1: sel = ff ? "bv*[height<=1080][ext=mp4]+ba[ext=m4a]/bv*[height<=1080]+ba/b" : "b[height<=1080][ext=mp4]/b"; break;
                    case 2: sel = ff ? "bv*[height<=720][ext=mp4]+ba[ext=m4a]/bv*[height<=720]+ba/b" : "b[height<=720][ext=mp4]/b"; break;
                    case 3: sel = "ba[ext=m4a]/ba"; break;
                    default: sel = ff ? "bv*[ext=mp4]+ba[ext=m4a]/bv*+ba/b" : "b[ext=mp4]/b"; break;
                }
                var a = new StringBuilder("--newline --no-playlist --no-mtime --encoding utf-8 ");
                a.Append("-f ").Append(Aspas(sel)).Append(' ');
                a.Append("-o ").Append(Aspas(Path.Combine(pasta.Text, "%(title).150B.%(ext)s"))).Append(' ');
                a.Append("--print after_move:filepath --progress "); // --print deixa quieto; --progress devolve a barra
                if (ff) a.Append("--ffmpeg-location ").Append(Aspas(Path.GetDirectoryName(ffmpeg))).Append(' ');
                if (ff && formato.SelectedIndex < 3) a.Append("--merge-output-format mp4 ");
                if (ff && formato.SelectedIndex == 3) a.Append("-x --audio-format mp3 --audio-quality 0 ");
                a.Append(Aspas(url));

                var psi = new ProcessStartInfo(Ytdlp, a.ToString())
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                };
                if (deno != null) psi.EnvironmentVariables["PATH"] = Path.GetDirectoryName(deno) + ";" + psi.EnvironmentVariables["PATH"];

                Status("Começando…");
                proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                var fim = new TaskCompletionSource<int>();
                proc.OutputDataReceived += (s, e) => { if (e.Data != null) BeginInvoke((Action)(() => Linha(e.Data))); };
                proc.ErrorDataReceived += (s, e) => { if (e.Data != null && e.Data.StartsWith("ERROR")) ultimoErro = e.Data; };
                proc.Exited += (s, e) => fim.TrySetResult(proc.ExitCode);
                proc.Start(); proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
                var cod = await fim.Task;
                await Task.Delay(200); // deixa chegar as últimas linhas

                if (cod == 0)
                {
                    barra.Value = 1000;
                    var nome = ultimoArquivo != null ? Path.GetFileName(ultimoArquivo) : "arquivo";
                    Status("Pronto! " + nome + (ff || formato.SelectedIndex >= 2 ? "" : "  (para qualidade acima de 720p, instale o DLB Baixador do Premiere ou o ffmpeg)"), Verde);
                    link.Text = "";
                }
                else Status(Traduzir(ultimoErro), Vermelho);
            }
            catch (Exception ex) { Status("Erro: " + ex.Message, Vermelho); }
            finally { Travar(false); }
        }

        void Linha(string l)
        {
            var m = Regex.Match(l, @"\[download\]\s+([\d.]+)%(.*)");
            if (m.Success)
            {
                if (double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pc))
                    barra.Value = Math.Max(0, Math.Min(1000, (int)(pc * 10)));
                var resto = m.Groups[2].Value.Replace(" of ", " de ").Replace(" at ", " a ").Replace(" ETA ", " — falta ").Trim();
                Status($"Baixando {m.Groups[1].Value}%  {resto}");
            }
            else if (l.StartsWith("[Merger]") || l.StartsWith("[ExtractAudio]") || l.StartsWith("[VideoConvertor]")) Status("Finalizando o arquivo…");
            else if (!l.StartsWith("[") && File.Exists(l.Trim())) ultimoArquivo = l.Trim();
        }

        static string Traduzir(string erro)
        {
            if (string.IsNullOrEmpty(erro)) return "Não deu certo. Tente clicar em \"Atualizar o motor\" e baixar de novo.";
            var e = erro.ToLowerInvariant();
            if (e.Contains("private")) return "Esse vídeo é privado.";
            if (e.Contains("sign in") || e.Contains("login")) return "Esse vídeo pede login (idade ou conteúdo restrito).";
            if (e.Contains("unsupported url")) return "Esse site ou link não é aceito.";
            if (e.Contains("unavailable")) return "Esse vídeo não está disponível.";
            if (e.Contains("network") || e.Contains("timed out") || e.Contains("getaddrinfo")) return "Sem internet ou a conexão caiu.";
            return "Não deu certo. Clique em \"Atualizar o motor\" e tente de novo. (" + (erro.Length > 120 ? erro.Substring(0, 120) + "…" : erro) + ")";
        }
    }
}
