using System;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private NavigationPage takvimSayfasi;
        private SchedulerControl takvim;
        private SchedulerDataStorage takvimVerisi;
        private ComboBoxEdit takvimSahasi;
        private int? takvimSahaId;
        private int[] takvimSahaIdleri;
        private bool sahaListesiYukleniyor;

        private void TakvimKur()
        {
            takvimSayfasi = SayfaEkle("Maç Takvimi");
            takvimVerisi = new SchedulerDataStorage();
            takvim = new SchedulerControl { Dock = DockStyle.Fill, DataStorage = takvimVerisi };
            takvim.Disposed += (s, e) => takvimVerisi.Dispose();
            // Değişiklikler, rezervasyon ekranındaki yetki ve çakışma kontrollerinden geçmeli.
            var izin = takvim.OptionsCustomization;
            izin.AllowAppointmentCreate = izin.AllowAppointmentEdit = izin.AllowAppointmentDelete =
                izin.AllowAppointmentDrag = izin.AllowAppointmentResize = izin.AllowInplaceEditor =
                izin.AllowAppointmentCopy = UsedAppointmentType.None;
            takvim.PopupMenuShowing += (s, e) => e.Menu.Items.Clear();
            takvim.Views.DayView.TimeScale = takvim.Views.FullWeekView.TimeScale = TimeSpan.FromHours(1);
            takvim.Views.DayView.ShowAllDayArea = takvim.Views.FullWeekView.ShowAllDayArea = false;
            takvim.ActiveViewType = SchedulerViewType.FullWeek;
            takvim.Start = DateTime.Today;
            takvim.Views.DayView.TopRowTime = takvim.Views.FullWeekView.TopRowTime = TimeSpan.FromHours(14);

            var alan = Arayuz.Duzen(1, 3);
            Arayuz.SabitSatir(alan, 54);
            Arayuz.SabitSatir(alan, 34);
            Arayuz.EsnekSatir(alan);
            SayfaDuzeni(takvimSayfasi).Controls.Add(Arayuz.KartOlustur(alan, new Padding(16, 10, 16, 14)));
            var ust = Arayuz.Duzen(6, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int genislik in new[] { 199, 85, 88, 90, 82 })
                ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, genislik));
            ust.Controls.Add(Etiket("Maç takvimi", true));
            takvimSahasi = new ComboBoxEdit();
            takvimSahasi.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            takvimSahasi.SelectedIndexChanged += (s, e) =>
            {
                var index = takvimSahasi.SelectedIndex;
                if (sahaListesiYukleniyor || index < 0) return;
                takvimSahaId = index == 0 ? (int?)null : takvimSahaIdleri[index - 1];
                MaclariGoster();
            };
            ust.Controls.Add(Arayuz.Alan(takvimSahasi));
            ust.Controls.Add(Dugme("Bugün", () => takvim.Start = DateTime.Today));
            var gun = Dugme("Günlük", () => takvim.ActiveViewType = SchedulerViewType.Day);
            var hafta = Dugme("Haftalık", () => takvim.ActiveViewType = SchedulerViewType.FullWeek);
            Action secimiGoster = () =>
            {
                var gunluk = takvim.ActiveViewType == SchedulerViewType.Day;
                Arayuz.DugmeBicimle(gun, gunluk ? Arayuz.Lime : Arayuz.AcikMavi, Arayuz.Koyu);
                Arayuz.DugmeBicimle(hafta, gunluk ? Arayuz.AcikMavi : Arayuz.Lime, Arayuz.Koyu);
            };
            takvim.ActiveViewChanged += (s, e) => secimiGoster();
            secimiGoster();
            ust.Controls.Add(gun);
            ust.Controls.Add(hafta);
            ust.Controls.Add(Dugme("Yenile", () => SayfayaGit(takvimSayfasi), true));
            alan.Controls.Add(ust);
            alan.Controls.Add(Etiket("Maçları düzenlemek için Rezervasyonlar sayfasını kullanın. Askıdaki maçlar takvimde gösterilmez."));
            alan.Controls.Add(takvim);
        }

        private void TakvimiYenile()
        {
            var liste = takvimSahasi.Properties.Items;
            sahaListesiYukleniyor = true;
            try
            {
                liste.Clear();
                liste.Add("Tüm sahalar");
                takvimSahaIdleri = guncelSahalar.Values.OrderBy(s => s.Ad).Select(s => s.Id).ToArray();
                foreach (var id in takvimSahaIdleri) liste.Add(guncelSahalar[id].Ad);
                if (takvimSahaId.HasValue && !guncelSahalar.ContainsKey(takvimSahaId.Value)) takvimSahaId = null;
                takvimSahasi.SelectedIndex = takvimSahaId.HasValue ? Array.IndexOf(takvimSahaIdleri, takvimSahaId.Value) + 1 : 0;
            }
            finally { sahaListesiYukleniyor = false; }
            MaclariGoster();
        }

        private void MaclariGoster()
        {
            takvim.BeginUpdate();
            try
            {
                takvimVerisi.Appointments.Clear();
                var satirlar = tumMaclar.ToDictionary(m => m.Kayit);
                foreach (var kayit in Services.TakvimService.Maclar(satirlar.Keys, takvimSahaId))
                {
                    var mac = satirlar[kayit];
                    var randevu = takvimVerisi.CreateAppointment(AppointmentType.Normal);
                    randevu.Start = mac.Tarih.Add(mac.Kayit.Baslangic);
                    randevu.End = mac.Tarih.Add(mac.Kayit.Bitis);
                    randevu.Subject = mac.Saha + " · " + mac.Musteri;
                    randevu.Description = mac.Saatler + "  ·  " + mac.Toplam.ToString("C2");
                    randevu.LabelKey = 1 + mac.Kayit.SahaId % 9;
                    takvimVerisi.Appointments.Add(randevu);
                }
            }
            finally { takvim.EndUpdate(); }
        }
    }
}
