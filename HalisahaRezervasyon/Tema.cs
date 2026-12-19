using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace HalisahaRezervasyon
{
    internal static class Tema
    {
        private static readonly ConditionalWeakTable<Control, Dictionary<string, Action>> Baglar =
            new ConditionalWeakTable<Control, Dictionary<string, Action>>();
        private static event Action Degisti;
        private static string tercihDosyasi;

        public static bool GeceModu { get; private set; }

        public static void Baslat(string dosya)
        {
            tercihDosyasi = dosya;
            try
            {
                GeceModu = File.Exists(dosya) && File.ReadAllText(dosya).Trim() == "gece";
            }
            catch (IOException) { GeceModu = false; }
            catch (UnauthorizedAccessException) { GeceModu = false; }
            DisGorunumuUygula();
        }

        public static SimpleButton Dugme()
        {
            var dugme = new YuvarlakDugme
            {
                Dock = DockStyle.Fill, Margin = new Padding(3),
                ToolTip = "Uygulamanın renk temasını değiştir"
            };
            Arayuz.DugmeBicimle(dugme, Arayuz.AcikMavi, Arayuz.Koyu);
            var gunes = Simge(true);
            var ay = Simge(false);
            dugme.Disposed += (sender, e) => { gunes.Dispose(); ay.Dispose(); };
            dugme.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            Bagla(dugme, nameof(Dugme), () =>
            {
                dugme.Text = GeceModu ? "Gündüz modu" : "Gece modu";
                dugme.AccessibleName = dugme.Text;
                dugme.ImageOptions.Image = GeceModu ? gunes : ay;
            });
            dugme.Click += (sender, e) =>
            {
                Ayarla(!GeceModu);
                try
                {
                    if (tercihDosyasi != null)
                        File.WriteAllText(tercihDosyasi, GeceModu ? "gece" : "gunduz");
                }
                catch (Exception hata) when (hata is IOException || hata is UnauthorizedAccessException)
                {
                    Program.HataGoster(dugme.FindForm(), hata);
                }
            };
            return dugme;
        }

        private static Bitmap Simge(bool gunes)
        {
            var bitmap = new Bitmap(21, 21);
            using (var grafik = Graphics.FromImage(bitmap))
            {
                grafik.SmoothingMode = SmoothingMode.AntiAlias;
                var renk = gunes ? Color.FromArgb(255, 215, 119) : Color.FromArgb(31, 92, 123);
                using (var kalem = new Pen(renk, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (gunes)
                    {
                        grafik.DrawEllipse(kalem, 6, 6, 9, 9);
                        for (var i = 0; i < 8; i++)
                        {
                            var a = i * Math.PI / 4;
                            grafik.DrawLine(kalem, 10.5f + 6.7f * (float)Math.Cos(a), 10.5f + 6.7f * (float)Math.Sin(a),
                                10.5f + 9f * (float)Math.Cos(a), 10.5f + 9f * (float)Math.Sin(a));
                        }
                    }
                    else
                    {
                        using (var yol = new GraphicsPath())
                        using (var boya = new SolidBrush(renk))
                        {
                            yol.AddBezier(12.4f, 2.5f, 5.2f, .6f, 1.2f, 9.8f, 5.6f, 15.3f);
                            yol.AddBezier(5.6f, 15.3f, 9.7f, 20.4f, 17.7f, 17.1f, 18.4f, 12.5f);
                            yol.AddBezier(18.4f, 12.5f, 12.5f, 14.5f, 8.6f, 8.1f, 12.4f, 2.5f);
                            yol.CloseFigure();
                            grafik.FillPath(boya, yol);
                        }
                    }
                }
            }
            return bitmap;
        }

        internal static void Ayarla(bool gece)
        {
            GeceModu = gece;
            DisGorunumuUygula();
            Degisti?.Invoke();
        }

        private static void DisGorunumuUygula()
            => UserLookAndFeel.Default.SetSkinStyle(GeceModu ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);

        internal static void Bagla(Control kontrol, string anahtar, Action uygula)
        {
            var kayitlar = Baglar.GetValue(kontrol, sahip =>
            {
                var degerler = new Dictionary<string, Action>();
                Action yenile = () =>
                {
                    foreach (var stil in degerler.Values)
                        stil();
                };
                Degisti += yenile;
                sahip.Disposed += (sender, e) => Degisti -= yenile;
                return degerler;
            });
            kayitlar[anahtar] = uygula;
            uygula();
        }

        internal static void ArkaPlan(Control kontrol, Color renk)
            => Bagla(kontrol, nameof(ArkaPlan), () => kontrol.BackColor = Yuzey(renk));

        internal static Color Yuzey(Color renk)
        {
            if (!GeceModu)
                return renk;
            if (renk == Arayuz.Zemin) return Color.FromArgb(12, 21, 32);
            if (renk == Arayuz.Panel) return Color.FromArgb(21, 32, 46);
            if (renk == Arayuz.Kenar) return Color.FromArgb(48, 72, 88);
            if (renk == Arayuz.Gece) return Color.FromArgb(16, 42, 57);
            if (renk == Arayuz.AcikMavi) return Color.FromArgb(27, 67, 65);
            if (renk == Arayuz.Mavi) return Color.FromArgb(89, 237, 186);
            if (renk == Arayuz.MusaitZemin) return Color.FromArgb(28, 62, 42);
            if (renk == Arayuz.DoluZemin) return Color.FromArgb(71, 35, 52);
            if (renk == Arayuz.CiroKarti) return Color.FromArgb(40, 59, 37);
            if (renk == Arayuz.SahaKarti) return Color.FromArgb(38, 42, 73);
            if (renk == Arayuz.SaatKarti) return Color.FromArgb(65, 37, 65);
            return renk;
        }

        internal static Color Yazi(Color renk)
        {
            if (!GeceModu)
                return renk;
            if (renk == Arayuz.Koyu) return Color.FromArgb(232, 247, 254);
            if (renk == Arayuz.Soluk) return Color.FromArgb(167, 201, 214);
            if (renk == Arayuz.Mavi) return Color.FromArgb(89, 237, 186);
            if (renk == Arayuz.Mercan) return Color.FromArgb(255, 166, 183);
            if (renk == Arayuz.MusaitMetin) return Color.FromArgb(179, 244, 178);
            if (renk == Arayuz.DoluMetin) return Color.FromArgb(252, 182, 209);
            return renk;
        }

        internal static Color DugmeYazisi(Color arka, Color on) => arka == Arayuz.Lime || (GeceModu && arka == Arayuz.Mavi) ? Arayuz.Gece : Yazi(on);
    }
}
