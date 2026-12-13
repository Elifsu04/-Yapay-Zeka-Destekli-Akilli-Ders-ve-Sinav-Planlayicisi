using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraExport.Helpers;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System;
using System.Data;
using System.Data.SQLite;
using System.Windows.Forms;

namespace YksDenemeAnaliz
{
    public partial class Form1 : RibbonForm
    {
        private ComboBoxEdit cmbSinav;
        private ComboBoxEdit cmbAlan;
        private TextEdit txtDenemeAdi;
        private SimpleButton btnKaydet;
        private PanelControl ustPanel;
        private GridControl gridDenemeler;
        private GridView gridView;
        private DataTable tablo;
        private LabelControl lblToplam;
        private SimpleButton btnGecmis;
        private SimpleButton btnGrafik;
        private SimpleButton btnAyarlar;
        private SimpleButton btnOneri;
        private SimpleButton btnCalisma;
        private SimpleButton btnTakvim;
        private void ToplamGuncelle()
        {
            double toplam = 0;
            if (tablo != null)
                foreach (DataRow r in tablo.Rows) toplam += Convert.ToDouble(r["Net"]);
            lblToplam.Text = "Toplam Net: " + toplam.ToString("0.00");
        }
        public Form1()
        {
            InitializeComponent();
            ArayuzuKur();
        }

        private void ArayuzuKur()
        {
            this.Text = "YKS Deneme Analiz";

            // Üst panel
            ustPanel = new PanelControl();
            ustPanel.Dock = DockStyle.Top;
            ustPanel.Height = 60;

            var lblSinav = new LabelControl { Text = "Sınav:", Location = new System.Drawing.Point(10, 20) };
            cmbSinav = new ComboBoxEdit { Location = new System.Drawing.Point(55, 17), Width = 80 };
            cmbSinav.Properties.Items.AddRange(new object[] { "TYT", "AYT" });
            cmbSinav.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            var lblAlan = new LabelControl { Text = "Alan:", Location = new System.Drawing.Point(150, 20) };
            cmbAlan = new ComboBoxEdit { Location = new System.Drawing.Point(185, 17), Width = 110 };
            cmbAlan.Properties.Items.AddRange(new object[] { "Sayısal", "Eşit Ağırlık", "Sözel" });
            cmbAlan.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            cmbAlan.Enabled = false;

            var lblAd = new LabelControl { Text = "Deneme adı:", Location = new System.Drawing.Point(310, 20) };
            txtDenemeAdi = new TextEdit { Location = new System.Drawing.Point(385, 17), Width = 150 };

            btnKaydet = new SimpleButton { Text = "Kaydet", Location = new System.Drawing.Point(550, 15), Width = 80 };
            lblToplam = new LabelControl { Text = "Toplam Net: 0,00", Location = new System.Drawing.Point(660, 20) };
            lblToplam.Appearance.Font = new System.Drawing.Font("Segoe UI", 11, System.Drawing.FontStyle.Bold);
            btnGecmis = new SimpleButton { Text = "Geçmiş Denemeler", Location = new System.Drawing.Point(830, 15), Width = 120 };
            btnGecmis.Click += (s, e) => new GecmisForm().ShowDialog(this);
            btnGrafik = new SimpleButton { Text = "Grafikler", Location = new System.Drawing.Point(960, 15), Width = 100 };
            btnGrafik.Click += (s, e) => new GrafikForm().ShowDialog(this);
            btnAyarlar = new SimpleButton { Text = "Ayarlar", Location = new System.Drawing.Point(1070, 15), Width = 90 };
            btnAyarlar.Click += (s, e) => new AyarlarForm().ShowDialog(this);
            btnOneri = new SimpleButton { Text = "Öneriler", Location = new System.Drawing.Point(1170, 15), Width = 90 };
            btnOneri.Click += (s, e) => new OneriForm().ShowDialog(this);
            btnCalisma = new SimpleButton { Text = "Çalışma/Görev", Location = new System.Drawing.Point(1270, 15), Width = 110 };
            btnCalisma.Click += (s, e) => new CalismaForm().ShowDialog(this);
            btnTakvim = new SimpleButton { Text = "Haftalık Plan", Location = new System.Drawing.Point(1390, 15), Width = 100 };
            btnTakvim.Click += (s, e) => new TakvimForm().ShowDialog(this);
            ustPanel.Controls.AddRange(new Control[] { lblSinav, cmbSinav, lblAlan, cmbAlan, lblAd, txtDenemeAdi, btnKaydet, lblToplam, btnGecmis, btnGrafik, btnAyarlar, btnOneri, btnCalisma, btnTakvim});

            // Grid
            gridDenemeler = new GridControl { Dock = DockStyle.Fill };
            gridView = new GridView(gridDenemeler);
            gridDenemeler.MainView = gridView;
            gridDenemeler.ViewCollection.Add(gridView);

            // Önce Fill olanı, sonra Top olanı ekle ki düzen doğru otursun
            this.Controls.Add(gridDenemeler);
            this.Controls.Add(ustPanel);
            ustPanel.BringToFront();
            gridDenemeler.BringToFront();

            // Olaylar
            cmbSinav.SelectedIndexChanged += CmbSinav_Degisti;
            cmbAlan.SelectedIndexChanged += (s, e) => DersleriYukle();
            btnKaydet.Click += BtnKaydet_Click;
            gridView.CellValueChanged += GridView_CellValueChanged;
            gridView.OptionsBehavior.EditorShowMode = DevExpress.Utils.EditorShowMode.MouseDownFocused;
            gridView.ShownEditor += (s, e) =>
            {
                var te = gridView.ActiveEditor as TextEdit;
                if (te != null)
                {
                    te.SelectAll();
                    te.EditValueChanged -= Editor_DegerDegisti;
                    te.EditValueChanged += Editor_DegerDegisti;
                }
            };
            cmbSinav.SelectedIndex = 0;
        }
        private void Editor_DegerDegisti(object sender, EventArgs e)
        {
            var te = sender as TextEdit;
            if (te == null) return;
            int deger;
            if (string.IsNullOrWhiteSpace(te.Text) || !int.TryParse(te.Text, out deger)) return;
            gridView.PostEditor();
        }

