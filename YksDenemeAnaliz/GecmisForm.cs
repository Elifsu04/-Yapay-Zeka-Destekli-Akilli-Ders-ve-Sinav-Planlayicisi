using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class GecmisForm : XtraForm
    {
        // Form SQL bilmez, yalnızca arayüzü (sözleşmeyi) bilir
        private readonly IDenemeRepository repo = new SqliteDenemeRepository(Veritabani.BaglantiMetni);

        private GridControl gridUst, gridAlt;
        private GridView viewUst, viewAlt;
        private List<Deneme> kayitlar = new List<Deneme>();

        public GecmisForm()
        {
            Text = "Kayıtlı Denemeler";
            Width = 900;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl { Dock = DockStyle.Top, Height = 45 };
            var btnAd = new SimpleButton { Text = "Adı Değiştir", Location = new System.Drawing.Point(10, 10), Width = 110 };
            var btnSil = new SimpleButton { Text = "Seçiliyi Sil", Location = new System.Drawing.Point(130, 10), Width = 110 };
            panel.Controls.AddRange(new Control[] { btnAd, btnSil });
            btnAd.Click += (s, e) => AdiDegistir();
            btnSil.Click += (s, e) => DenemeSil();

            gridUst = new GridControl { Dock = DockStyle.Top, Height = 280 };
            viewUst = new GridView();
            gridUst.ViewCollection.Add(viewUst);
            gridUst.MainView = viewUst;

            gridAlt = new GridControl { Dock = DockStyle.Fill };
            viewAlt = new GridView();
            gridAlt.ViewCollection.Add(viewAlt);
            gridAlt.MainView = viewAlt;

            viewUst.OptionsBehavior.Editable = false;
            viewAlt.OptionsBehavior.Editable = false;
            viewUst.OptionsView.ShowGroupPanel = false;
            viewAlt.OptionsView.ShowGroupPanel = false;
            viewUst.FocusedRowChanged += (s, e) => DetayGoster();

            Controls.Add(gridAlt);
            Controls.Add(gridUst);
            Controls.Add(panel);
            panel.BringToFront();
            gridUst.BringToFront();
            gridAlt.BringToFront();

            DenemeleriYukle();
        }

        // Tüm veri işlemleri tek yerden hata yönetimine girer
        private void Guvenli(Action islem)
        {
            try
            {
                islem();
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Geçersiz veri");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
            }
        }

        private void DenemeleriYukle()
        {
            Guvenli(() =>
            {
                kayitlar = repo.Listele();

                var dt = new DataTable();
                dt.Columns.Add("Id", typeof(int));
                dt.Columns.Add("Tarih", typeof(string));
                dt.Columns.Add("Sınav", typeof(string));
                dt.Columns.Add("Deneme Adı", typeof(string));
                dt.Columns.Add("Toplam Net", typeof(double));
                foreach (var d in kayitlar)
                    dt.Rows.Add(d.Id, d.Tarih.ToString("yyyy-MM-dd"), d.Tur, d.Ad, d.ToplamNet);

                gridUst.DataSource = dt;
                viewUst.Columns["Id"].Visible = false;
                viewUst.Columns["Toplam Net"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                viewUst.Columns["Toplam Net"].DisplayFormat.FormatString = "0.00";
                viewUst.BestFitColumns();
                DetayGoster();
            });
        }

        private void DetayGoster()
        {
            var satir = viewUst.GetFocusedDataRow();
            if (satir == null) { gridAlt.DataSource = null; return; }

            int id = Convert.ToInt32(satir["Id"]);
            var deneme = kayitlar.FirstOrDefault(x => x.Id == id);
            if (deneme == null) { gridAlt.DataSource = null; return; }

            var dt = new DataTable();
            dt.Columns.Add("Ders", typeof(string));
            dt.Columns.Add("Doğru", typeof(int));
            dt.Columns.Add("Yanlış", typeof(int));
            dt.Columns.Add("Boş", typeof(int));
            dt.Columns.Add("Net", typeof(double));
            foreach (var s in deneme.Sonuclar)
                dt.Rows.Add(s.Ders.Ad, s.Dogru, s.Yanlis, s.Bos, s.Net);

            gridAlt.DataSource = dt;
            viewAlt.Columns["Net"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            viewAlt.Columns["Net"].DisplayFormat.FormatString = "0.00";
            viewAlt.BestFitColumns();
        }

        private void AdiDegistir()
        {
            var satir = viewUst.GetFocusedDataRow();
            if (satir == null) return;

            string yeni = XtraInputBox.Show("Yeni deneme adı:", "Adı Değiştir", satir["Deneme Adı"].ToString());
            if (yeni == null) return;   // iptal edildi

            Guvenli(() =>
            {
                repo.AdGuncelle(Convert.ToInt32(satir["Id"]), yeni.Trim());
                DenemeleriYukle();
            });
        }

        private void DenemeSil()
        {
            var satir = viewUst.GetFocusedDataRow();
            if (satir == null) return;

            if (XtraMessageBox.Show("Seçili deneme ve ders sonuçları silinsin mi?", "Onay",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            Guvenli(() =>
            {
                repo.Sil(Convert.ToInt32(satir["Id"]));
                DenemeleriYukle();
            });
        }
    }
}