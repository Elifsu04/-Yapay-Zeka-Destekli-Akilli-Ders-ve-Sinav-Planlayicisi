using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class TakvimForm : XtraForm
    {
        private readonly ICalismaRepository calismaRepo = new SqliteCalismaRepository(Veritabani.BaglantiMetni);
        private readonly IPlanRepository planRepo = new SqlitePlanRepository(Veritabani.BaglantiMetni);

        private SchedulerControl takvim;
        private SchedulerDataStorage depo;
        private SimpleButton btnYenile;

        public TakvimForm()
        {
            Text = "Haftalık Plan";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl { Dock = DockStyle.Top, Height = 45 };
            btnYenile = new SimpleButton { Text = "Yenile", Location = new System.Drawing.Point(10, 10), Width = 80 };
            var lbl = new LabelControl
            {
                Text = "Yeşil: çalışma   Turuncu: planlanan   Kırmızı: bekleyen görev son tarihi   Mavi: tamamlanan görev",
                Location = new System.Drawing.Point(110, 15)
            };
            panel.Controls.AddRange(new Control[] { btnYenile, lbl });

            takvim = new SchedulerControl { Dock = DockStyle.Fill };
            depo = new SchedulerDataStorage();
            takvim.DataStorage = depo;
            takvim.ActiveViewType = SchedulerViewType.FullWeek;

            // Takvim sadece görüntüleme amaçlı: kayıtlar diğer ekranlardan girilir
            takvim.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
            takvim.OptionsCustomization.AllowAppointmentEdit = UsedAppointmentType.None;
            takvim.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
            takvim.OptionsCustomization.AllowAppointmentDrag = UsedAppointmentType.None;
            takvim.OptionsCustomization.AllowAppointmentResize = UsedAppointmentType.None;

            Controls.Add(takvim);
            Controls.Add(panel);
            panel.BringToFront();
            takvim.BringToFront();

            btnYenile.Click += (s, e) => Yukle();
            Yukle();
        }

        private void Yukle()
        {
            var olaylar = new DataTable();
            olaylar.Columns.Add("Baslangic", typeof(DateTime));
            olaylar.Columns.Add("Bitis", typeof(DateTime));
            olaylar.Columns.Add("Konu", typeof(string));
            olaylar.Columns.Add("TumGun", typeof(bool));
            olaylar.Columns.Add("Etiket", typeof(int));   // 1 kırmızı, 2 mavi, 3 yeşil, 4 turuncu

            try
            {
                // 1) Çalışma kayıtları: aynı günün kayıtları 09:00'dan itibaren art arda dizilir
                //    (liste yeniden eskiye gelir, Reverse ile eskiden yeniye çevrilir)
                var gunSayac = new Dictionary<DateTime, DateTime>();
                foreach (var k in calismaRepo.CalismalariListele().AsEnumerable().Reverse())
                {
                    DateTime gun = k.Tarih.Date;
                    DateTime basla;
                    if (!gunSayac.TryGetValue(gun, out basla)) basla = gun.AddHours(9);
                    DateTime bitis = basla.AddMinutes(k.SureDakika);
                    olaylar.Rows.Add(basla, bitis,
                        k.Ders.Ad + " (" + k.Ders.SinavTuru + ") - " + k.SureDakika + " dk", false, 3);
                    gunSayac[gun] = bitis;
                }

                // 2) Görev son tarihleri: tüm gün olayı
                foreach (var g in calismaRepo.GorevleriListele())
                {
                    olaylar.Rows.Add(g.SonTarih.Date, g.SonTarih.Date.AddDays(1),
                        (g.Tamamlandi ? "✓ " : "Son gün: ") + g.Ders.Ad + " - " + g.Baslik,
                        true, g.Tamamlandi ? 2 : 1);
                }

                // 3) Planlanan çalışma blokları
                foreach (var p in planRepo.Listele())
                {
                    DateTime basla = p.Tarih.Add(p.Baslangic);
                    olaylar.Rows.Add(basla, basla.AddMinutes(p.SureDakika),
                        "Plan: " + p.Ders.Ad + " (" + p.Ders.SinavTuru + ") - " + p.SureDakika + " dk", false, 4);
                }
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Takvim verisi okunamadı: " + ex.Message, "Veritabanı hatası");
            }

            depo.Appointments.Mappings.Start = "Baslangic";
            depo.Appointments.Mappings.End = "Bitis";
            depo.Appointments.Mappings.Subject = "Konu";
            depo.Appointments.Mappings.AllDay = "TumGun";
            depo.Appointments.Mappings.Label = "Etiket";
            depo.Appointments.DataSource = olaylar;

            takvim.Start = DateTime.Today;
        }
    }
}