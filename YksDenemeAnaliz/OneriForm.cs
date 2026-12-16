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
        private readonly IDenemeRepository repo = new SqliteDenemeRepository(Veritabani.BaglantiMetni);
        private readonly IPlanRepository planRepo = new SqlitePlanRepository(Veritabani.BaglantiMetni);
        private readonly IAyarRepository ayarRepo = new SqliteAyarRepository(Veritabani.BaglantiMetni);
        private readonly DersAnalizServisi analizServisi = new DersAnalizServisi();

        // Çok biçimlilik: hepsi IOneriMotoru, form hangisinin ne yaptığını bilmiyor
        private readonly List<IOneriMotoru> motorlar = new List<IOneriMotoru>
        {
            new KuralTabanliOneri(),
            new MlNetTahmin()
        };

        // Plan üretiminde kullanılan ders ağırlıkları (DersId -> ağırlık)
        private readonly Dictionary<int, double> sonAgirlik = new Dictionary<int, double>();

        private ComboBoxEdit cmbSinav;
        private SpinEdit spnSaat;
        private SpinEdit spnGun;
        private SimpleButton btnPlan;
        private LabelControl lblBilgi;
        private GridControl grid;
        private GridView view;
        private MemoEdit memo;

        public OneriForm()
        {
            Text = "Akıllı Öneriler";
            Width = 1050;
            Height = 750;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl { Dock = DockStyle.Top, Height = 80 };
            panel.Controls.Add(new LabelControl { Text = "Sınav:", Location = new System.Drawing.Point(10, 15) });
            cmbSinav = new ComboBoxEdit { Location = new System.Drawing.Point(55, 12), Width = 80 };
            cmbSinav.Properties.Items.AddRange(new object[] { "TYT", "AYT" });
            cmbSinav.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            panel.Controls.Add(new LabelControl { Text = "Haftalık çalışma saati:", Location = new System.Drawing.Point(160, 15) });
            spnSaat = new SpinEdit { Location = new System.Drawing.Point(300, 12), Width = 70 };
            spnSaat.Properties.MinValue = 1;
            spnSaat.Properties.MaxValue = 100;
            spnSaat.Value = 20;

            panel.Controls.Add(new LabelControl { Text = "Günlük en fazla saat:", Location = new System.Drawing.Point(390, 15) });
            spnGun = new SpinEdit { Location = new System.Drawing.Point(510, 12), Width = 60 };
            spnGun.Properties.MinValue = 1;
            spnGun.Properties.MaxValue = 12;
            spnGun.Value = 4;

            btnPlan = new SimpleButton { Text = "Haftalık Plan Oluştur", Location = new System.Drawing.Point(590, 10), Width = 160 };
            btnPlan.Click += PlanOlustur;

            lblBilgi = new LabelControl { Location = new System.Drawing.Point(10, 50) };
            lblBilgi.Appearance.Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold);

            panel.Controls.AddRange(new Control[] { cmbSinav, spnSaat, spnGun, btnPlan, lblBilgi });

            memo = new MemoEdit { Dock = DockStyle.Bottom, Height = 190 };
            memo.Properties.ReadOnly = true;
            memo.Properties.ScrollBars = ScrollBars.Vertical;

            grid = new GridControl { Dock = DockStyle.Fill };
            view = new GridView();
            grid.ViewCollection.Add(view);
            grid.MainView = view;
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ColumnAutoWidth = true;

            Controls.Add(grid);
            Controls.Add(memo);
            Controls.Add(panel);
            panel.BringToFront();
            memo.BringToFront();
            grid.BringToFront();

            cmbSinav.SelectedIndexChanged += (s, e) => OnerileriHesapla();
            spnSaat.EditValueChanged += (s, e) => OnerileriHesapla();
            cmbSinav.SelectedIndex = 0;
        }

        private void OnerileriHesapla()
        {
            try
            {
                string sinav = cmbSinav.Text;
                Ayar ayar = ayarRepo.Oku();
                string alan = sinav == "TYT" ? "Ortak" : ayar.Alan;
                double hedefToplam = sinav == "TYT" ? ayar.HedefTYT : ayar.HedefAYT;

                lblBilgi.Text = "YKS'ye " + Math.Max(ayar.KalanGun, 0) + " gün (" +
                                Math.Max(ayar.KalanGun / 7, 0) + " hafta) kaldı  |  Hedef " +
                                sinav + " neti: " + hedefToplam.ToString("0.##");

                // Veri katmanından modeller gelir (denemeler eskiden yeniye sıralanır)
                var dersler = repo.DersleriGetir(sinav, alan);
                var denemeler = repo.Listele().Where(d => d.Tur == sinav).Reverse().ToList();

                // İş mantığı serviste
                var sonuclar = analizServisi.Analiz(dersler, denemeler, hedefToplam, (double)spnSaat.Value);

                sonAgirlik.Clear();
                foreach (var s in sonuclar) sonAgirlik[s.Ders.Id] = s.Agirlik;

                var tablo = new DataTable();
                tablo.Columns.Add("Ders", typeof(string));
                tablo.Columns.Add("Son 3 Ort.", typeof(double));
                tablo.Columns.Add("Hedef", typeof(double));
                tablo.Columns.Add("Fark", typeof(double));
                tablo.Columns.Add("Durum", typeof(string));
                tablo.Columns.Add("Öneri", typeof(string));
                tablo.Columns.Add("Haftalık Saat", typeof(double));
                foreach (var s in sonuclar)
                    tablo.Rows.Add(s.Ders.Ad, Math.Round(s.SonOrtalama, 2), Math.Round(s.Hedef, 2),
                                   Math.Round(s.Fark, 2), s.Durum, s.Oneri, Math.Round(s.HaftalikSaat, 1));

                var gorunum = tablo.DefaultView;
                gorunum.Sort = "[Haftalık Saat] DESC";
                grid.DataSource = gorunum;
                view.BestFitColumns();
                view.Columns["Ders"].Width = 110;
                view.Columns["Durum"].Width = 130;
                view.Columns["Haftalık Saat"].Width = 90;
                view.Columns["Öneri"].Width = 450;

                YorumlariGoster(denemeler, hedefToplam);
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Geçersiz veri");
            }
        }

        private void YorumlariGoster(List<Deneme> denemeler, double hedef)
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var m in motorlar)
                {
                    sb.AppendLine("[" + m.Ad + "]");
                    sb.AppendLine(m.Yorumla(denemeler, hedef));
                    sb.AppendLine();
                }
                memo.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                memo.Text = "Yorum üretilemedi: " + ex.Message;
            }
        }

        private void PlanOlustur(object sender, EventArgs e)
        {
            try
            {
                var uretici = new PlanUretici();
                DateTime ilkGun = DateTime.Today.AddDays(1);
                var bloklar = uretici.Uret(sonAgirlik, (double)spnSaat.Value, (double)spnGun.Value, ilkGun, 7);
                planRepo.PlaniKaydet(bloklar, ilkGun, sonAgirlik.Keys);

                string mesaj = bloklar.Count + " çalışma bloğu oluşturuldu. Haftalık Plan ekranında görebilirsin.";
                if (uretici.YerlesmeyenDakika > 0)
                    mesaj += "\r\nGünlük sınıra sığmayan " + uretici.YerlesmeyenDakika +
                             " dk yerleştirilemedi, günlük saati artırabilirsin.";
                XtraMessageBox.Show(mesaj, "Plan hazır");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Plan oluşturulamadı");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
            }
        }
    }
}