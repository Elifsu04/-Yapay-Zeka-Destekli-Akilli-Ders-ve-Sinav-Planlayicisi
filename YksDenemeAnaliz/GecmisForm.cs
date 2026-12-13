using System;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace YksDenemeAnaliz
{
    public class GecmisForm : XtraForm
    {
        private GridControl gridUst, gridAlt;
        private GridView viewUst, viewAlt;

        public GecmisForm()
        {
            Text = "Kayıtlı Denemeler";
            Width = 900;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            gridUst = new GridControl { Dock = DockStyle.Top, Height = 280 };
            viewUst = new GridView();
            gridUst.ViewCollection.Add(viewUst);
            gridUst.MainView = viewUst;

            gridAlt = new GridControl { Dock = DockStyle.Fill };
            viewAlt = new GridView();
            gridAlt.ViewCollection.Add(viewAlt);
            gridAlt.MainView = viewAlt;

            Controls.Add(gridAlt);
            Controls.Add(gridUst);
            gridUst.BringToFront();
            gridAlt.BringToFront();

            viewUst.OptionsBehavior.Editable = false;
            viewAlt.OptionsBehavior.Editable = false;
            viewUst.OptionsView.ShowGroupPanel = false;
            viewAlt.OptionsView.ShowGroupPanel = false;
            viewUst.FocusedRowChanged += (s, e) => DetayYukle();

            DenemeleriYukle();
        }

        private DataTable Sorgula(string sql, int? id = null)
        {
            var dt = new DataTable();
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    if (id.HasValue) komut.Parameters.AddWithValue("@id", id.Value);
                    using (var okuyucu = komut.ExecuteReader()) dt.Load(okuyucu);
                }
            }
            return dt;
        }

        private void DenemeleriYukle()
        {
            gridUst.DataSource = Sorgula(
                "SELECT Id, Tarih, SinavTuru AS Sınav, DenemeAdi AS [Deneme Adı], ToplamNet AS [Toplam Net] " +
                "FROM Denemeler ORDER BY Id DESC");
            viewUst.Columns["Id"].Visible = false;
            viewUst.Columns["Toplam Net"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            viewUst.Columns["Toplam Net"].DisplayFormat.FormatString = "0.00";
            viewUst.BestFitColumns();
            DetayYukle();
        }

        private void DetayYukle()
        {
            var satir = viewUst.GetFocusedDataRow();
            if (satir == null) { gridAlt.DataSource = null; return; }

            gridAlt.DataSource = Sorgula(
                "SELECT d.Ad AS Ders, r.Dogru AS Doğru, r.Yanlis AS Yanlış, r.Bos AS Boş, r.Net " +
                "FROM DenemeSonuclari r JOIN Dersler d ON d.Id = r.DersId " +
                "WHERE r.DenemeId = @id ORDER BY r.Id",
                Convert.ToInt32(satir["Id"]));
            viewAlt.Columns["Net"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            viewAlt.Columns["Net"].DisplayFormat.FormatString = "0.00";
            viewAlt.BestFitColumns();
        }
    }
}