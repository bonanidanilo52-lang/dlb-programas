using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CentralDlb
{
    /// <summary>Visual Lumen (o mesmo do Lumen Import): fundo quase preto, cartões com borda fina,
    /// tudo em preto e branco; o que está selecionado ou é a ação principal fica branco.</summary>
    static class Tema
    {
        public static readonly Color Fundo = Color.FromArgb(0x0C, 0x0D, 0x0F);
        public static readonly Color Cartao = Color.FromArgb(0x15, 0x16, 0x19);
        public static readonly Color Cartao2 = Color.FromArgb(0x1D, 0x1E, 0x22);
        public static readonly Color Borda = Color.FromArgb(0x27, 0x28, 0x2C);
        public static readonly Color Borda2 = Color.FromArgb(0x3A, 0x3B, 0x40);
        public static readonly Color Texto = Color.FromArgb(0xF2, 0xF2, 0xF3);
        public static readonly Color Apagado = Color.FromArgb(0x8B, 0x8D, 0x93);
        public static readonly Color Fraco = Color.FromArgb(0x5A, 0x5C, 0x62);
        public static readonly Color Branco = Color.White;
        // cores de estado (só para avisos: ok / atenção / erro)
        public static readonly Color Verde = Color.FromArgb(0x9F, 0xE0, 0xB5);
        public static readonly Color Laranja = Color.FromArgb(0xF0, 0xC6, 0x74);
        public static readonly Color Vermelho = Color.FromArgb(0xF0, 0x8C, 0x8C);
        // nomes antigos, mantidos para o resto do código
        public static readonly Color Azul = Branco;
        public static readonly Color Creme = Texto;

        public static float Escala = 1f;
        public static int D(float px) => (int)Math.Round(px * Escala);

        static Icon icone;
        public static Icon Icone
        {
            get
            {
                if (icone == null)
                    using (var s = typeof(Tema).Assembly.GetManifestResourceStream("icone.ico")) icone = new Icon(s);
                return icone;
            }
        }

        public static Font Fonte(float pt, FontStyle st = FontStyle.Regular) => new Font("Segoe UI", pt, st);
        public static Font Fina(float pt) => new Font("Segoe UI Light", pt, FontStyle.Regular);

        public static Label Rotulo(string t, float pt = 10, Color? cor = null, FontStyle st = FontStyle.Regular) => new Label
        {
            Text = t, AutoSize = true, Font = Fonte(pt, st), ForeColor = cor ?? Texto, BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, D(4)), UseMnemonic = false,
        };

        /// <summary>Título pequeno em maiúsculas, como os do Lumen Import ("PROGRAMAS", "ONDE GUARDAR").</summary>
        public static Label Secao(string t) => Rotulo(t.ToUpperInvariant(), 8.5f, Apagado, FontStyle.Bold);

        public static Button Botao(string t, bool principal = false, Color? cor = null)
        {
            var b = new BotaoLumen
            {
                Text = t, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = cor ?? (principal ? Branco : Cartao2),
                ForeColor = principal ? Color.Black : Texto,
                Contorno = principal ? Color.Empty : Borda2,
                Font = Fonte(10, principal ? FontStyle.Bold : FontStyle.Regular), Cursor = Cursors.Hand,
                Padding = new Padding(D(14), D(6), D(14), D(6)), Margin = new Padding(0, 0, D(8), D(6)),
            };
            return b;
        }

        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            var p = new GraphicsPath(); var d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        public static Color Clarear(Color c, int q) =>
            Color.FromArgb(c.A, Math.Max(0, Math.Min(255, c.R + q)), Math.Max(0, Math.Min(255, c.G + q)), Math.Max(0, Math.Min(255, c.B + q)));

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        /// <summary>Barra de título escura no Windows 10/11.</summary>
        public static void TituloEscuro(Form f)
        {
            try { int sim = 1; DwmSetWindowAttribute(f.Handle, 20, ref sim, 4); } catch { }
        }
    }

    /// <summary>Botão arredondado desenhado à mão (cinza com borda fina, ou branco quando é o principal).</summary>
    class BotaoLumen : Button
    {
        public Color Contorno = Color.Empty;
        bool sobre, apertado;

        public BotaoLumen()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; UseVisualStyleBackColor = false;
            MouseEnter += (s, e) => { sobre = true; Invalidate(); };
            MouseLeave += (s, e) => { sobre = apertado = false; Invalidate(); };
            MouseDown += (s, e) => { apertado = true; Invalidate(); };
            MouseUp += (s, e) => { apertado = false; Invalidate(); };
            EnabledChanged += (s, e) => { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Tema.Fundo);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var f = BackColor;
            var claro = f.GetBrightness() > 0.6f;
            if (Enabled) f = apertado ? Tema.Clarear(f, claro ? -30 : -6) : sobre ? Tema.Clarear(f, claro ? -18 : 14) : f;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Tema.Arredondado(r, Tema.D(10)))
            {
                using (var b = new SolidBrush(Enabled ? f : Color.FromArgb(110, f))) g.FillPath(b, p);
                var borda = sobre && Enabled && !claro ? Tema.Clarear(Contorno.IsEmpty ? Tema.Borda2 : Contorno, 30) : Contorno;
                if (!borda.IsEmpty) using (var pen = new Pen(borda)) g.DrawPath(pen, p);
            }
            var cor = Enabled ? ForeColor : Tema.Fraco;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, cor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Barra de progresso fina e arredondada. Valor &lt; 0 = animação "procurando".</summary>
    class BarraLumen : Control
    {
        double valor; int fase; readonly Timer anim = new Timer { Interval = 30 };
        public BarraLumen()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            anim.Tick += (s, e) => { fase = (fase + 2) % 200; Invalidate(); };
        }
        public double Valor { get => valor; set { valor = value; anim.Enabled = value < 0 && Visible; Invalidate(); } }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); anim.Enabled = valor < 0 && Visible; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent?.BackColor ?? Tema.Fundo);
            float h = Math.Max(3, Tema.D(4)), y = (Height - h) / 2f;
            var r = new RectangleF(0, y, Width - 1, h);
            using (var p = Tema.Arredondado(r, h / 2)) using (var b = new SolidBrush(Tema.Borda)) g.FillPath(b, p);
            RectangleF c;
            if (valor < 0) { float w = Width * 0.3f; c = new RectangleF((Width + w) * fase / 200f - w, y, w, h); }
            else c = new RectangleF(0, y, (float)((Width - 1) * Math.Min(1, valor)), h);
            if (c.Width < 1) return;
            g.SetClip(r);
            using (var p = Tema.Arredondado(c, h / 2)) using (var b = new SolidBrush(Tema.Branco)) g.FillPath(b, p);
        }
    }

    /// <summary>Faixa de números grandes e finos (como "29 FOTOS NO CARTÃO" do Lumen Import).</summary>
    class Numeros : Control
    {
        public (string numero, string rotulo)[] Itens = new (string, string)[0];
        public Numeros()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent?.BackColor ?? Tema.Fundo); g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Tema.Arredondado(r, Tema.D(16)))
            {
                using (var b = new SolidBrush(Tema.Cartao)) g.FillPath(b, p);
                using (var pen = new Pen(Tema.Borda)) g.DrawPath(pen, p);
            }
            if (Itens.Length == 0) return;
            float w = Width / (float)Itens.Length;
            using (var fN = Tema.Fina(26)) using (var fR = Tema.Fonte(7.5f, FontStyle.Bold)) using (var linha = new Pen(Tema.Borda))
                for (int i = 0; i < Itens.Length; i++)
                {
                    var x = (int)(i * w);
                    if (i > 0) g.DrawLine(linha, x, Tema.D(16), x, Height - Tema.D(16));
                    var area = new Rectangle(x, Tema.D(10), (int)w, Height - Tema.D(38));
                    TextRenderer.DrawText(g, Itens[i].numero, fN, area, Tema.Texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    var ar2 = new Rectangle(x, Height - Tema.D(32), (int)w, Tema.D(18));
                    TextRenderer.DrawText(g, Espacar(Itens[i].rotulo.ToUpperInvariant()), fR, ar2, Tema.Apagado, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
        }
        // o WinForms não tem espaçamento entre letras: um espaço fino entre elas imita o "letter-spacing"
        static string Espacar(string s) => string.Join(" ", s.ToCharArray());
    }

    /// <summary>Cartão de cantos arredondados, com borda fina, que cresce conforme o conteúdo.</summary>
    class Cartao : Panel
    {
        public readonly FlowLayoutPanel Corpo;
        public Color? Faixa;  // risquinho à esquerda (só quando pede atenção)

        public Cartao()
        {
            DoubleBuffered = true; BackColor = Tema.Fundo;
            Padding = new Padding(Tema.D(20), Tema.D(16), Tema.D(20), Tema.D(12));
            Margin = new Padding(0, 0, 0, Tema.D(12));
            Corpo = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, WrapContents = false,
                BackColor = Tema.Cartao, Dock = DockStyle.Fill, Margin = Padding.Empty,
            };
            Controls.Add(Corpo);
        }

        /// <summary>Acerta a largura (e a altura pelo conteúdo). Rótulos com Tag "quebra" quebram a linha.</summary>
        public void Ajustar(int largura)
        {
            Width = largura;
            var dentro = largura - Padding.Horizontal;
            Quebrar(Corpo, dentro);
            Height = Corpo.GetPreferredSize(new Size(dentro, 0)).Height + Padding.Vertical;
            Invalidate();
        }

        static void Quebrar(Control c, int w)
        {
            foreach (Control f in c.Controls)
            {
                if (f is Label l && (l.Tag as string) == "quebra") l.MaximumSize = new Size(Math.Max(50, w - l.Margin.Horizontal), 0);
                else if (f is FlowLayoutPanel fl && fl.FlowDirection == FlowDirection.LeftToRight) fl.MaximumSize = new Size(w, 0);
                if (f.HasChildren) Quebrar(f, w);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Tema.Arredondado(r, Tema.D(16)))
            {
                using (var b = new SolidBrush(Tema.Cartao)) e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Faixa.HasValue ? Tema.Borda2 : Tema.Borda)) e.Graphics.DrawPath(pen, p);
            }
            if (Faixa.HasValue)
                using (var p = Tema.Arredondado(new RectangleF(Tema.D(7), Tema.D(18), Tema.D(3), Height - Tema.D(36)), Tema.D(2)))
                using (var b = new SolidBrush(Faixa.Value)) e.Graphics.FillPath(b, p);
        }
    }
}
