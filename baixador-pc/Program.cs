using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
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

    /// <summary>Visual Lumen (o mesmo da Lumen Central e do Lumen Import): preto e branco; o selecionado e a ação principal ficam brancos.</summary>
    static class Cor
    {
        public static readonly Color Fundo = Color.FromArgb(0x0C, 0x0D, 0x0F), Cartao = Color.FromArgb(0x15, 0x16, 0x19),
            Cartao2 = Color.FromArgb(0x1D, 0x1E, 0x22), Borda = Color.FromArgb(0x2E, 0x2F, 0x34),
            Texto = Color.FromArgb(0xF2, 0xF2, 0xF3), Apagado = Color.FromArgb(0x8B, 0x8D, 0x93),
            Branco = Color.White, Azul = Color.White, Laranja = Color.FromArgb(0xF0, 0xC6, 0x74),
            Verde = Color.FromArgb(0x9F, 0xE0, 0xB5), Vermelho = Color.FromArgb(0xF0, 0x8C, 0x8C);

        public static GraphicsPath Redondo(RectangleF r, float raio)
        {
            var p = new GraphicsPath(); float d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        public static Color Clarear(Color c, int q) => Color.FromArgb(c.A, Math.Min(255, c.R + q), Math.Min(255, c.G + q), Math.Min(255, c.B + q));
    }

    /// <summary>Botão arredondado desenhado à mão (normal, principal ou "pílula" de escolha).</summary>
    class Botao : Control
    {
        public Color Fundo = Cor.Cartao2, Frente = Cor.Texto, Contorno = Color.Empty;
        public bool Selecionado; public float Raio = 8;
        bool sobre, apertado;
        public Botao(string t)
        {
            Text = t; Cursor = Cursors.Hand; ForeColor = Cor.Texto;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            MouseEnter += (s, e) => { sobre = true; Invalidate(); };
            MouseLeave += (s, e) => { sobre = apertado = false; Invalidate(); };
            MouseDown += (s, e) => { apertado = true; Invalidate(); };
            MouseUp += (s, e) => { apertado = false; Invalidate(); };
            EnabledChanged += (s, e) => { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var f = Selecionado ? Cor.Azul : Fundo;
            if (!Enabled) f = Color.FromArgb(120, f);
            else if (apertado) f = Cor.Clarear(f, -15); else if (sobre) f = Cor.Clarear(f, f.GetBrightness() > 0.6f ? -18 : 14);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Cor.Redondo(r, Raio * DeviceDpi / 96f))
            {
                using (var b = new SolidBrush(f)) g.FillPath(b, p);
                var borda = Selecionado ? Color.Empty : Contorno;
                if (borda != Color.Empty) using (var pen = new Pen(borda)) g.DrawPath(pen, p);
            }
            var cor = Enabled ? (Selecionado ? Color.Black : Frente) : Cor.Apagado;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, cor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Barra de progresso fina e arredondada; Valor &lt; 0 = animação "procurando".</summary>
    class Barra : Control
    {
        double valor; int fase; readonly Timer anim = new Timer { Interval = 30 };
        public Color Cheio = Cor.Azul;
        public Barra()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            anim.Tick += (s, e) => { fase = (fase + 2) % 200; Invalidate(); };
        }
        public double Valor { get => valor; set { valor = value; anim.Enabled = value < 0; Invalidate(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent.BackColor);
            var r = new RectangleF(0, 0, Width - 1, Height - 1); float raio = Height / 2f;
            using (var p = Cor.Redondo(r, raio)) using (var b = new SolidBrush(Cor.Cartao2)) g.FillPath(b, p);
            RectangleF c;
            if (valor < 0) { float w = Width * 0.3f; c = new RectangleF((Width + w) * fase / 200f - w, 0, w, Height - 1); }
            else c = new RectangleF(0, 0, (float)((Width - 1) * Math.Min(1, valor)), Height - 1);
            if (c.Width < 1) return;
            g.SetClip(r);
            using (var p = Cor.Redondo(c, raio)) using (var b = new SolidBrush(Cheio)) g.FillPath(b, p);
        }
    }

    class Janela : Form
    {
        static readonly string Docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        static readonly string Pasta = PastaDados();
        static readonly string Bin = Path.Combine(Pasta, "bin");
        static readonly string BinPremiere = Path.Combine(Docs, "DLB Baixador", "bin"); // o plugin do Premiere já pode ter ffmpeg/Deno
        static readonly string YtdlpPasta = Path.Combine(Bin, "yt-dlp");
        static readonly string Ytdlp = Path.Combine(YtdlpPasta, "yt-dlp.exe"); // versão "pasta": abre ~1 s mais rápido que o .exe único
        static readonly string Config = Path.Combine(Pasta, "pasta.txt");

        /// <summary>Documentos\Lumen Baixador. Na 1ª vez, a pasta antiga "DLB Baixador PC" (motor já baixado e a pasta escolhida) é renomeada.</summary>
        static string PastaDados()
        {
            var nova = Path.Combine(Docs, "Lumen Baixador");
            var velha = Path.Combine(Docs, "DLB Baixador PC");
            if (!Directory.Exists(nova) && Directory.Exists(velha))
                try { Directory.Move(velha, nova); } catch { return velha; }
            return nova;
        }

        readonly TextBox link = new TextBox();
        readonly Botao colar = new Botao("Colar"), baixar = new Botao("Baixar"), trocarPasta = new Botao("Alterar"),
            abrir = new Botao("Abrir pasta"), atualizar = new Botao("Atualizar motor");
        readonly Botao[] formatos = { new Botao("Melhor qualidade"), new Botao("1080p"), new Botao("720p"), new Botao("Só áudio MP3") };
        readonly Label pastaTxt = new Label(), titulo = new Label(), status = new Label(), detalhe = new Label();
        readonly Barra barra = new Barra();
        readonly Panel caixaLink = new Panel();
        int formato;
        string pasta;
        Process proc;
        bool cancelado, baixando;
        DateTime inicio;
        string ultimoErro, ultimoArquivo;

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

        public Janela()
        {
            Text = "Lumen Baixador";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Cor.Fundo; ForeColor = Cor.Texto;
            Font = new Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(620, 500);
            DoubleBuffered = true;

            // ---- cabeçalho ----
            var logo = new PictureBox { Location = new Point(28, 24), Size = new Size(36, 36), SizeMode = PictureBoxSizeMode.Zoom };
            try { logo.Image = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); } catch { }
            Controls.Add(logo);
            Controls.Add(Rotulo("LUMEN BAIXADOR", 76, 22, 13f, Cor.Texto, FontStyle.Bold));
            Controls.Add(Rotulo("Cole o link e baixe o vídeo ou só o áudio", 77, 46, 9.5f, Cor.Apagado));

            // ---- link ----
            Controls.Add(Rotulo("LINK", 28, 88, 8.5f, Cor.Apagado, FontStyle.Bold));
            caixaLink.Location = new Point(28, 110); caixaLink.Size = new Size(564, 48); caixaLink.BackColor = Cor.Fundo;
            caixaLink.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Cor.Redondo(new RectangleF(0.5f, 0.5f, caixaLink.Width - 1.5f, caixaLink.Height - 1.5f), 10 * DeviceDpi / 96f))
                using (var b = new SolidBrush(Cor.Cartao)) using (var pen = new Pen(link.Focused ? Cor.Azul : Cor.Borda, link.Focused ? 1.5f : 1f))
                { e.Graphics.FillPath(b, p); e.Graphics.DrawPath(pen, p); }
            };
            link.BorderStyle = BorderStyle.None; link.BackColor = Cor.Cartao; link.ForeColor = Cor.Texto; link.Font = new Font("Segoe UI", 11f);
            link.Location = new Point(14, 13); link.Width = 440;
            link.GotFocus += (s, e) => caixaLink.Invalidate(); link.LostFocus += (s, e) => caixaLink.Invalidate();
            caixaLink.Controls.Add(link);
            colar.Location = new Point(466, 8); colar.Size = new Size(90, 32); colar.Fundo = Cor.Cartao2;
            colar.Click += (s, e) => { link.Text = (Clipboard.GetText() ?? "").Trim(); link.Focus(); link.SelectionStart = link.Text.Length; };
            caixaLink.Controls.Add(colar);
            Controls.Add(caixaLink);
            caixaLink.Resize += (s, e) => { link.Width = caixaLink.Width - colar.Width - 40; colar.Left = caixaLink.Width - colar.Width - 8; };

            // ---- formato (pílulas) ----
            Controls.Add(Rotulo("FORMATO", 28, 176, 8.5f, Cor.Apagado, FontStyle.Bold));
            int x = 28; int[] larg = { 160, 110, 110, 160 };
            for (int i = 0; i < formatos.Length; i++)
            {
                var b = formatos[i]; int n = i;
                b.Location = new Point(x, 198); b.Size = new Size(larg[i], 36); b.Raio = 18; b.Fundo = Cor.Cartao; b.Contorno = Cor.Borda;
                b.Click += (s, e) => Escolher(n);
                Controls.Add(b); x += larg[i] + 8;
            }

            // ---- pasta ----
            Controls.Add(Rotulo("SALVAR EM", 28, 252, 8.5f, Cor.Apagado, FontStyle.Bold));
            pastaTxt.Location = new Point(28, 276); pastaTxt.Size = new Size(460, 22); pastaTxt.ForeColor = Cor.Texto;
            pastaTxt.AutoEllipsis = true; pastaTxt.UseMnemonic = false;
            Controls.Add(pastaTxt);
            trocarPasta.Location = new Point(500, 270); trocarPasta.Size = new Size(92, 32); trocarPasta.Fundo = Cor.Cartao; trocarPasta.Contorno = Cor.Borda;
            trocarPasta.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { SelectedPath = pasta, Description = "Onde salvar os vídeos baixados" })
                    if (d.ShowDialog(this) == DialogResult.OK) { DefinirPasta(d.SelectedPath); try { File.WriteAllText(Config, pasta); } catch { } }
            };
            Controls.Add(trocarPasta);

            // ---- botão principal ----
            baixar.Location = new Point(28, 322); baixar.Size = new Size(564, 50); baixar.Raio = 10;
            baixar.Fundo = Cor.Branco; baixar.Frente = Color.Black; baixar.Font = new Font("Segoe UI Semibold", 12f);
            baixar.Click += async (s, e) => { if (baixando) Cancelar(); else await Baixar(); };
            Controls.Add(baixar);

            // ---- andamento ----
            barra.Location = new Point(28, 386); barra.Size = new Size(564, 8); barra.Visible = false;
            Controls.Add(barra);
            titulo.Location = new Point(28, 400); titulo.Size = new Size(564, 20); titulo.ForeColor = Cor.Texto; titulo.AutoEllipsis = true; titulo.UseMnemonic = false;
            titulo.Font = new Font("Segoe UI Semibold", 9.5f);
            Controls.Add(titulo);
            status.Location = new Point(28, 420); status.Size = new Size(340, 20); status.ForeColor = Cor.Apagado; status.AutoEllipsis = true; status.UseMnemonic = false;
            Controls.Add(status);
            detalhe.Location = new Point(372, 420); detalhe.Size = new Size(220, 20); detalhe.ForeColor = Cor.Apagado; detalhe.TextAlign = ContentAlignment.TopRight;
            Controls.Add(detalhe);

            // ---- rodapé ----
            abrir.Location = new Point(22, 462); abrir.Size = new Size(110, 26); abrir.Fundo = Cor.Fundo; abrir.Frente = Cor.Apagado; abrir.Font = new Font("Segoe UI", 9f);
            abrir.Click += (s, e) => AbrirPasta();
            atualizar.Location = new Point(136, 462); atualizar.Size = new Size(130, 26); atualizar.Fundo = Cor.Fundo; atualizar.Frente = Cor.Apagado; atualizar.Font = new Font("Segoe UI", 9f);
            atualizar.Click += async (s, e) => await AtualizarMotor();
            Controls.Add(abrir); Controls.Add(atualizar);

            DefinirPasta(LerPasta());
            Escolher(0);
            Pronto("Cole um link e clique em Baixar.");

            AcceptButton = null;
            link.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; if (!baixando) await Baixar(); } };
            HandleCreated += (s, e) => { try { int sim = 1; DwmSetWindowAttribute(Handle, 20, ref sim, 4); } catch { } }; // barra de título escura
            Shown += (s, e) =>
            {
                try { var c = (Clipboard.GetText() ?? "").Trim(); if (c.StartsWith("http")) link.Text = c; } catch { }
                link.Focus(); link.SelectionStart = link.Text.Length;
                _ = Task.Run(() => AquecerMotor());
            };
            FormClosing += (s, e) => { if (baixando) { cancelado = true; Matar(); } };
        }

        // ---------- tela ----------
        Label Rotulo(string t, int x, int y, float tam, Color cor, FontStyle st = FontStyle.Regular) =>
            new Label { Text = t, Location = new Point(x, y), AutoSize = true, ForeColor = cor, Font = new Font("Segoe UI", tam, st), BackColor = Color.Transparent };

        void Escolher(int n) { formato = n; for (int i = 0; i < formatos.Length; i++) { formatos[i].Selecionado = i == n; formatos[i].Invalidate(); } }

        string LerPasta()
        {
            try { if (File.Exists(Config)) { var p = File.ReadAllText(Config).Trim(); if (p != "") return p; } } catch { }
            var videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            var antiga = Path.Combine(videos, "DLB Baixador"); // quem já usava continua salvando no mesmo lugar
            return Directory.Exists(antiga) ? antiga : Path.Combine(videos, "Lumen Baixador");
        }
        void DefinirPasta(string p) { pasta = p; pastaTxt.Text = "📁  " + p; }

        void Pronto(string t) { titulo.Text = ""; Status(t); detalhe.Text = ""; }
        void Status(string t, Color? cor = null) { status.Text = t; status.ForeColor = cor ?? Cor.Apagado; }

        void ModoBaixando(bool sim)
        {
            baixando = sim;
            baixar.Text = sim ? "Cancelar" : "Baixar";
            baixar.Fundo = sim ? Cor.Cartao2 : Cor.Branco; baixar.Frente = sim ? Cor.Vermelho : Color.Black;
            baixar.Contorno = sim ? Cor.Vermelho : Color.Empty; baixar.Invalidate();
            foreach (var b in formatos) b.Enabled = !sim;
            colar.Enabled = trocarPasta.Enabled = atualizar.Enabled = !sim; link.ReadOnly = sim;
            barra.Cheio = Cor.Azul;
            if (sim) { barra.Visible = true; barra.Valor = -1; }
        }

        void AbrirPasta()
        {
            try
            {
                Directory.CreateDirectory(pasta);
                if (ultimoArquivo != null && File.Exists(ultimoArquivo)) Process.Start("explorer.exe", $"/select,\"{ultimoArquivo}\"");
                else Process.Start("explorer.exe", $"\"{pasta}\"");
            }
            catch (Exception ex) { Status("Não consegui abrir a pasta: " + ex.Message, Cor.Vermelho); }
        }

        // ---------- motor (yt-dlp + ffmpeg + Deno) ----------
        /// <summary>Roda o motor uma vez em segundo plano ao abrir, para o Windows (e o antivírus) já deixarem ele "quente".</summary>
        void AquecerMotor()
        {
            try
            {
                if (!File.Exists(Ytdlp)) return;
                using (var p = Process.Start(new ProcessStartInfo(Ytdlp, "--version") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
                    p.WaitForExit(15000);
            }
            catch { }
        }

        async Task AtualizarMotor()
        {
            ModoBaixando(true); baixar.Enabled = false;
            try { await Preparar(true); barra.Visible = false; Pronto("Motor atualizado."); Status("Motor atualizado. ✓", Cor.Verde); }
            catch (Exception ex) { barra.Visible = false; Status("Não consegui atualizar: " + ex.Message, Cor.Vermelho); }
            finally { baixar.Enabled = true; ModoBaixando(false); }
        }

        /// <summary>Deixa pronto o que o download precisa (só na 1ª vez ou ao "Atualizar motor"):
        /// yt-dlp (o motor), ffmpeg (junta vídeo + áudio — o YouTube manda separado) e Deno (o YouTube exige para liberar os formatos).</summary>
        async Task Preparar(bool forcar)
        {
            Directory.CreateDirectory(Bin);
            if (forcar || !File.Exists(Ytdlp))
            {
                await BaixarDoZip("https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp_win.zip", null, YtdlpPasta, "o motor de download");
                try { File.Delete(Path.Combine(Bin, "yt-dlp.exe")); } catch { } // versão antiga (.exe único)
            }
            if (Achar("ffmpeg.exe") == null)
                await BaixarDoZip("https://github.com/yt-dlp/FFmpeg-Builds/releases/latest/download/ffmpeg-master-latest-win64-gpl.zip",
                    new[] { "ffmpeg.exe", "ffprobe.exe" }, Bin, "o ffmpeg (junta vídeo e áudio, ~140 MB)");
            if (forcar || Achar("deno.exe") == null)
                await BaixarDoZip("https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip",
                    new[] { "deno.exe" }, Bin, "o Deno (exigido pelo YouTube, ~45 MB)");
        }

        async Task BaixarArquivo(string url, string destino, string nome)
        {
            var tmp = destino + ".baixando";
            titulo.Text = "Preparando o programa (só na primeira vez)";
            using (var h = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
            {
                h.DefaultRequestHeaders.UserAgent.ParseAdd("Lumen-Baixador");
                using (var r = await h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    r.EnsureSuccessStatusCode();
                    var total = r.Content.Headers.ContentLength ?? 0;
                    using (var de = await r.Content.ReadAsStreamAsync())
                    using (var para = File.Create(tmp))
                    {
                        var buf = new byte[81920]; long lido = 0; int n, ultimo = -2;
                        while ((n = await de.ReadAsync(buf, 0, buf.Length)) > 0)
                        {
                            if (cancelado) throw new OperationCanceledException();
                            await para.WriteAsync(buf, 0, n); lido += n;
                            int pc = total > 0 ? (int)(lido * 100 / total) : -1;
                            if (pc != ultimo)
                            {
                                ultimo = pc; barra.Valor = pc >= 0 ? pc / 100.0 : -1;
                                Status("Baixando " + nome + "…");
                                detalhe.Text = $"{lido / 1048576.0:0.0} MB" + (total > 0 ? $" de {total / 1048576.0:0} MB" : "");
                            }
                        }
                    }
                }
            }
            if (File.Exists(destino)) File.Delete(destino);
            File.Move(tmp, destino);
        }

        /// <summary>Baixa um .zip; com "arquivos" extrai só eles para "pasta", sem "arquivos" extrai tudo (achatando a pasta de cima).</summary>
        async Task BaixarDoZip(string url, string[] arquivos, string destino, string nome)
        {
            var zip = Path.Combine(Bin, "temp.zip");
            try
            {
                await BaixarArquivo(url, zip, nome);
                Status("Instalando " + nome.Split('(')[0].Trim() + "…"); barra.Valor = -1; detalhe.Text = "";
                await Task.Run(() =>
                {
                    using (var z = System.IO.Compression.ZipFile.OpenRead(zip))
                    {
                        if (arquivos == null)
                        {
                            var novo = destino + ".novo";
                            if (Directory.Exists(novo)) Directory.Delete(novo, true);
                            System.IO.Compression.ZipFileExtensions.ExtractToDirectory(z, novo);
                            var exe = Directory.GetFiles(novo, "yt-dlp.exe", SearchOption.AllDirectories).First();
                            if (Directory.Exists(destino)) Directory.Delete(destino, true);
                            Directory.Move(Path.GetDirectoryName(exe), destino);
                            if (Directory.Exists(novo)) Directory.Delete(novo, true);
                        }
                        else
                            foreach (var e in z.Entries)
                                if (arquivos.Contains(e.Name, StringComparer.OrdinalIgnoreCase))
                                    System.IO.Compression.ZipFileExtensions.ExtractToFile(e, Path.Combine(destino, e.Name), true);
                    }
                });
            }
            finally { try { File.Delete(zip); File.Delete(zip + ".baixando"); } catch { } }
        }

        /// <summary>Procura uma ferramenta (ffmpeg, deno) na nossa pasta, na do plugin do Premiere ou no PATH.</summary>
        static string Achar(string exe)
        {
            foreach (var d in new[] { Bin, BinPremiere })
                try
                {
                    if (!Directory.Exists(d)) continue;
                    var direto = Path.Combine(d, exe); if (File.Exists(direto)) return direto;
                    var achou = Directory.GetFiles(d, exe, SearchOption.AllDirectories).FirstOrDefault();
                    if (achou != null) return achou;
                }
                catch { }
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                try { var c = Path.Combine(d.Trim(), exe); if (File.Exists(c)) return c; } catch { }
            return null;
        }

        static string Aspas(string s) => "\"" + s.Replace("\"", "\\\"") + "\"";

        // ---------- download ----------
        async Task Baixar()
        {
            var url = link.Text.Trim();
            if (!url.StartsWith("http")) { Status("Cole um link que comece com http.", Cor.Vermelho); link.Focus(); return; }
            cancelado = false; ultimoErro = null; ultimoArquivo = null; inicio = DateTime.Now;
            ModoBaixando(true);
            titulo.Text = ""; Status("Analisando o link…"); detalhe.Text = "";
            try
            {
                Directory.CreateDirectory(pasta);
                try { File.WriteAllText(Config, pasta); } catch { }
                await Preparar(false);
                if (cancelado) throw new OperationCanceledException();
                titulo.Text = ""; Status("Analisando o link…"); detalhe.Text = ""; barra.Valor = -1;

                var ffmpeg = Achar("ffmpeg.exe");
                var deno = Achar("deno.exe");
                bool ff = ffmpeg != null;
                string sel;
                switch (formato)
                {
                    case 1: sel = "bv*[height<=1080][ext=mp4]+ba[ext=m4a]/bv*[height<=1080]+ba/b[height<=1080]/b"; break;
                    case 2: sel = "bv*[height<=720][ext=mp4]+ba[ext=m4a]/bv*[height<=720]+ba/b[height<=720]/b"; break;
                    case 3: sel = "ba[ext=m4a]/ba/b"; break;
                    default: sel = "bv*[ext=mp4]+ba[ext=m4a]/bv*+ba/b"; break;
                }
                var a = new StringBuilder("--newline --no-playlist --no-mtime --encoding utf-8 --progress --no-warnings ");
                a.Append("-N 4 "); // baixa 4 pedaços ao mesmo tempo quando o site permite
                a.Append("--progress-template ").Append(Aspas("download:PROG|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s|%(progress._total_bytes_str)s|%(progress._total_bytes_estimate_str)s")).Append(' ');
                a.Append("--print ").Append(Aspas("video:TITULO|%(title)s")).Append(' ');
                a.Append("--print after_move:filepath ");
                a.Append("-f ").Append(Aspas(sel)).Append(' ');
                a.Append("-o ").Append(Aspas(Path.Combine(pasta, "%(title).150B.%(ext)s"))).Append(' ');
                if (ff) a.Append("--ffmpeg-location ").Append(Aspas(Path.GetDirectoryName(ffmpeg))).Append(' ');
                if (formato < 3) a.Append("--merge-output-format mp4 ");
                if (ff && formato == 3) a.Append("-x --audio-format mp3 --audio-quality 0 ");
                a.Append("-- ").Append(Aspas(url));

                var psi = new ProcessStartInfo(Ytdlp, a.ToString())
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                };
                if (deno != null) psi.EnvironmentVariables["PATH"] = Path.GetDirectoryName(deno) + ";" + psi.EnvironmentVariables["PATH"];

                proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                var fim = new TaskCompletionSource<int>();
                proc.OutputDataReceived += (s, e) => { if (e.Data != null) try { BeginInvoke((Action)(() => Linha(e.Data))); } catch { } };
                proc.ErrorDataReceived += (s, e) => { if (e.Data != null && e.Data.StartsWith("ERROR")) ultimoErro = e.Data; };
                proc.Exited += (s, e) => fim.TrySetResult(proc.ExitCode);
                proc.Start(); proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
                var cod = await fim.Task;
                await Task.Delay(150); // deixa chegar as últimas linhas

                if (cancelado) throw new OperationCanceledException();
                if (cod == 0)
                {
                    barra.Valor = 1; barra.Cheio = Cor.Verde;
                    if (ultimoArquivo != null) titulo.Text = Path.GetFileName(ultimoArquivo);
                    var tam = ultimoArquivo != null && File.Exists(ultimoArquivo) ? $"{new FileInfo(ultimoArquivo).Length / 1048576.0:0.0} MB" : "";
                    Status("Pronto! ✓  Clique em \"Abrir pasta\" para ver.", Cor.Verde); detalhe.Text = tam;
                    link.Text = "";
                }
                else { barra.Visible = false; Status(Traduzir(ultimoErro), Cor.Vermelho); detalhe.Text = ""; }
            }
            catch (OperationCanceledException)
            {
                barra.Visible = false; titulo.Text = ""; detalhe.Text = "";
                Status("Download cancelado.", Cor.Laranja);
                await Task.Run(() => LimparRestos());
            }
            catch (Exception ex) { barra.Visible = false; Status("Erro: " + ex.Message, Cor.Vermelho); }
            finally { proc = null; ModoBaixando(false); link.Focus(); }
        }

        void Cancelar()
        {
            if (!baixando || cancelado) return;
            cancelado = true;
            Status("Cancelando…", Cor.Laranja);
            baixar.Enabled = false;
            Task.Run(() => Matar()).ContinueWith(_ => BeginInvoke((Action)(() => baixar.Enabled = true)));
        }

        /// <summary>Fecha o yt-dlp e tudo que ele abriu (ffmpeg, Deno).</summary>
        void Matar()
        {
            try
            {
                var p = proc;
                if (p == null || p.HasExited) return;
                using (var k = Process.Start(new ProcessStartInfo("taskkill", $"/PID {p.Id} /T /F") { UseShellExecute = false, CreateNoWindow = true }))
                    k.WaitForExit(5000);
            }
            catch { }
        }

        /// <summary>Apaga os pedaços que ficaram do download cancelado (.part, .ytdl, .fNNN.*, .temp.*).</summary>
        void LimparRestos()
        {
            System.Threading.Thread.Sleep(500);
            try
            {
                foreach (var f in Directory.GetFiles(pasta))
                {
                    var fi = new FileInfo(f);
                    if (fi.LastWriteTime < inicio.AddSeconds(-5)) continue;
                    var n = fi.Name;
                    if (n.EndsWith(".part") || n.EndsWith(".ytdl") || n.Contains(".part-Frag") || Regex.IsMatch(n, @"\.f\d+\.\w+$") || n.Contains(".temp."))
                        try { fi.Delete(); } catch { }
                }
            }
            catch { }
        }

        void Linha(string l)
        {
            if (cancelado) return;
            if (l.StartsWith("PROG|"))
            {
                var p = l.Split('|');
                var pcTxt = p[1].Trim().TrimEnd('%');
                if (double.TryParse(pcTxt, NumberStyles.Float, CultureInfo.InvariantCulture, out var pc)) barra.Valor = pc / 100.0;
                var total = Limpo(p.Length > 4 ? p[4] : null) ?? Limpo(p.Length > 5 ? p[5] : null);
                Status($"Baixando… {pcTxt}%" + (total != null ? "  de " + total.Replace("MiB", "MB").Replace("GiB", "GB").Replace("KiB", "KB") : ""));
                var vel = Limpo(p[2]); var eta = Limpo(p.Length > 3 ? p[3] : null);
                detalhe.Text = (vel != null ? vel.Replace("MiB", "MB").Replace("KiB", "KB") : "") + (eta != null ? "  ·  falta " + eta : "");
            }
            else if (l.StartsWith("TITULO|")) { titulo.Text = l.Substring(7); Status("Começando o download…"); }
            else if (l.StartsWith("[Merger]") || l.StartsWith("[ExtractAudio]") || l.StartsWith("[VideoConvertor]") || l.StartsWith("[FixupM3u8]"))
            { Status("Juntando vídeo e áudio…"); barra.Valor = -1; detalhe.Text = ""; }
            else if (!l.StartsWith("[") && File.Exists(l.Trim())) ultimoArquivo = l.Trim();
        }

        static string Limpo(string s)
        {
            if (s == null) return null; s = s.Trim();
            return s == "" || s == "NA" || s.StartsWith("Unknown") || s == "N/A" ? null : s;
        }

        static string Traduzir(string erro)
        {
            if (string.IsNullOrEmpty(erro)) return "Não deu certo. Clique em \"Atualizar motor\" e tente de novo.";
            var e = erro.ToLowerInvariant();
            if (e.Contains("private")) return "Esse vídeo é privado.";
            if (e.Contains("sign in") || e.Contains("login")) return "Esse vídeo pede login (idade ou conteúdo restrito).";
            if (e.Contains("unsupported url")) return "Esse site ou link não é aceito.";
            if (e.Contains("unavailable")) return "Esse vídeo não está disponível.";
            if (e.Contains("network") || e.Contains("timed out") || e.Contains("getaddrinfo")) return "Sem internet ou a conexão caiu.";
            return "Não deu certo. Clique em \"Atualizar motor\" e tente de novo. (" + (erro.Length > 100 ? erro.Substring(0, 100) + "…" : erro) + ")";
        }
    }
}