        private void CmbSinav_Degisti(object sender, EventArgs e)
        {
            bool ayt = cmbSinav.Text == "AYT";
            cmbAlan.Enabled = ayt;
            if (ayt && cmbAlan.SelectedIndex < 0) cmbAlan.SelectedIndex = 0;
            DersleriYukle();
        }

        private void DersleriYukle()
        {
            string sinav = cmbSinav.Text;
            string alan = sinav == "TYT" ? "Ortak" : cmbAlan.Text;
            if (string.IsNullOrEmpty(alan)) return;

            tablo = new DataTable();
            tablo.Columns.Add("DersId", typeof(int));
            tablo.Columns.Add("Ders", typeof(string));
            tablo.Columns.Add("Soru", typeof(int));
            tablo.Columns.Add("Doğru", typeof(int));
            tablo.Columns.Add("Yanlış", typeof(int));
            tablo.Columns.Add("Boş", typeof(int));
            tablo.Columns.Add("Net", typeof(double));
            tablo.Columns["Doğru"].DefaultValue = 0;
            tablo.Columns["Yanlış"].DefaultValue = 0;
            tablo.Columns["Doğru"].AllowDBNull = false;
            tablo.Columns["Yanlış"].AllowDBNull = false;

            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                string sql = "SELECT Id, Ad, SoruSayisi FROM Dersler WHERE SinavTuru=@s AND Alan=@a ORDER BY Id";
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@s", sinav);
                    komut.Parameters.AddWithValue("@a", alan);
                    using (var okuyucu = komut.ExecuteReader())
                    {
                        while (okuyucu.Read())
                        {
                            int soru = okuyucu.GetInt32(2);
                            tablo.Rows.Add(okuyucu.GetInt32(0), okuyucu.GetString(1), soru, 0, 0, 0, 0.0);
                        }
                    }
                }
            }

