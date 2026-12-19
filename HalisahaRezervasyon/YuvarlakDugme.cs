using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace HalisahaRezervasyon
{
    // DevExpress tıklama, klavye, iletişim kutusu ve erişilebilirlik davranışını korur.
    internal sealed class YuvarlakDugme : SimpleButton
    {
        private bool uzerinde;
        private bool basili;
        public string AltMetin { get; set; }

        public YuvarlakDugme()
        {
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); uzerinde = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); uzerinde = basili = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); basili = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { basili = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var kapsayici = Parent;
            while (kapsayici != null && kapsayici.BackColor.A == 0)
                kapsayici = kapsayici.Parent;
            g.Clear(kapsayici?.BackColor ?? Tema.Yuzey(Arayuz.Panel));
            if (Width < 7 || Height < 7) return;
            var stil = !Enabled ? AppearanceDisabled : basili ? AppearancePressed : uzerinde ? AppearanceHovered : Appearance;
            var dolgu = stil.BackColor.IsEmpty ? Tema.Yuzey(Arayuz.Zemin) : stil.BackColor;
            var renk = stil.ForeColor.IsEmpty ? Tema.Yazi(Arayuz.Soluk) : stil.ForeColor;
            var cap = Math.Min(Width, Height) - 4;
            if (AltMetin != null) cap = Math.Min(cap, 26 * DeviceDpi / 96);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var yol = GirisDugmesi.Yuvarlat(Width, Height, cap))
            using (var boya = new SolidBrush(dolgu))
            {
                g.FillPath(boya, yol);
                if (Focused && ShowFocusCues)
                    using (var kalem = new Pen(renk, 1.5f)) g.DrawPath(kalem, yol);
            }

            const TextFormatFlags hizala = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            var alan = ClientRectangle;
            alan.Inflate(-4, 0);
            if (AltMetin != null)
            {
                var ust = Height * 56 / 100;
                TextRenderer.DrawText(g, Text, Height >= 52 ? Arayuz.Bolum : Arayuz.Vurgu,
                    new Rectangle(alan.Left, 1, alan.Width, ust), renk, hizala);
                TextRenderer.DrawText(g, AltMetin, Arayuz.Kucuk,
                    new Rectangle(alan.Left, ust - 2, alan.Width, Height - ust), renk, hizala);
                return;
            }
            var simge = ImageOptions.Image;
            if (simge != null)
            {
                var genislik = TextRenderer.MeasureText(Text, Arayuz.Vurgu).Width;
                var sol = Math.Max(4, (Width - genislik - simge.Width - 6) / 2);
                g.DrawImageUnscaled(simge, sol, (Height - simge.Height) / 2);
                alan.X = sol + simge.Width + 6;
                alan.Width = Math.Min(genislik, Width - alan.X);
            }
            TextRenderer.DrawText(g, Text, Arayuz.Vurgu, alan, renk, hizala);
        }
    }
}
