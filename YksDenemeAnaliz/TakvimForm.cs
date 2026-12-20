
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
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
        private readonly ICalismaRepository calismaRepo =
            new SqliteCalismaRepository(Veritabani.BaglantiMetni);

        private readonly IPlanRepository planRepo =
            new SqlitePlanRepository(Veritabani.BaglantiMetni);

        private SchedulerControl takvim;
        private SchedulerDataStorage depo;

        private SimpleButton btnYenile;
        private SimpleButton btnDuzenle;
        private SimpleButton btnSil;
        private SimpleButton btnOncekiHafta;
        private SimpleButton btnSonrakiHafta;
        private LabelControl lblHafta;

        private DateTime haftaBaslangici =
            DateTime.Today.AddDays(
                -(((int)DateTime.Today.DayOfWeek + 6) % 7));

        public TakvimForm()
        {
            Text = "Haftalık Plan";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 70
            };

            btnYenile = new SimpleButton
            {
                Text = "Yenile",
                Location = new System.Drawing.Point(10, 10),
                Width = 80
            };

            btnDuzenle = new SimpleButton
            {
                Text = "Planı Düzenle",
                Location = new System.Drawing.Point(100, 10),
                Width = 110
            };

            btnSil = new SimpleButton
            {
                Text = "Planı Sil",
                Location = new System.Drawing.Point(220, 10),
                Width = 90
            };
            btnOncekiHafta = new SimpleButton
            {
                Text = "< Önceki Hafta",
                Location = new System.Drawing.Point(320, 10),
                Width = 110
            };

            btnSonrakiHafta = new SimpleButton
            {
                Text = "Sonraki Hafta >",
                Location = new System.Drawing.Point(440, 10),
                Width = 110
            };

            lblHafta = new LabelControl
            {
                Location = new System.Drawing.Point(565, 15),
                AutoSizeMode = LabelAutoSizeMode.None,
                Width = 180
            };

            var lbl = new LabelControl
            {
                Text = "Yeşil: çalışma   Turuncu: planlanan   Kırmızı: bekleyen görev   Mavi: tamamlanan görev",
                Location = new System.Drawing.Point(10, 48)
            };

            panel.Controls.AddRange(new Control[]
            {
                 btnYenile,
                 btnDuzenle,
                 btnSil,
                 btnOncekiHafta,
                 btnSonrakiHafta,
                 lblHafta,
                 lbl
            });

            takvim = new SchedulerControl
            {
                Dock = DockStyle.Fill
            };

            depo = new SchedulerDataStorage();
            takvim.DataStorage = depo;
            takvim.ActiveViewType = SchedulerViewType.FullWeek;

            // Tarih gezinme çubuğunu görünür yap.
            takvim.DateNavigationBar.Visible = true;

            // Önceki ve sonraki hafta oklarını göster.
            takvim.DateNavigationBar.ShowNavigationButtons = true;

            // Bugüne dönme butonunu da göster.
            takvim.DateNavigationBar.ShowTodayButton = true;

            // Takvimdeki randevular doğrudan sürüklenerek değiştirilemez.
            // Düzenleme ve silme butonları üzerinden yapılır.
            takvim.OptionsCustomization.AllowAppointmentCreate =
                UsedAppointmentType.None;

            takvim.OptionsCustomization.AllowAppointmentEdit =
                UsedAppointmentType.None;

            takvim.OptionsCustomization.AllowAppointmentDelete =
                UsedAppointmentType.None;

            takvim.OptionsCustomization.AllowAppointmentDrag =
                UsedAppointmentType.None;

            takvim.OptionsCustomization.AllowAppointmentResize =
                UsedAppointmentType.None;

            Controls.Add(takvim);
            Controls.Add(panel);

            panel.BringToFront();

            btnOncekiHafta.Click += (s, e) =>
            {
                haftaBaslangici = haftaBaslangici.AddDays(-7);
                Yukle();
            };

            btnSonrakiHafta.Click += (s, e) =>
            {
                haftaBaslangici = haftaBaslangici.AddDays(7);
                Yukle();
            };
            
            btnYenile.Click += (s, e) => Yukle();

            btnDuzenle.Click += (s, e) => PlaniDuzenle();

            btnSil.Click += (s, e) => PlaniSil();

            Yukle();
        }

        private string PlanKonu(PlanBlogu p)
        {
            return "Plan: " + p.Ders.Ad +
                " (" + p.Ders.SinavTuru + ") - " +
                p.SureDakika + " dk";
        }

        // Seçili takvim olayının gerçek bir plan bloğu olup olmadığını bul.
        private PlanBlogu SeciliPlaniBul()
        {
            if (takvim.SelectedAppointments.Count == 0)
            {
                XtraMessageBox.Show(
                    "Önce takvimden bir plan bloğu seçmelisin.",
                    "Plan seçilmedi");

                return null;
            }

            Appointment secili =
                takvim.SelectedAppointments[0];

            // Yalnızca Plan: ile başlayan turuncu bloklar düzenlenebilir.
            if (secili.Subject == null ||
                !secili.Subject.StartsWith(
                    "Plan: ",
                    StringComparison.Ordinal))
            {
                XtraMessageBox.Show(
                    "Yalnızca turuncu plan blokları düzenlenebilir. " +
                    "Çalışma kayıtları ve görevler bu ekrandan değiştirilemez.",
                    "Geçersiz seçim");

                return null;
            }

            var planlar = planRepo.Listele();

            var plan = planlar.FirstOrDefault(p =>
                p.Tarih.Date == secili.Start.Date &&
                p.Baslangic == secili.Start.TimeOfDay &&
                PlanKonu(p) == secili.Subject);

            if (plan == null)
            {
                XtraMessageBox.Show(
                    "Seçilen plan veritabanında bulunamadı. Takvimi yenile.",
                    "Plan bulunamadı");

                return null;
            }

            return plan;
        }

        private void PlaniDuzenle()
        {
            try
            {
                PlanBlogu plan = SeciliPlaniBul();

                if (plan == null)
                    return;

                string tarihMetni = XtraInputBox.Show(
                    "Yeni tarihi gir (gg.aa.yyyy):",
                    "Plan tarihini düzenle",
                    plan.Tarih.ToString("dd.MM.yyyy"));

                if (tarihMetni == null)
                    return;

                DateTime yeniTarih;

                if (!DateTime.TryParseExact(
                    tarihMetni,
                    "dd.MM.yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out yeniTarih))
                {
                    XtraMessageBox.Show(
                        "Tarih formatı geçersiz. Örnek: 25.12.2026",
                        "Geçersiz tarih");
                    return;
                }

                string saatMetni = XtraInputBox.Show(
                    "Yeni başlangıç saatini gir (SS:dd):",
                    "Başlangıç saatini düzenle",
                    plan.Baslangic.ToString(@"hh\:mm"));

                if (saatMetni == null)
                    return;

                TimeSpan yeniSaat;

                if (!TimeSpan.TryParseExact(
                    saatMetni,
                    @"hh\:mm",
                    CultureInfo.InvariantCulture,
                    out yeniSaat))
                {
                    XtraMessageBox.Show(
                        "Saat formatı geçersiz. Örnek: 17:30",
                        "Geçersiz saat");
                    return;
                }

                string sureMetni = XtraInputBox.Show(
                    "Yeni çalışma süresini dakika olarak gir:",
                    "Çalışma süresini düzenle",
                    plan.SureDakika.ToString());

                if (sureMetni == null)
                    return;

                int yeniSure;

                if (!int.TryParse(sureMetni, out yeniSure) ||
                    yeniSure <= 0 ||
                    yeniSure > 1440)
                {
                    XtraMessageBox.Show(
                        "Süre 1 ile 1440 dakika arasında olmalıdır.",
                        "Geçersiz süre");
                    return;
                }

                plan.Tarih = yeniTarih.Date;
                plan.Baslangic = yeniSaat;
                plan.SureDakika = yeniSure;

                planRepo.PlaniGuncelle(plan);

                XtraMessageBox.Show(
                    "Plan başarıyla güncellendi.",
                    "İşlem başarılı");

                Yukle();
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata");
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Plan güncellenirken hata oluştu: " + ex.Message,
                    "Hata");
            }
        }

        private void PlaniSil()
        {
            try
            {
                PlanBlogu plan = SeciliPlaniBul();

                if (plan == null)
                    return;

                DialogResult cevap = XtraMessageBox.Show(
                    "Seçilen plan bloğunu silmek istediğine emin misin?\n\n" +
                    PlanKonu(plan),
                    "Plan silme onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (cevap != DialogResult.Yes)
                    return;

                planRepo.PlanSil(plan.Id);

                XtraMessageBox.Show(
                    "Plan bloğu silindi.",
                    "İşlem başarılı");

                Yukle();
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata");
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Plan silinirken hata oluştu: " + ex.Message,
                    "Hata");
            }
        }

        private void Yukle()
        {
            var olaylar = new DataTable();

            olaylar.Columns.Add("Baslangic", typeof(DateTime));
            olaylar.Columns.Add("Bitis", typeof(DateTime));
            olaylar.Columns.Add("Konu", typeof(string));
            olaylar.Columns.Add("TumGun", typeof(bool));
            olaylar.Columns.Add("Etiket", typeof(int));

            try
            {
                // 1. Gerçek çalışma kayıtları
                DateTime haftaBitisi = haftaBaslangici.Date.AddDays(7);
                var gunSayac = new Dictionary<DateTime, DateTime>();

                foreach (var k in calismaRepo
                    .CalismalariListele(haftaBaslangici, haftaBitisi)
                    .AsEnumerable()
                    .Reverse())
                {
                    DateTime gun = k.Tarih.Date;
                    DateTime basla;

                    if (!gunSayac.TryGetValue(gun, out basla))
                        basla = gun.AddHours(9);

                    DateTime bitis =
                        basla.AddMinutes(k.SureDakika);

                    olaylar.Rows.Add(
                        basla,
                        bitis,
                        k.Ders.Ad + " (" +
                        k.Ders.SinavTuru + ") - " +
                        k.SureDakika + " dk",
                        false,
                        3);

                    gunSayac[gun] = bitis;
                }

                // 2. Görev son tarihleri
                foreach (var g in calismaRepo.GorevleriListele(
                    haftaBaslangici, haftaBitisi))
                {
                    olaylar.Rows.Add(
                        g.SonTarih.Date,
                        g.SonTarih.Date.AddDays(1),
                        (g.Tamamlandi ? "✓ " : "Son gün: ") +
                        g.Ders.Ad + " - " + g.Baslik,
                        true,
                        g.Tamamlandi ? 2 : 1);
                }

                // 3. Planlanan çalışma blokları
                foreach (var p in planRepo.Listele(
                    haftaBaslangici, haftaBitisi))
                {
                    DateTime basla =
                        p.Tarih.Add(p.Baslangic);

                    olaylar.Rows.Add(
                        basla,
                        basla.AddMinutes(p.SureDakika),
                        PlanKonu(p),
                        false,
                        4);
                }
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Takvim verisi okunamadı: " + ex.Message,
                    "Veritabanı hatası");
            }

            depo.Appointments.Mappings.Start = "Baslangic";
            depo.Appointments.Mappings.End = "Bitis";
            depo.Appointments.Mappings.Subject = "Konu";
            depo.Appointments.Mappings.AllDay = "TumGun";
            depo.Appointments.Mappings.Label = "Etiket";

            depo.Appointments.DataSource = olaylar;

            takvim.Start = haftaBaslangici.Date;

            lblHafta.Text =
                haftaBaslangici.ToString("dd MMMM yyyy") +
                " - " +
                haftaBaslangici.AddDays(6).ToString("dd MMMM yyyy");
        }
    }
}
