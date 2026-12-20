using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class GrafikForm : XtraForm
    {
        private readonly IDenemeRepository repo = new SqliteDenemeRepository(Veritabani.BaglantiMetni);

        private ComboBoxEdit cmbSinav;
        private ChartControl chartNet;   // üstte: denemeler arası toplam net
        private ChartControl chartDers;  // altta: ders bazlı ortalama net

        public GrafikForm()
        {
            Text = "Grafikler";
            Width = 1000;
            Height = 750;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl { Dock = DockStyle.Top, Height = 45 };
            var lbl = new LabelControl { Text = "Sınav:", Location = new System.Drawing.Point(10, 15) };
            cmbSinav = new ComboBoxEdit { Location = new System.Drawing.Point(55, 12), Width = 80 };
            cmbSinav.Properties.Items.AddRange(new object[] { "TYT", "AYT" });
            cmbSinav.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            panel.Controls.AddRange(new Control[] { lbl, cmbSinav });

            chartNet = new ChartControl { Dock = DockStyle.Top, Height = 330 };
            chartDers = new ChartControl { Dock = DockStyle.Fill };

            Controls.Add(chartDers);
            Controls.Add(chartNet);
            Controls.Add(panel);
            panel.BringToFront();
            chartNet.BringToFront();
            chartDers.BringToFront();

            cmbSinav.SelectedIndexChanged += (s, e) => GrafikleriCiz();
            cmbSinav.SelectedIndex = 0;
        }

        private void GrafikleriCiz()
        {
            string sinav = cmbSinav.Text;

            // Veri katmanından modeller gelir; repository eskiden yeniye değil yeniden eskiye döner
            List<Deneme> denemeler;
            try
            {
                denemeler = (repo.Listele() ?? new List<Deneme>())
                     .Where(d => d != null && d.Tur == sinav)
                     .OrderBy(d => d.Tarih)
                     .ThenBy(d => d.Id)
                     .ToList();
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
                return;
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Geçersiz veri");
                return;
            }

            NetGelisiminiCiz(sinav, denemeler);
            DersOrtalamalariniCiz(sinav, denemeler);
        }

        private void NetGelisiminiCiz(string sinav, List<Deneme> denemeler)
        {
            chartNet.Series.Clear();
            chartNet.Titles.Clear();
            chartNet.Titles.Add(new ChartTitle { Text = sinav + " Toplam Net Gelişimi" });

            var cizgi = new Series("Toplam Net", ViewType.Line);
            cizgi.ArgumentScaleType = ScaleType.Qualitative;

            int sira = 1;
            foreach (var d in denemeler)
            {
                string etiket = string.IsNullOrWhiteSpace(d.Ad) ? sira + ". Deneme" : sira + ". " + d.Ad;
                cizgi.Points.Add(new SeriesPoint(etiket, d.ToplamNet));
                sira++;
            }
            cizgi.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            chartNet.Series.Add(cizgi);

            // Hedef çizgisi (Diagram, seri eklendikten sonra oluşur)
            var ayar = Veritabani.AyarOku();
            double hedef = sinav == "TYT" ? ayar.HedefTYT : ayar.HedefAYT;

            var diyagram = chartNet.Diagram as XYDiagram;
            if (diyagram != null)
            {
                diyagram.AxisY.ConstantLines.Clear();
                var hedefCizgisi = new ConstantLine("Hedef: " + hedef.ToString("0.##"), hedef);
                hedefCizgisi.Color = System.Drawing.Color.Red;
                hedefCizgisi.LineStyle.DashStyle = DevExpress.XtraCharts.DashStyle.Dash;
                hedefCizgisi.Title.Alignment = ConstantLineTitleAlignment.Far;
                diyagram.AxisY.ConstantLines.Add(hedefCizgisi);
                // Eksen hem verileri hem hedefi kapsasın
                double enYuksek = denemeler.Count > 0 ? denemeler.Max(d => d.ToplamNet) : 0;
                double ust = Math.Max(hedef, enYuksek) * 1.1;
                if (ust <= 0) ust = 100;
                diyagram.AxisY.WholeRange.SetMinMaxValues(0, ust);
                diyagram.AxisY.VisualRange.SetMinMaxValues(0, ust);
            }

            chartNet.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        }

        private void DersOrtalamalariniCiz(string sinav, List<Deneme> denemeler)
        {
            chartDers.Series.Clear();
            chartDers.Titles.Clear();
            chartDers.Titles.Add(new ChartTitle { Text = sinav + " Ders Bazlı Ortalama Net" });

            // Aynı adlı dersleri (örn. farklı alanlardaki Matematik) birleştirip ortalama al
            var ortalamalar = denemeler
                .Where(d => d.Sonuclar != null)
                .SelectMany(d => d.Sonuclar)
                .Where(s => s != null && s.Ders != null)
                .GroupBy(s => new
                {
                    s.Ders.Id,
                    s.Ders.Ad
                })
                .OrderBy(g => g.Key.Id)
                .Select(g => new
                {
                     Ders = g.Key.Ad,
                     Ortalama = g.Average(s => s.Net)
                });

            var cubuk = new Series("Ortalama Net", ViewType.Bar);
            cubuk.ArgumentScaleType = ScaleType.Qualitative;
            foreach (var o in ortalamalar)
                cubuk.Points.Add(new SeriesPoint(o.Ders, Math.Round(o.Ortalama, 2)));
            cubuk.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            chartDers.Series.Add(cubuk);
            chartDers.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        }
    }
}