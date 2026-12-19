using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HalisahaRezervasyon
{
    internal sealed class GirisSahaGorseli : Control
    {
        private readonly Bitmap resim;

        public GirisSahaGorseli()
        {
            DoubleBuffered = ResizeRedraw = true;
            Tema.ArkaPlan(this, Arayuz.Panel);
            AccessibleName = "Gün batımında İstanbul Boğazı'na bakan halı saha";
            using (var kaynak = typeof(GirisSahaGorseli).Assembly.GetManifestResourceStream("Istanbul.png"))
            using (var foto = Image.FromStream(kaynak))
                resim = new Bitmap(foto);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 48 || Height < 48) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float oran = Math.Max(Width / (float)resim.Width, Height / (float)resim.Height);
            float w = oran * resim.Width, h = oran * resim.Height;
            using (var yol = GirisDugmesi.Yuvarlat(Width, Height, 44))
            using (var firca = new TextureBrush(resim, WrapMode.Clamp))
            {
                firca.TranslateTransform((Width - w) / 2, (Height - h) / 2);
                firca.ScaleTransform(oran, oran);
                g.FillPath(firca, yol);
            }
            using (var font = new Font("Segoe UI", Width * .086f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var nane = new SolidBrush(Color.FromArgb(97, 245, 194)))
            {
                g.DrawString("Saha senin.", font, Brushes.White, Width * .075f, Height * .055f);
                g.DrawString("Saatini seç.", font, nane, Width * .075f, Height * .137f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) resim?.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class GirisDugmesi : Button
    {
        private readonly int stil;
        private bool uzerinde;

        public GirisDugmesi(string metin, int stil = 0)
        {
            this.stil = stil;
            Text = metin;
            Dock = DockStyle.Fill;
            Font = Arayuz.Vurgu;
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 4, 0, 4);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            Tema.ArkaPlan(this, Arayuz.Panel);
        }

        internal static GraphicsPath Yuvarlat(int w, int h, int d)
        {
            var yol = new GraphicsPath();
            yol.AddArc(1, 1, d, d, 180, 90);
            yol.AddArc(w - d - 2, 1, d, d, 270, 90);
            yol.AddArc(w - d - 2, h - d - 2, d, d, 0, 90);
            yol.AddArc(1, h - d - 2, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; base.OnMouseLeave(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Yuvarlak sınırın dışındaki pikselleri de her çizimde yenile.
            e.Graphics.Clear(BackColor);
            if (Height < 6 || Width < Height) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var vurgu = Tema.GeceModu ? Color.FromArgb(89, 237, 186) : Color.FromArgb(0, 111, 87);
            var dolgu = stil == 1 ? vurgu : Tema.Yuzey(Arayuz.Panel);
            var yazi = stil == 1 ? (Tema.GeceModu ? Arayuz.Gece : Color.White) :
                stil == 2 ? vurgu : Tema.Yazi(Arayuz.Soluk);
            if (uzerinde && Enabled)
                dolgu = stil == 1 ? ControlPaint.Dark(dolgu, .1f) : Tema.Yuzey(Arayuz.Zemin);
            using (var yol = Yuvarlat(Width, Height, Height - 4))
            using (var firca = new SolidBrush(dolgu))
            using (var kalem = new Pen(Focused ? vurgu : Tema.Yuzey(Arayuz.Kenar), 1.4f))
            {
                g.FillPath(firca, yol);
                if (stil == 2 || (Focused && stil != 1)) g.DrawPath(kalem, yol);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? yazi : Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
