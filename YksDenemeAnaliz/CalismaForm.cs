using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;

namespace YksDenemeAnaliz
{
    public class CalismaForm : XtraForm
    {
        // Combobox'ta görünen ders
        private class DersItem
        {
            public int Id;
            public string Metin;
            public override string ToString() { return Metin; }
        }

        private XtraTabControl sekmeler;

        // Çalışma sekmesi
        private ComboBoxEdit cmbDersC;
        private DateEdit dtTarihC;
        private SpinEdit spnSure;
        private LabelControl lblHafta;
        private GridControl gridC;
        private GridView viewC;

        // Görev sekmesi
        private ComboBoxEdit cmbDersG;
        private TextEdit txtGorev;
        private DateEdit dtSonTarih;
        private GridControl gridG;
        private GridView viewG;
        private bool yukleniyor;

        public CalismaForm()
        {
            Text = "Çalışma ve Görevler";
            Width = 950;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
            var sayfaC = new XtraTabPage { Text = "Çalışma Kayıtları" };
            var sayfaG = new XtraTabPage { Text = "Görevler" };
            sekmeler.TabPages.Add(sayfaC);
            sekmeler.TabPages.Add(sayfaG);
            Controls.Add(sekmeler);

            CalismaSekmesiniKur(sayfaC);
            GorevSekmesiniKur(sayfaG);

            DersleriDoldur(cmbDersC);
            DersleriDoldur(cmbDersG);
            CalismalariYukle();
            GorevleriYukle();
        }

        // ---------- Ortak yardımcılar ----------

