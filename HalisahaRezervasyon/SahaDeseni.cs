using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HalisahaRezervasyon
{
    internal sealed class SahaDeseni : Control
    {
        public SahaDeseni()
        {
            Dock = DockStyle.Fill;
            DoubleBuffered = ResizeRedraw = true;
            Margin = Padding.Empty;
            Tema.ArkaPlan(this, Arayuz.Gece);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width == 0 || Height == 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Width / 188f, Height / 80f);
            g.TranslateTransform(94, 40);
            g.RotateTransform(-17);
            using (var kalem = new Pen(Color.FromArgb(100, Arayuz.Lime), 1.6f))
            using (var zemin = new SolidBrush(Color.FromArgb(20, Arayuz.Lime)))
            {
                g.FillRectangle(zemin, -75, -46, 150, 92);
                g.DrawRectangle(kalem, -75, -46, 150, 92);
                g.DrawLine(kalem, 0, -46, 0, 46);
                g.DrawEllipse(kalem, -16, -16, 32, 32);
                g.FillEllipse(zemin, -16, -16, 32, 32);
                g.DrawEllipse(kalem, -1, -1, 2, 2);
                for (int i = 0; i < 2; i++)
                {
                    g.DrawRectangle(kalem, 52, -24, 23, 48);
                    g.DrawRectangle(kalem, 67, -12, 8, 24);
                    g.DrawArc(kalem, 43, -12, 24, 24, 105, 150);
                    g.RotateTransform(180);
                }
            }
        }
    }
}
