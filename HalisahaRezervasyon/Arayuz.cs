using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace HalisahaRezervasyon
{
    internal static class Arayuz
    {
        public static readonly Color Zemin = Color.FromArgb(241, 246, 245);
        public static readonly Color Panel = Color.White;
        public static readonly Color Kenar = Color.FromArgb(213, 228, 233);
        public static readonly Color Koyu = Color.FromArgb(18, 40, 55);
        public static readonly Color Soluk = Color.FromArgb(65, 92, 105);
        public static readonly Color Mavi = Color.FromArgb(0, 111, 87);
        public static readonly Color AcikMavi = Color.FromArgb(212, 245, 233);
        public static readonly Color Mercan = Color.FromArgb(175, 46, 74);
        public static readonly Color AcikMetin = Color.FromArgb(211, 231, 240);
        public static readonly Color Lime = Color.FromArgb(89, 237, 186);
        public static readonly Color Gece = Color.FromArgb(13, 32, 49);
        public static readonly Color MusaitZemin = Color.FromArgb(218, 249, 235);
        public static readonly Color MusaitMetin = Color.FromArgb(0, 99, 74);
        public static readonly Color DoluZemin = Color.FromArgb(250, 234, 239);
        public static readonly Color DoluMetin = Color.FromArgb(126, 62, 83);
        public static readonly Color CiroKarti = Color.FromArgb(236, 248, 216);
        public static readonly Color SahaKarti = Color.FromArgb(234, 238, 254);
        public static readonly Color SaatKarti = Color.FromArgb(252, 234, 243);
        public static readonly Font Simge = new Font("Segoe MDL2 Assets", 12F);
        public static readonly Font Kucuk = new Font("Segoe UI Semibold", 9F);
        public static readonly Font Govde = new Font("Segoe UI", 10F);
        public static readonly Font Vurgu = new Font("Segoe UI Semibold", 10F);
        public static readonly Font Bolum = new Font("Segoe UI Semibold", 14F);
        public static readonly Font Baslik = new Font("Segoe UI Semibold", 22F);
        public static readonly Font Buyuk = new Font("Segoe UI Semibold", 29F);

        public static LabelControl Etiket(string metin, Font font = null, Color? renk = null)
        {
            var etiket = new LabelControl
            {
                Text = metin,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = false,
                Margin = Padding.Empty
            };
            etiket.Appearance.Font = font ?? Govde;
            EtiketRengi(etiket, renk ?? Soluk);
            etiket.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            return etiket;
        }

        public static void EtiketRengi(LabelControl etiket, Color renk)
            => Tema.Bagla(etiket, nameof(EtiketRengi), () => etiket.Appearance.ForeColor = Tema.Yazi(renk));

        public static void DugmeBicimle(SimpleButton dugme, Color arka, Color on)
        {
            Tema.Bagla(dugme, nameof(DugmeBicimle), () =>
            {
                var arkaPlan = Tema.Yuzey(arka);
                var yazi = Tema.DugmeYazisi(arka, on);
                HamRenkAyarla(dugme.Appearance, arkaPlan, yazi);
                HamRenkAyarla(dugme.AppearanceHovered, ControlPaint.Light(arkaPlan, 0.07f), yazi);
                HamRenkAyarla(dugme.AppearancePressed, ControlPaint.Dark(arkaPlan, 0.08f), yazi);
            });
            dugme.Appearance.Font = Vurgu;
            dugme.Appearance.Options.UseFont = true;
            dugme.AllowFocus = true;
        }

        internal static void RenkAyarla(AppearanceObject gorunum, Color arka, Color on)
            => HamRenkAyarla(gorunum, Tema.Yuzey(arka), Tema.DugmeYazisi(arka, on));

        private static void HamRenkAyarla(AppearanceObject gorunum, Color arka, Color on)
        {
            gorunum.BackColor = arka;
            gorunum.ForeColor = on;
            gorunum.Options.UseBackColor = true;
            gorunum.Options.UseForeColor = true;
        }

        public static TableLayoutPanel Duzen(int sutun, int satir)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = sutun, RowCount = satir,
                Margin = Padding.Empty, BackColor = Color.Transparent
            };

            if (satir == 1) EsnekSatir(panel);
            if (sutun == 1) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return panel;
        }

        public static Kart KartOlustur(Control icerik, Padding bosluk, Color? renk = null)
        {
            var kart = new Kart(renk ?? Panel) { Dock = DockStyle.Fill, Padding = bosluk, Margin = Padding.Empty };
            icerik.Dock = DockStyle.Fill;
            if (icerik is TableLayoutPanel) Tema.ArkaPlan(icerik, renk ?? Panel);
            kart.Controls.Add(icerik);
            return kart;
        }

        public static Control Alan(Control kontrol)
        {
            if (!(kontrol is TextEdit alan)) return kontrol;
            alan.Properties.AutoHeight = false;
            alan.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            var cerceve = KartOlustur(alan, alan is MemoEdit ? new Padding(12, 10, 12, 10) : new Padding(9, 2, 7, 2));
            cerceve.Margin = alan.Margin;
            cerceve.AlanMi = true;
            alan.Margin = Padding.Empty;
            Tema.Bagla(alan, "zemin", () =>
            {
                RenkAyarla(alan.Properties.Appearance, Panel, Koyu);
                RenkAyarla(alan.Properties.AppearanceFocused, Panel, Koyu);
                RenkAyarla(alan.Properties.AppearanceReadOnly, Panel, Soluk);
            });
            alan.Enter += (s, e) => { cerceve.Vurgulu = true; cerceve.Invalidate(); };
            alan.Leave += (s, e) => { cerceve.Vurgulu = false; cerceve.Invalidate(); };
            cerceve.Click += (s, e) => alan.Focus();
            return cerceve;
        }

        public static void SabitSatir(TableLayoutPanel panel, int yukseklik)
            => panel.RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));

        public static void EsnekSatir(TableLayoutPanel panel, int oran = 100)
            => panel.RowStyles.Add(new RowStyle(SizeType.Percent, oran));
    }

    internal sealed class Kart : System.Windows.Forms.Panel
    {
        private readonly Color renk;
        internal bool AlanMi { get; set; }
        internal bool Vurgulu { get; set; }

        public Kart(Color renk)
        {
            this.renk = renk;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Tema.Bagla(this, nameof(Kart), Invalidate);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var sinir = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            var cap = System.Math.Min((AlanMi ? 20 : 34) * DeviceDpi / 96, System.Math.Min(sinir.Width, sinir.Height));
            if (cap <= 0)
                return;

            var onceki = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var yol = new GraphicsPath())
            using (var firca = new SolidBrush(Tema.Yuzey(renk)))
            using (var kalem = new Pen(Vurgulu ? (Tema.GeceModu ? Color.MediumAquamarine : Color.SeaGreen) : Tema.Yuzey(renk == Arayuz.Panel ? Arayuz.Kenar : renk), Vurgulu ? 2f : 1f))
            {
                yol.AddArc(sinir.Left, sinir.Top, cap, cap, 180, 90);
                yol.AddArc(sinir.Right - cap, sinir.Top, cap, cap, 270, 90);
                yol.AddArc(sinir.Right - cap, sinir.Bottom - cap, cap, cap, 0, 90);
                yol.AddArc(sinir.Left, sinir.Bottom - cap, cap, cap, 90, 90);
                yol.CloseFigure();
                e.Graphics.FillPath(firca, yol);
                e.Graphics.DrawPath(kalem, yol);
            }
            e.Graphics.SmoothingMode = onceki;
            base.OnPaint(e);
        }
    }
}