        private DataTable Sorgula(string sql, params object[] ciftler)
        {
            var dt = new DataTable();
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    for (int i = 0; i < ciftler.Length; i += 2)
                        komut.Parameters.AddWithValue((string)ciftler[i], ciftler[i + 1]);
                    using (var o = komut.ExecuteReader()) dt.Load(o);
                }
            }
            return dt;
        }

        private void Calistir(string sql, params object[] ciftler)
        {
            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    for (int i = 0; i < ciftler.Length; i += 2)
                        komut.Parameters.AddWithValue((string)ciftler[i], ciftler[i + 1]);
                    komut.ExecuteNonQuery();
                }
            }
        }

        // Öğrencinin alanına ait dersleri (TYT + kendi AYT alanı) listeler
        private void DersleriDoldur(ComboBoxEdit cmb)
        {
            var ayar = Veritabani.AyarOku();
            var dt = Sorgula(
                "SELECT Id, Ad, SinavTuru, Alan FROM Dersler WHERE SinavTuru='TYT' OR Alan=@a ORDER BY SinavTuru, Id",
                "@a", ayar.Alan);
            cmb.Properties.Items.Clear();
            foreach (DataRow r in dt.Rows)
            {
                string metin = r["Ad"] + " (" + r["SinavTuru"] + ")";
                cmb.Properties.Items.Add(new DersItem { Id = Convert.ToInt32(r["Id"]), Metin = metin });
            }
            cmb.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            if (cmb.Properties.Items.Count > 0) cmb.SelectedIndex = 0;
        }

        private GridView GridOlustur(out GridControl grid, DockStyle dock)
        {
            grid = new GridControl { Dock = dock };
            var view = new GridView();
            grid.ViewCollection.Add(view);
            grid.MainView = view;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ColumnAutoWidth = true;
            return view;
        }

        // ---------- Çalışma sekmesi ----------

        private void CalismaSekmesiniKur(XtraTabPage sayfa)
        {
            var panel = new PanelControl { Dock = DockStyle.Top, Height = 85 };
            panel.Controls.Add(new LabelControl { Text = "Ders:", Location = new System.Drawing.Point(10, 15) });
            cmbDersC = new ComboBoxEdit { Location = new System.Drawing.Point(50, 12), Width = 170 };

            panel.Controls.Add(new LabelControl { Text = "Tarih:", Location = new System.Drawing.Point(240, 15) });
            dtTarihC = new DateEdit { Location = new System.Drawing.Point(280, 12), Width = 110 };
            dtTarihC.DateTime = DateTime.Today;

            panel.Controls.Add(new LabelControl { Text = "Süre (dk):", Location = new System.Drawing.Point(410, 15) });
            spnSure = new SpinEdit { Location = new System.Drawing.Point(470, 12), Width = 70 };
            spnSure.Properties.MinValue = 1; spnSure.Properties.MaxValue = 720;
            spnSure.Value = 60;

            var btnEkle = new SimpleButton { Text = "Ekle", Location = new System.Drawing.Point(560, 10), Width = 70 };
            var btnSil = new SimpleButton { Text = "Seçiliyi Sil", Location = new System.Drawing.Point(640, 10), Width = 90 };

            lblHafta = new LabelControl { Location = new System.Drawing.Point(10, 55) };
            lblHafta.Appearance.Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold);

            panel.Controls.AddRange(new Control[] { cmbDersC, dtTarihC, spnSure, btnEkle, btnSil, lblHafta });

            viewC = GridOlustur(out gridC, DockStyle.Fill);
            viewC.OptionsBehavior.Editable = false;

            sayfa.Controls.Add(gridC);
            sayfa.Controls.Add(panel);
            panel.BringToFront();
            gridC.BringToFront();

            btnEkle.Click += (s, e) =>
            {
                var ders = cmbDersC.SelectedItem as DersItem;
                if (ders == null) return;
                Calistir("INSERT INTO CalismaKayitlari (DersId, Tarih, SureDakika) VALUES (@d,@t,@s)",
                    "@d", ders.Id, "@t", dtTarihC.DateTime.ToString("yyyy-MM-dd"), "@s", (int)spnSure.Value);
                CalismalariYukle();
            };

            btnSil.Click += (s, e) =>
            {
                var satir = viewC.GetFocusedDataRow();
                if (satir == null) return;
                if (XtraMessageBox.Show("Seçili kayıt silinsin mi?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Calistir("DELETE FROM CalismaKayitlari WHERE Id=@id", "@id", Convert.ToInt32(satir["Id"]));
                CalismalariYukle();
            };
        }

        private void CalismalariYukle()
        {
            gridC.DataSource = Sorgula(
                "SELECT c.Id, c.Tarih, d.Ad AS Ders, d.SinavTuru AS Sınav, c.SureDakika AS [Süre (dk)] " +
                "FROM CalismaKayitlari c JOIN Dersler d ON d.Id = c.DersId " +
                "ORDER BY c.Tarih DESC, c.Id DESC");
            viewC.Columns["Id"].Visible = false;
            viewC.BestFitColumns();

            // Bu haftanın toplamı (Pazartesi'den bugüne)
            DateTime pazartesi = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            var t = Sorgula("SELECT IFNULL(SUM(SureDakika),0) AS Toplam FROM CalismaKayitlari WHERE Tarih >= @p",
                "@p", pazartesi.ToString("yyyy-MM-dd"));
            int dk = Convert.ToInt32(t.Rows[0]["Toplam"]);
            lblHafta.Text = "Bu hafta toplam: " + (dk / 60) + " saat " + (dk % 60) + " dk";
        }

        // ---------- Görev sekmesi ----------

        private void GorevSekmesiniKur(XtraTabPage sayfa)
        {
            var panel = new PanelControl { Dock = DockStyle.Top, Height = 85 };
            panel.Controls.Add(new LabelControl { Text = "Ders:", Location = new System.Drawing.Point(10, 15) });
            cmbDersG = new ComboBoxEdit { Location = new System.Drawing.Point(50, 12), Width = 170 };

            panel.Controls.Add(new LabelControl { Text = "Görev:", Location = new System.Drawing.Point(240, 15) });
            txtGorev = new TextEdit { Location = new System.Drawing.Point(285, 12), Width = 230 };

            panel.Controls.Add(new LabelControl { Text = "Son tarih:", Location = new System.Drawing.Point(530, 15) });
            dtSonTarih = new DateEdit { Location = new System.Drawing.Point(590, 12), Width = 110 };
            dtSonTarih.DateTime = DateTime.Today.AddDays(7);

            var btnEkle = new SimpleButton { Text = "Ekle", Location = new System.Drawing.Point(715, 10), Width = 70 };
            var btnSil = new SimpleButton { Text = "Seçiliyi Sil", Location = new System.Drawing.Point(795, 10), Width = 90 };

            panel.Controls.AddRange(new Control[] { cmbDersG, txtGorev, dtSonTarih, btnEkle, btnSil });

            viewG = GridOlustur(out gridG, DockStyle.Fill);

            // Tamamlandı sütunu: tıklayınca anında kaydedilen onay kutusu
            var chk = new RepositoryItemCheckEdit();
            gridG.RepositoryItems.Add(chk);
            chk.CheckedChanged += (s, e) => viewG.PostEditor();
            viewG.OptionsBehavior.EditorShowMode = DevExpress.Utils.EditorShowMode.MouseDown;
            viewG.CellValueChanged += GorevHucreDegisti;
            gridG.Tag = chk;

            sayfa.Controls.Add(gridG);
            sayfa.Controls.Add(panel);
            panel.BringToFront();
            gridG.BringToFront();

            btnEkle.Click += (s, e) =>
            {
                var ders = cmbDersG.SelectedItem as DersItem;
                if (ders == null || string.IsNullOrWhiteSpace(txtGorev.Text))
                {
                    XtraMessageBox.Show("Ders seç ve görev yaz.");
                    return;
                }
                Calistir("INSERT INTO Gorevler (DersId, Baslik, SonTarih, Tamamlandi) VALUES (@d,@b,@t,0)",
                    "@d", ders.Id, "@b", txtGorev.Text.Trim(), "@t", dtSonTarih.DateTime.ToString("yyyy-MM-dd"));
                txtGorev.Text = "";
                GorevleriYukle();
            };

            btnSil.Click += (s, e) =>
            {
                var satir = viewG.GetFocusedDataRow();
                if (satir == null) return;
                if (XtraMessageBox.Show("Seçili görev silinsin mi?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Calistir("DELETE FROM Gorevler WHERE Id=@id", "@id", Convert.ToInt32(satir["Id"]));
                GorevleriYukle();
            };
        }

        private void GorevleriYukle()
        {
            yukleniyor = true;
            var ham = Sorgula(
                "SELECT g.Id, d.Ad AS Ders, g.Baslik, g.SonTarih, g.Tamamlandi " +
                "FROM Gorevler g JOIN Dersler d ON d.Id = g.DersId " +
                "ORDER BY g.Tamamlandi, g.SonTarih");

            var tablo = new DataTable();
            tablo.Columns.Add("Id", typeof(int));
            tablo.Columns.Add("Ders", typeof(string));
            tablo.Columns.Add("Görev", typeof(string));
            tablo.Columns.Add("Son Tarih", typeof(string));
            tablo.Columns.Add("Tamamlandı", typeof(bool));
            foreach (DataRow r in ham.Rows)
                tablo.Rows.Add(r["Id"], r["Ders"], r["Baslik"], r["SonTarih"], Convert.ToInt32(r["Tamamlandi"]) == 1);

            gridG.DataSource = tablo;
            viewG.Columns["Id"].Visible = false;
            foreach (var ad in new[] { "Ders", "Görev", "Son Tarih" })
                viewG.Columns[ad].OptionsColumn.AllowEdit = false;
            viewG.Columns["Tamamlandı"].ColumnEdit = (RepositoryItemCheckEdit)gridG.Tag;
            viewG.BestFitColumns();
            yukleniyor = false;
        }

        private void GorevHucreDegisti(object sender, DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs e)
        {
            if (yukleniyor || e.Column.FieldName != "Tamamlandı") return;
            var satir = viewG.GetDataRow(e.RowHandle);
            bool bitti = Convert.ToBoolean(satir["Tamamlandı"]);
            Calistir("UPDATE Gorevler SET Tamamlandi=@t WHERE Id=@id",
                "@t", bitti ? 1 : 0, "@id", Convert.ToInt32(satir["Id"]));
        }
    }
}