using System;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;

namespace YksDenemeAnaliz
{
    public class GrafikForm : XtraForm
    {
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

        private DataTable Sorgula(string sql, string sinav)
        {
            var dt = new DataTable();
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@s", sinav);
                    using (var okuyucu = komut.ExecuteReader()) dt.Load(okuyucu);
                }
            }
            return dt;
        }

        private void GrafikleriCiz()
        {
            string sinav = cmbSinav.Text;

            // 1) Çizgi grafik: her denemenin toplam neti
            var denemeler = Sorgula(
                "SELECT Id, Tarih, DenemeAdi, ToplamNet FROM Denemeler WHERE SinavTuru=@s ORDER BY Id", sinav);

            chartNet.Series.Clear();
            chartNet.Titles.Clear();
            chartNet.Titles.Add(new ChartTitle { Text = sinav + " Toplam Net Gelişimi" });

            var cizgi = new Series("Toplam Net", ViewType.Line);
            cizgi.ArgumentScaleType = ScaleType.Qualitative;
           
            cizgi.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            chartNet.Series.Add(cizgi);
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
            }
            int sira = 1;
            foreach (DataRow r in denemeler.Rows)
            {
                string ad = r["DenemeAdi"].ToString();
                string etiket = string.IsNullOrWhiteSpace(ad) ? sira + ". Deneme" : sira + ". " + ad;
                cizgi.Points.Add(new SeriesPoint(etiket, Convert.ToDouble(r["ToplamNet"])));
                sira++;
            }

            chartNet.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;

            // 2) Çubuk grafik: derslerin ortalama neti
            var dersler = Sorgula(
                "SELECT d.Ad AS Ders, AVG(r.Net) AS Ortalama " +
                "FROM DenemeSonuclari r " +
                "JOIN Dersler d ON d.Id = r.DersId " +
                "JOIN Denemeler n ON n.Id = r.DenemeId " +
                "WHERE n.SinavTuru=@s GROUP BY d.Ad ORDER BY MIN(d.Id)", sinav);

            chartDers.Series.Clear();
            chartDers.Titles.Clear();
            chartDers.Titles.Add(new ChartTitle { Text = sinav + " Ders Bazlı Ortalama Net" });

            var cubuk = new Series("Ortalama Net", ViewType.Bar);
            cubuk.ArgumentScaleType = ScaleType.Qualitative;
            foreach (DataRow r in dersler.Rows)
            cubuk.Points.Add(new SeriesPoint(r["Ders"].ToString(), Math.Round(Convert.ToDouble(r["Ortalama"]), 2)));
            cubuk.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            chartDers.Series.Add(cubuk);
            chartDers.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        }
    }
}