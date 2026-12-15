using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;

namespace YksDenemeAnaliz
{
    public class TakvimForm : XtraForm
    {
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
                Text = "Yeşil: çalışma    Kırmızı: bekleyen görev son tarihi    Mavi: tamamlanan görev",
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

        private DataTable Sorgula(string sql)
        {
            var dt = new DataTable();
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand(sql, baglanti))
                using (var o = komut.ExecuteReader()) dt.Load(o);
            }
            return dt;
        }

        private void Yukle()
        {
            var olaylar = new DataTable();
            olaylar.Columns.Add("Baslangic", typeof(DateTime));
            olaylar.Columns.Add("Bitis", typeof(DateTime));
            olaylar.Columns.Add("Konu", typeof(string));
            olaylar.Columns.Add("TumGun", typeof(bool));
            olaylar.Columns.Add("Etiket", typeof(int));   // 1 = kırmızı, 2 = mavi, 3 = yeşil

            // 1) Çalışma kayıtları: aynı günün kayıtlarını 09:00'dan itibaren art arda diz
            var calisma = Sorgula(
                "SELECT c.Tarih, d.Ad, d.SinavTuru, c.SureDakika FROM CalismaKayitlari c " +
                "JOIN Dersler d ON d.Id = c.DersId ORDER BY c.Tarih, c.Id");
            var gunSayac = new Dictionary<DateTime, DateTime>();
            foreach (DataRow r in calisma.Rows)
            {
                DateTime gun;
                if (!DateTime.TryParse(r["Tarih"].ToString(), out gun)) continue;
                gun = gun.Date;
                DateTime basla;
                if (!gunSayac.TryGetValue(gun, out basla)) basla = gun.AddHours(9);
                int dk = Convert.ToInt32(r["SureDakika"]);
                DateTime bitis = basla.AddMinutes(dk);
                olaylar.Rows.Add(basla, bitis,
                    r["Ad"] + " (" + r["SinavTuru"] + ") - " + dk + " dk", false, 3);
                gunSayac[gun] = bitis;
            }

            // 2) Görev son tarihleri: tüm gün olayı
            var gorevler = Sorgula(
                "SELECT g.Baslik, g.SonTarih, g.Tamamlandi, d.Ad FROM Gorevler g " +
                "JOIN Dersler d ON d.Id = g.DersId");
            foreach (DataRow r in gorevler.Rows)
            {
                DateTime gun;
                if (!DateTime.TryParse(r["SonTarih"].ToString(), out gun)) continue;
                bool bitti = Convert.ToInt32(r["Tamamlandi"]) == 1;
                olaylar.Rows.Add(gun.Date, gun.Date.AddDays(1),
                    (bitti ? "✓ " : "Son gün: ") + r["Ad"] + " - " + r["Baslik"], true, bitti ? 2 : 1);
            }
            // 3) Planlanan çalışma blokları
            var plan = Sorgula(
                "SELECT p.Tarih, p.Baslangic, p.SureDakika, d.Ad, d.SinavTuru FROM PlanBloklari p " +
                "JOIN Dersler d ON d.Id = p.DersId");
            foreach (DataRow r in plan.Rows)
            {
                DateTime gun;
                TimeSpan saat;
                if (!DateTime.TryParse(r["Tarih"].ToString(), out gun)) continue;
                if (!TimeSpan.TryParse(r["Baslangic"].ToString(), out saat)) continue;
                int dk = Convert.ToInt32(r["SureDakika"]);
                DateTime basla = gun.Date.Add(saat);
                olaylar.Rows.Add(basla, basla.AddMinutes(dk),
                    "Plan: " + r["Ad"] + " (" + r["SinavTuru"] + ") - " + dk + " dk", false, 4);
            }
           
            depo.Appointments.Mappings.Start = "Baslangic";
            depo.Appointments.Mappings.End = "Bitis";
            depo.Appointments.Mappings.Subject = "Konu";
            depo.Appointments.Mappings.AllDay = "TumGun";
            depo.Appointments.Mappings.Label = "Etiket";
            depo.Appointments.DataSource = olaylar;

            takvim.Start = DateTime.Today;
            takvim.FullWeekView.TopRowTime = TimeSpan.FromHours(8);
        }
    }
}