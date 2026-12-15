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
        private ComboBoxEdit cmbSinav;
        private SpinEdit spnSaat;
        private SpinEdit spnGun;
        private SimpleButton btnPlan;
        private LabelControl lblBilgi;
        private GridControl grid;
        private GridView view;
        private MemoEdit memo;

        private readonly IDenemeRepository repo = new SqliteDenemeRepository(Veritabani.BaglantiMetni);
        private readonly IPlanRepository planRepo = new SqlitePlanRepository(Veritabani.BaglantiMetni);

        // Plan üretiminde kullanılan ders ağırlıkları (DersId -> ağırlık)
        private readonly Dictionary<int, double> sonAgirlik = new Dictionary<int, double>();

        // Çok biçimlilik: hepsi IOneriMotoru, form hangisinin ne yaptığını bilmiyor
        private readonly List<IOneriMotoru> motorlar = new List<IOneriMotoru>
        {
            new KuralTabanliOneri(),
            new MlNetTahmin()
        };

        // Bir dersin denemelerdeki sonuçları
        private class DersVerisi
        {
            public int Id;
            public string Ad;
            public int SoruSayisi;
            public List<double> Netler = new List<double>();
            public List<int> Dogrular = new List<int>();
            public List<int> Yanlislar = new List<int>();
        }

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
            string sinav = cmbSinav.Text;
            var ayar = Veritabani.AyarOku();
            string alan = sinav == "TYT" ? "Ortak" : ayar.Alan;
            double hedefToplam = sinav == "TYT" ? ayar.HedefTYT : ayar.HedefAYT;

            int kalanGun = (int)Math.Ceiling((ayar.SinavTarihi.Date - DateTime.Today).TotalDays);
            lblBilgi.Text = "YKS'ye " + Math.Max(kalanGun, 0) + " gün (" + Math.Max(kalanGun / 7, 0) +
                            " hafta) kaldı  |  Hedef " + sinav + " neti: " + hedefToplam.ToString("0.##");

            // 1) Veriyi oku: dersleri ve denemelerdeki sonuçlarını
            var dersler = new Dictionary<int, DersVerisi>();
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();

                using (var k = new SQLiteCommand(
                    "SELECT Id, Ad, SoruSayisi FROM Dersler WHERE SinavTuru=@s AND Alan=@a ORDER BY Id", baglanti))
                {
                    k.Parameters.AddWithValue("@s", sinav);
                    k.Parameters.AddWithValue("@a", alan);
                    using (var o = k.ExecuteReader())
                        while (o.Read())
                            dersler[o.GetInt32(0)] = new DersVerisi
                            {
                                Id = o.GetInt32(0),
                                Ad = o.GetString(1),
                                SoruSayisi = o.GetInt32(2)
                            };
                }

                string sql = "SELECT r.DersId, r.Dogru, r.Yanlis, r.Net FROM DenemeSonuclari r " +
                             "JOIN Denemeler n ON n.Id = r.DenemeId " +
                             "WHERE n.SinavTuru=@s ORDER BY r.DenemeId";
                using (var k = new SQLiteCommand(sql, baglanti))
                {
                    k.Parameters.AddWithValue("@s", sinav);
                    using (var o = k.ExecuteReader())
                        while (o.Read())
                        {
                            DersVerisi d;
                            if (!dersler.TryGetValue(o.GetInt32(0), out d)) continue;
                            d.Dogrular.Add(o.GetInt32(1));
                            d.Yanlislar.Add(o.GetInt32(2));
                            d.Netler.Add(o.GetDouble(3));
                        }
                }
            }

            int toplamSoru = dersler.Values.Sum(d => d.SoruSayisi);
            if (toplamSoru == 0) return;

            // 2) Her ders için analiz
            var tablo = new DataTable();
            tablo.Columns.Add("Ders", typeof(string));
            tablo.Columns.Add("Son 3 Ort.", typeof(double));
            tablo.Columns.Add("Hedef", typeof(double));
            tablo.Columns.Add("Fark", typeof(double));
            tablo.Columns.Add("Durum", typeof(string));
            tablo.Columns.Add("Öneri", typeof(string));
            tablo.Columns.Add("Haftalık Saat", typeof(double));

            var agirliklar = new Dictionary<string, double>();
            var satirlar = new List<object[]>();

            foreach (var d in dersler.Values)
            {
                double hedefDers = hedefToplam * d.SoruSayisi / toplamSoru;

                if (d.Netler.Count == 0)
                {
                    satirlar.Add(new object[] { d.Ad, 0.0, Math.Round(hedefDers, 2), Math.Round(hedefDers, 2),
                        "Veri yok", "Bu dersten henüz deneme girilmedi.", 0.0 });
                    agirliklar[d.Ad] = hedefDers;
                    continue;
                }

                var son = d.Netler.Skip(Math.Max(0, d.Netler.Count - 3)).ToList();
                double ort = son.Average();
                double fark = hedefDers - ort;

                double trend = son.Count >= 2 ? son.Last() - son.First() : 0;
                bool geriliyor = trend < -0.5;

                int sonD = d.Dogrular.Skip(Math.Max(0, d.Dogrular.Count - 3)).Sum();
                int sonY = d.Yanlislar.Skip(Math.Max(0, d.Yanlislar.Count - 3)).Sum();
                double yanlisOrani = (sonD + sonY) > 0 ? (double)sonY / (sonD + sonY) : 0;
                bool dikkat = yanlisOrani > 0.30 && sonY >= 3;

                string durum, oneri;
                if (fark <= 0) { durum = "Hedefte"; oneri = "Seviyeni koru, haftada bir tekrar yeterli."; }
                else if (fark < hedefDers * 0.15) { durum = "Hedefe yakın"; oneri = "Konu eksiklerini tespit edip kısa tekrar yap."; }
                else { durum = "Öncelikli"; oneri = "Konu eksiğini kapat, ardından soru çözümüne ağırlık ver."; }

                if (geriliyor) { durum += " / Gerileyen"; oneri += " Netin düşüyor, son denemedeki yanlışlarını incele."; }
                if (dikkat) oneri += " Yanlış oranın %" + (yanlisOrani * 100).ToString("0") +
                                     ": bilgi değil dikkat hatası olabilir, emin olmadığın soruyu boş bırak.";

                double agirlik = Math.Max(fark, 0.2) * (geriliyor ? 1.5 : 1.0);
                agirliklar[d.Ad] = agirlik;

                satirlar.Add(new object[] { d.Ad, Math.Round(ort, 2), Math.Round(hedefDers, 2),
                    Math.Round(fark, 2), durum, oneri, 0.0 });
            }

            // Plan üreticisi için DersId -> ağırlık
            sonAgirlik.Clear();
            foreach (var d in dersler.Values) sonAgirlik[d.Id] = agirliklar[d.Ad];

            // 3) Haftalık saati ağırlığa göre dağıt
            double toplamAgirlik = agirliklar.Values.Sum();
            double haftalikSaat = (double)spnSaat.Value;
            foreach (var s in satirlar)
            {
                string ad = (string)s[0];
                s[6] = Math.Round(haftalikSaat * agirliklar[ad] / toplamAgirlik, 1);
                tablo.Rows.Add(s);
            }

            var gorunum = tablo.DefaultView;
            gorunum.Sort = "[Haftalık Saat] DESC";
            grid.DataSource = gorunum;
            view.BestFitColumns();
            view.Columns["Ders"].Width = 110;
            view.Columns["Durum"].Width = 130;
            view.Columns["Haftalık Saat"].Width = 90;
            view.Columns["Öneri"].Width = 450;

            YorumlariGoster(sinav, hedefToplam);
        }

        private void YorumlariGoster(string sinav, double hedef)
        {
            try
            {
                // Listele() yeniden eskiye döner, motorlar eskiden yeniye bekliyor
                var denemeler = repo.Listele().Where(d => d.Tur == sinav).Reverse().ToList();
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