            gridDenemeler.DataSource = tablo;
            gridView.Columns["DersId"].Visible = false;
            gridView.Columns["Ders"].OptionsColumn.AllowEdit = false;
            gridView.Columns["Soru"].OptionsColumn.AllowEdit = false;
            gridView.Columns["Boş"].OptionsColumn.AllowEdit = false;
            gridView.Columns["Net"].OptionsColumn.AllowEdit = false;
            gridView.Columns["Net"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            gridView.Columns["Net"].DisplayFormat.FormatString = "0.00";
            gridView.OptionsView.ShowColumnHeaders = true;
            gridView.OptionsView.ShowGroupPanel = false;
            gridView.OptionsView.ColumnAutoWidth = true;
            gridView.Columns["Soru"].Caption = "Soru";
            gridView.Columns["Doğru"].Caption = "Doğru";
            gridView.Columns["Yanlış"].Caption = "Yanlış";
            gridView.BestFitColumns();
            ToplamGuncelle();
        }

        private void GridView_CellValueChanged(object sender, DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs e)
        {
            if (e.Column.FieldName != "Doğru" && e.Column.FieldName != "Yanlış") return;

            var satir = gridView.GetDataRow(e.RowHandle);
            int soru = Convert.ToInt32(satir["Soru"]);
            int dogru = satir["Doğru"] == DBNull.Value ? 0 : Convert.ToInt32(satir["Doğru"]);
            int yanlis = satir["Yanlış"] == DBNull.Value ? 0 : Convert.ToInt32(satir["Yanlış"]);

            if (dogru + yanlis > soru)
            {
                XtraMessageBox.Show("Doğru + Yanlış, soru sayısını geçemez (" + soru + ").");
                satir["Doğru"] = 0;
                satir["Yanlış"] = 0;
                dogru = 0; yanlis = 0;
            }

            satir["Boş"] = soru - dogru - yanlis;
            satir["Net"] = Veritabani.NetHesapla(dogru, yanlis);
            ToplamGuncelle();
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (tablo == null || tablo.Rows.Count == 0) return;

            double toplamNet = 0;
            foreach (DataRow r in tablo.Rows) toplamNet += Convert.ToDouble(r["Net"]);

            using (var baglanti = new SQLiteConnection(Veritabani.BaglantiMetni))
            {
                baglanti.Open();
                using (var islem = baglanti.BeginTransaction())
                {
                    long denemeId;
                    string sql1 = "INSERT INTO Denemeler (Tarih, SinavTuru, DenemeAdi, ToplamNet) VALUES (@t,@s,@ad,@n); SELECT last_insert_rowid();";
                    using (var k1 = new SQLiteCommand(sql1, baglanti, islem))
                    {
                        k1.Parameters.AddWithValue("@t", DateTime.Now.ToString("yyyy-MM-dd"));
                        k1.Parameters.AddWithValue("@s", cmbSinav.Text);
                        k1.Parameters.AddWithValue("@ad", txtDenemeAdi.Text);
                        k1.Parameters.AddWithValue("@n", toplamNet);
                        denemeId = (long)k1.ExecuteScalar();
                    }

                    foreach (DataRow r in tablo.Rows)
                    {
                        string sql2 = "INSERT INTO DenemeSonuclari (DenemeId, DersId, Dogru, Yanlis, Bos, Net) VALUES (@d,@ders,@do,@ya,@bo,@ne)";
                        using (var k2 = new SQLiteCommand(sql2, baglanti, islem))
                        {
                            k2.Parameters.AddWithValue("@d", denemeId);
                            k2.Parameters.AddWithValue("@ders", r["DersId"]);
                            k2.Parameters.AddWithValue("@do", r["Doğru"]);
                            k2.Parameters.AddWithValue("@ya", r["Yanlış"]);
                            k2.Parameters.AddWithValue("@bo", Convert.ToInt32(r["Soru"]) - Convert.ToInt32(r["Doğru"]) - Convert.ToInt32(r["Yanlış"]));
                            k2.Parameters.AddWithValue("@ne", r["Net"]);
                            k2.ExecuteNonQuery();
                        }
                    }
                    islem.Commit();
                }
            }

            XtraMessageBox.Show("Deneme kaydedildi. Toplam net: " + toplamNet.ToString("0.00"));
            txtDenemeAdi.Text = "";
            DersleriYukle();
        }
    }
}