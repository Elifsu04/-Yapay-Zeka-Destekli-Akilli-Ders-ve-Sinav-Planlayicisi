
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YksDenemeAnaliz.AI;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class OneriForm : XtraForm
    {
        private readonly IDenemeRepository repo =
            new SqliteDenemeRepository(Veritabani.BaglantiMetni);

        private readonly IPlanRepository planRepo =
            new SqlitePlanRepository(Veritabani.BaglantiMetni);

        private readonly IAyarRepository ayarRepo =
            new SqliteAyarRepository(Veritabani.BaglantiMetni);
        private readonly ICalismaRepository calismaRepo =
            new SqliteCalismaRepository(Veritabani.BaglantiMetni);

        private readonly DersAnalizServisi analizServisi =
            new DersAnalizServisi();

        private readonly List<IOneriMotoru> motorlar =
            new List<IOneriMotoru>
            {
                new KuralTabanliOneri(),
                new MlNetTahmin()
            };

        private readonly Dictionary<int, double> sonAgirlik =
            new Dictionary<int, double>();

        private ComboBoxEdit cmbSinav;
        private SpinEdit spnSaat;
        private SpinEdit spnGun;
        private ComboBoxEdit cmbBaslangic;
        private SpinEdit spnMola;
        private SimpleButton btnPlan;
        private LabelControl lblBilgi;
        private GridControl grid;
        private GridView view;
        private MemoEdit memo;

        public OneriForm()
        {
            Text = "Akıllı Öneriler";
            Width = 1250;
            Height = 750;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 80
            };

            panel.Controls.Add(new LabelControl
            {
                Text = "Sınav:",
                Location = new System.Drawing.Point(10, 15)
            });

            cmbSinav = new ComboBoxEdit
            {
                Location = new System.Drawing.Point(55, 12),
                Width = 80
            };

            cmbSinav.Properties.Items.AddRange(
                new object[] { "TYT", "AYT" });

            cmbSinav.Properties.TextEditStyle =
                DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            panel.Controls.Add(new LabelControl
            {
                Text = "Haftalık çalışma saati:",
                Location = new System.Drawing.Point(160, 15)
            });

            spnSaat = new SpinEdit
            {
                Location = new System.Drawing.Point(300, 12),
                Width = 70
            };

            spnSaat.Properties.MinValue = 1;
            spnSaat.Properties.MaxValue = 100;
            spnSaat.Value = 20;

            panel.Controls.Add(new LabelControl
            {
                Text = "Günlük en fazla saat:",
                Location = new System.Drawing.Point(390, 15)
            });

            spnGun = new SpinEdit
            {
                Location = new System.Drawing.Point(510, 12),
                Width = 60
            };

            spnGun.Properties.MinValue = 1;
            spnGun.Properties.MaxValue = 12;
            spnGun.Value = 4;

            // Başlangıç saati seçimi
            panel.Controls.Add(new LabelControl
            {
                Text = "Başlangıç:",
                Location = new System.Drawing.Point(590, 15)
            });

            cmbBaslangic = new ComboBoxEdit
            {
                Location = new System.Drawing.Point(655, 12),
                Width = 90
            };

            cmbBaslangic.Properties.Items.AddRange(
                new object[]
                {
                    "06:00", "07:00", "08:00", "09:00",
                    "10:00", "11:00", "12:00", "13:00",
                    "14:00", "15:00", "16:00", "17:00",
                    "18:00", "19:00", "20:00"
                });

            cmbBaslangic.Properties.TextEditStyle =
                DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            cmbBaslangic.SelectedItem = "17:00";

            // Mola süresi seçimi
            panel.Controls.Add(new LabelControl
            {
                Text = "Mola (dk):",
                Location = new System.Drawing.Point(765, 15)
            });

            spnMola = new SpinEdit
            {
                Location = new System.Drawing.Point(835, 12),
                Width = 65
            };

            spnMola.Properties.MinValue = 0;
            spnMola.Properties.MaxValue = 180;
            spnMola.Value = 15;

            btnPlan = new SimpleButton
            {
                Text = "Haftalık Plan Oluştur",
                Location = new System.Drawing.Point(920, 10),
                Width = 180
            };

            btnPlan.Click += PlanOlustur;

            lblBilgi = new LabelControl
            {
                Location = new System.Drawing.Point(10, 50)
            };

            lblBilgi.Appearance.Font =
                new System.Drawing.Font(
                    "Segoe UI", 10, System.Drawing.FontStyle.Bold);

            panel.Controls.AddRange(new Control[]
            {
                 cmbSinav,
                 spnSaat,
                 spnGun,
                 cmbBaslangic,
                 spnMola,
                 btnPlan,
                 lblBilgi
           });

            memo = new MemoEdit
            {
                Dock = DockStyle.Bottom,
                Height = 190
            };

            memo.Properties.ReadOnly = true;
            memo.Properties.ScrollBars = ScrollBars.Vertical;

            grid = new GridControl
            {
                Dock = DockStyle.Fill
            };

            view = new GridView();
            grid.ViewCollection.Add(view);
            grid.MainView = view;

            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ColumnAutoWidth = true;

            Controls.Add(grid);
            Controls.Add(memo);
            Controls.Add(panel);

            cmbSinav.SelectedIndexChanged +=
                (s, e) => OnerileriHesapla();

            spnSaat.EditValueChanged +=
                (s, e) => OnerileriHesapla();

            cmbSinav.SelectedIndex = 0;
        }

        private List<Deneme> DenemeleriFiltrele(
            string sinav, string alan)
        {
            var tumDenemeler = repo.Listele();

            if (tumDenemeler == null)
                return new List<Deneme>();

            if (sinav == "TYT")
            {
                return tumDenemeler
                    .Where(d => d != null && d.Tur == "TYT")
                    .OrderBy(d => d.Tarih)
                    .ThenBy(d => d.Id)
                    .ToList();
            }

            if (sinav == "AYT")
            {
                return tumDenemeler
                    .Where(d =>
                    {
                        if (d == null || d.Tur != "AYT")
                            return false;

                        var ayt = d as AytDeneme;

                        return ayt != null &&
                               string.Equals(
                                   ayt.Alan,
                                   alan,
                                   StringComparison.OrdinalIgnoreCase);
                    })
                    .OrderBy(d => d.Tarih)
                    .ThenBy(d => d.Id)
                    .ToList();
            }

            return new List<Deneme>();
        }

        private void OnerileriHesapla()
        {
            try
            {
                string sinav = cmbSinav.Text;

                if (sinav != "TYT" && sinav != "AYT")
                    return;

                Ayar ayar = ayarRepo.Oku();

                if (ayar == null)
                    throw new InvalidOperationException(
                        "Ayar bilgileri bulunamadı.");

                string alan = sinav == "TYT"
                    ? "Ortak"
                    : ayar.Alan;

                if (sinav == "AYT" &&
                    string.IsNullOrWhiteSpace(alan))
                {
                    throw new ArgumentException(
                        "AYT analizinden önce ayarlardan alanınızı seçmelisiniz.");
                }

                double hedefToplam = sinav == "TYT"
                    ? ayar.HedefTYT
                    : ayar.HedefAYT;

                lblBilgi.Text =
                    "YKS'ye " + Math.Max(ayar.KalanGun, 0) +
                    " gün (" + Math.Max(ayar.KalanGun / 7, 0) +
                    " hafta) kaldı | Hedef " + sinav +
                    " neti: " + hedefToplam.ToString("0.##");

                // Dersler seçilen sınav ve alana göre getirilir.
                var dersler = repo.DersleriGetir(sinav, alan);

                // Denemeler de aynı sınav ve alan filtresinden geçirilir.
                var denemeler = DenemeleriFiltrele(sinav, alan);
                // Kullanıcının çalışma geçmişini getir.
                var calismaKayitlari = calismaRepo.CalismalariListele();

                var sonuclar = analizServisi.Analiz(
                    dersler,
                    denemeler,
                    calismaKayitlari,
                    hedefToplam,
                    (double)spnSaat.Value);

                sonAgirlik.Clear();

                foreach (var sonuc in sonuclar)
                {
                    if (sonuc.Ders != null &&
                        sonuc.Agirlik > 0)
                    {
                        sonAgirlik[sonuc.Ders.Id] =
                            sonuc.Agirlik;
                    }
                }

                var tablo = new DataTable();

                tablo.Columns.Add("Ders", typeof(string));
                tablo.Columns.Add("Son 3 Ort.", typeof(double));
                tablo.Columns.Add("Hedef", typeof(double));
                tablo.Columns.Add("Fark", typeof(double));
                tablo.Columns.Add("Durum", typeof(string));
                tablo.Columns.Add("Son 7 Gün (dk)", typeof(int));
                tablo.Columns.Add("Çalışma Durumu", typeof(string));
                tablo.Columns.Add("Öneri", typeof(string));
                tablo.Columns.Add("Haftalık Saat", typeof(double));

                foreach (var sonuc in sonuclar)
                {
                    tablo.Rows.Add(
                        sonuc.Ders.Ad,
                        Math.Round(sonuc.SonOrtalama, 2),
                        Math.Round(sonuc.Hedef, 2),
                        Math.Round(sonuc.Fark, 2),
                        sonuc.Durum,
                        sonuc.HaftalikCalismaDakika,
                        sonuc.CalismaDurumu,
                        sonuc.Oneri,
                        Math.Round(sonuc.HaftalikSaat, 1));
                }

                var gorunum = tablo.DefaultView;
                gorunum.Sort = "[Haftalık Saat] DESC";

                grid.DataSource = gorunum;

                view.BestFitColumns();

                if (view.Columns["Ders"] != null)
                    view.Columns["Ders"].Width = 110;

                if (view.Columns["Durum"] != null)
                    view.Columns["Durum"].Width = 130;

                if (view.Columns["Haftalık Saat"] != null)
                    view.Columns["Haftalık Saat"].Width = 90;

                if (view.Columns["Öneri"] != null)
                    view.Columns["Öneri"].Width = 450;

                if (view.Columns["Son 7 Gün (dk)"] != null)
                    view.Columns["Son 7 Gün (dk)"].Width = 100;

                if (view.Columns["Çalışma Durumu"] != null)
                    view.Columns["Çalışma Durumu"].Width = 130;

                YorumlariGoster(denemeler, hedefToplam);
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(
                    ex.Message,
                    "Geçersiz veri");
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Öneriler hesaplanırken hata oluştu: " +
                    ex.Message,
                    "Hata");
            }
        }

        private void YorumlariGoster(
            List<Deneme> denemeler, double hedef)
        {
            try
            {
                var sb = new StringBuilder();

                if (denemeler == null || denemeler.Count == 0)
                {
                    sb.AppendLine(
                        "Bu sınav ve alan için henüz deneme kaydı bulunmuyor.");
                    sb.AppendLine(
                        "Daha sağlıklı öneriler için deneme sonuçları ekleyebilirsin.");
                }

                foreach (var motor in motorlar)
                {
                    sb.AppendLine("[" + motor.Ad + "]");
                    sb.AppendLine(
                        motor.Yorumla(denemeler, hedef));
                    sb.AppendLine();
                }

                memo.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                memo.Text =
                    "Yorum üretilemedi: " + ex.Message;
            }
        }

        private void PlanOlustur(object sender, EventArgs e)
        {
            try
            {
                if (sonAgirlik.Count == 0)
                {
                    XtraMessageBox.Show(
                        "Önce önerilerin hesaplanması gerekiyor.",
                        "Plan oluşturulamadı");
                    return;
                }

                var uretici = new PlanUretici();

                DateTime ilkGun = DateTime.Today.AddDays(1);

                TimeSpan baslangicSaati;

                if (!TimeSpan.TryParse(cmbBaslangic.Text, out baslangicSaati))
                {
                    XtraMessageBox.Show(
                        "Geçerli bir başlangıç saati seçmelisin.",
                        "Geçersiz saat");
                    return;
                }

                var bloklar = uretici.Uret(
                    sonAgirlik,
                    (double)spnSaat.Value,
                    (double)spnGun.Value,
                    ilkGun,
                    7,
                    baslangicSaati,
                    (int)spnMola.Value);

                if (bloklar.Count == 0)
                {
                    XtraMessageBox.Show(
                        "Belirlenen koşullarda çalışma bloğu oluşturulamadı.",
                        "Plan oluşturulamadı");
                    return;
                }

                planRepo.PlaniKaydet(
                    bloklar,
                    ilkGun,
                    sonAgirlik.Keys);

                string mesaj =
                    bloklar.Count +
                    " çalışma bloğu oluşturuldu. Haftalık Plan ekranında görebilirsin.";

                if (uretici.YerlesmeyenDakika > 0)
                {
                    mesaj +=
                        "\r\n" +
                        uretici.YerlesmeyenDakika +
                        " dakika günlük kapasiteye sığmadı.";
                }

                XtraMessageBox.Show(mesaj, "Plan hazır");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(
                    ex.Message,
                    "Plan oluşturulamadı");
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
                    "Plan oluşturulurken hata oluştu: " +
                    ex.Message,
                    "Hata");
            }
        }
    }
}
