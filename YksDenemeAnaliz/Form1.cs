
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Windows.Forms;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.AI;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public partial class Form1 : RibbonForm
    {
        private ComboBoxEdit cmbSinav;
        private ComboBoxEdit cmbAlan;
        private TextEdit txtDenemeAdi;
        private SimpleButton btnKaydet;
        private PanelControl ustPanel;
        private PanelControl anaPanel;
        private GridControl gridDenemeler;
        private GridView gridView;
        private DataTable tablo;

        private readonly IDenemeRepository repo =
            new SqliteDenemeRepository(Veritabani.BaglantiMetni);

        private System.Collections.Generic.List<Ders> mevcutDersler;
        private LabelControl lblToplam;
        private bool kayitDevamEdiyor;
        private DashboardControl dashboard;
        private readonly ICalismaRepository calismaRepo =
            new SqliteCalismaRepository(Veritabani.BaglantiMetni);


        public Form1()
        {
            InitializeComponent();

            ribbonControl1.Minimized = false;

            ArayuzuKur();

            ribbonPage1.Text = "YKS SMART";

            // Eski Ribbon gruplarını kaldır
            ribbonPage1.Groups.Clear();

            // Tek bir grup oluştur
            ribbonPageGroup1 = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            ribbonPageGroup1.Text = "Ekranlar";

            ribbonPage1.Groups.Add(ribbonPageGroup1);


            // Dashboard oluştur
            dashboard = new DashboardControl(repo, calismaRepo)
            {
                Dock = DockStyle.Fill
            };

            Controls.Add(dashboard);
            dashboard.BringToFront();

            // İlk açılışta Dashboard görünsün
            anaPanel.Visible = false;

            RibbonDugmeEkle("Dashboard", DashboardGoster);

            RibbonDugmeEkle("Deneme Ekle", DenemeEkraniGoster);

            RibbonDugmeEkle("Geçmiş Denemeler",
                () => new GecmisForm().ShowDialog(this));

            RibbonDugmeEkle("Çalışma/Görev", () =>
            {
                using (var form = new CalismaForm())
                {
                    form.ShowDialog(this);
                }

                // Çalışma ekranından dönünce Dashboard'u yenile
                dashboard.VerileriYukle();
            });

            RibbonDugmeEkle("Öneriler",
                () => new OneriForm().ShowDialog(this));


            RibbonDugmeEkle("Haftalık Plan",
                () => new TakvimForm().ShowDialog(this));

            RibbonDugmeEkle("Ayarlar",
                () => new AyarlarForm().ShowDialog(this));

            RibbonDugmeEkle("AI Asistan",
                () => new GeminiSohbetForm(repo, calismaRepo).ShowDialog(this));
        }


        private void DashboardGoster()
        {
            anaPanel.Visible = false;
            dashboard.Visible = true;
            dashboard.VerileriYukle();
            dashboard.BringToFront();
        }

        private void DenemeEkraniGoster()
        {
            dashboard.Visible = false;
            anaPanel.Visible = true;
            anaPanel.BringToFront();
        }


        private void ArayuzuKur()
        {
            Text = "YKS Deneme Analiz";
            MinimumSize = new System.Drawing.Size(900, 550);

            // Ana içerik paneli
            anaPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            // Üst panel
            ustPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 65
            };

            var lblSinav = new LabelControl
            {
                Text = "Sınav:",
                Location = new System.Drawing.Point(10, 23)
            };

            cmbSinav = new ComboBoxEdit
            {
                Location = new System.Drawing.Point(55, 20),
                Width = 80
            };

            cmbSinav.Properties.Items.AddRange(
                new object[] { "TYT", "AYT" });

            cmbSinav.Properties.TextEditStyle =
                DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            var lblAlan = new LabelControl
            {
                Text = "Alan:",
                Location = new System.Drawing.Point(150, 23)
            };

            cmbAlan = new ComboBoxEdit
            {
                Location = new System.Drawing.Point(185, 20),
                Width = 110,
                Enabled = false
            };

            cmbAlan.Properties.Items.AddRange(
                new object[] { "Sayısal", "Eşit Ağırlık", "Sözel" });

            cmbAlan.Properties.TextEditStyle =
                DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            var lblAd = new LabelControl
            {
                Text = "Deneme adı:",
                Location = new System.Drawing.Point(310, 23)
            };

            txtDenemeAdi = new TextEdit
            {
                Location = new System.Drawing.Point(385, 20),
                Width = 150
            };

            btnKaydet = new SimpleButton
            {
                Text = "Kaydet",
                Location = new System.Drawing.Point(550, 18),
                Width = 80
            };

            lblToplam = new LabelControl
            {
                Text = "Toplam Net: 0,00",
                Location = new System.Drawing.Point(660, 23)
            };

            lblToplam.Appearance.Font =
                new System.Drawing.Font(
                    "Segoe UI", 11, System.Drawing.FontStyle.Bold);

            ustPanel.Controls.AddRange(new Control[]
            {
        lblSinav,
        cmbSinav,
        lblAlan,
        cmbAlan,
        lblAd,
        txtDenemeAdi,
        btnKaydet,
        lblToplam
            });

            // Ders sonuçları tablosu
            gridDenemeler = new GridControl
            {
                Dock = DockStyle.Fill
            };

            gridView = new GridView(gridDenemeler);

            gridDenemeler.MainView = gridView;
            gridDenemeler.ViewCollection.Add(gridView);

            // Üst panel sabit yükseklikte
            ustPanel.Dock = DockStyle.Top;
            ustPanel.Height = 65;

            // Grid otomatik Dock kullanmayacak
            gridDenemeler.Dock = DockStyle.None;
            gridDenemeler.Location = new System.Drawing.Point(0, 65);
            gridDenemeler.Anchor =
                AnchorStyles.Top |
                AnchorStyles.Bottom |
                AnchorStyles.Left |
                AnchorStyles.Right;

            anaPanel.Controls.Add(gridDenemeler);
            anaPanel.Controls.Add(ustPanel);

            Controls.Add(anaPanel);

            anaPanel.Resize += (s, e) =>
            {
                gridDenemeler.Location = new System.Drawing.Point(0, 65);
                gridDenemeler.Size = new System.Drawing.Size(
                    anaPanel.ClientSize.Width,
                    Math.Max(0, anaPanel.ClientSize.Height - 65));
            };

            anaPanel.PerformLayout();

            // Olay bağlantıları
            cmbSinav.SelectedIndexChanged += CmbSinav_Degisti;

            cmbAlan.SelectedIndexChanged += (s, e) =>
            {
                if (cmbSinav.Text == "AYT")
                    DersleriYukle();
            };

            btnKaydet.Click += BtnKaydet_Click;

            gridView.CellValueChanged += GridView_CellValueChanged;

            gridView.OptionsBehavior.EditorShowMode =
                DevExpress.Utils.EditorShowMode.MouseDownFocused;

            gridView.OptionsView.ShowGroupPanel = false;
            gridView.OptionsView.ShowColumnHeaders = true;
            gridView.OptionsView.ColumnAutoWidth = true;

            cmbSinav.SelectedIndex = 0;

            anaPanel.PerformLayout();
        }



        private void ToplamGuncelle()
        {
            double toplam = 0;

            if (tablo != null)
            {
                foreach (DataRow r in tablo.Rows)
                {
                    if (r["Net"] != DBNull.Value)
                        toplam += Convert.ToDouble(r["Net"]);
                }
            }

            lblToplam.Text =
                "Toplam Net: " + toplam.ToString("0.00");
        }

        private void CmbSinav_Degisti(object sender, EventArgs e)
        {
            bool ayt = cmbSinav.Text == "AYT";

            cmbAlan.Enabled = ayt;

            if (ayt)
            {
                if (cmbAlan.SelectedIndex < 0)
                    cmbAlan.SelectedIndex = 0;

                DersleriYukle();
            }
            else
            {
                DersleriYukle();
            }
        }

        private void DersleriYukle()
        {
            string sinav = cmbSinav.Text;

            string alan = sinav == "TYT"
                ? "Ortak"
                : cmbAlan.Text;

            if (string.IsNullOrWhiteSpace(alan))
                return;

            try
            {
                mevcutDersler = repo.DersleriGetir(sinav, alan);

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

                foreach (var ders in mevcutDersler)
                {
                    tablo.Rows.Add(
                        ders.Id,
                        ders.Ad,
                        ders.SoruSayisi,
                        0,
                        0,
                        ders.SoruSayisi,
                        0.0);
                }

                gridDenemeler.BeginUpdate();

                try
                {
                    gridDenemeler.DataSource = null;
                    gridDenemeler.DataSource = tablo;

                    gridView.ClearColumnsFilter();
                    gridView.ActiveFilter.Clear();
                    gridView.ClearSorting();

                    gridView.OptionsView.ShowColumnHeaders = true;
                    gridView.ColumnPanelRowHeight = 35;
                    gridView.OptionsView.ShowIndicator = false;
                    gridView.OptionsView.ShowHorizontalLines =
                        DevExpress.Utils.DefaultBoolean.True;
                    gridView.OptionsView.ShowGroupPanel = false;
                    gridView.OptionsView.ColumnAutoWidth = true;

                    gridView.Columns["DersId"].Visible = false;

                    gridView.Columns["Ders"].Caption = "Ders";
                    gridView.Columns["Soru"].Caption = "Soru Sayısı";
                    gridView.Columns["Doğru"].Caption = "Doğru";
                    gridView.Columns["Yanlış"].Caption = "Yanlış";
                    gridView.Columns["Boş"].Caption = "Boş";
                    gridView.Columns["Net"].Caption = "Net";

                    gridView.Columns["Ders"].OptionsColumn.AllowEdit = false;
                    gridView.Columns["Soru"].OptionsColumn.AllowEdit = false;
                    gridView.Columns["Boş"].OptionsColumn.AllowEdit = false;
                    gridView.Columns["Net"].OptionsColumn.AllowEdit = false;

                    gridView.Columns["Net"].DisplayFormat.FormatType =
                        DevExpress.Utils.FormatType.Numeric;

                    gridView.Columns["Net"].DisplayFormat.FormatString = "0.00";

                    gridView.BestFitColumns();
                    gridView.RefreshData();
                    gridDenemeler.RefreshDataSource();
                    gridView.TopRowIndex = 0;
                    gridView.MakeColumnVisible(gridView.Columns["Ders"]);
                    gridView.LayoutChanged();
                }
                finally
                {
                    gridDenemeler.EndUpdate();
                }

                ToplamGuncelle();

                gridView.Columns["Ders"].OptionsColumn.AllowEdit = false;
                gridView.Columns["Soru"].OptionsColumn.AllowEdit = false;
                gridView.Columns["Boş"].OptionsColumn.AllowEdit = false;
                gridView.Columns["Net"].OptionsColumn.AllowEdit = false;

                gridView.Columns["Net"].DisplayFormat.FormatType =
                    DevExpress.Utils.FormatType.Numeric;

                gridView.Columns["Net"].DisplayFormat.FormatString = "0.00";

                gridView.BestFitColumns();

                ToplamGuncelle();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Dersler yüklenirken hata oluştu:\n" + ex.Message,
                    "Veritabanı hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void GridView_CellValueChanged(
            object sender,
            DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs e)
        {
            if (e.Column.FieldName != "Doğru" &&
                e.Column.FieldName != "Yanlış")
                return;

            var satir = gridView.GetDataRow(e.RowHandle);

            if (satir == null)
                return;

            try
            {
                int soru = Convert.ToInt32(satir["Soru"]);

                int dogru = Convert.ToInt32(satir["Doğru"]);
                int yanlis = Convert.ToInt32(satir["Yanlış"]);

                if (dogru < 0 || yanlis < 0 ||
                    (long)dogru + yanlis > soru)
                {
                    XtraMessageBox.Show(
                        "Doğru ve yanlış sayısı negatif olamaz. " +
                        "Toplamları soru sayısını geçemez.",
                        "Geçersiz giriş");

                    satir["Doğru"] = 0;
                    satir["Yanlış"] = 0;

                    dogru = 0;
                    yanlis = 0;
                }

                satir["Boş"] = soru - dogru - yanlis;

                satir["Net"] =
                    Veritabani.NetHesapla(dogru, yanlis);

                ToplamGuncelle();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Sonuç hesaplanamadı: " + ex.Message);
            }
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (kayitDevamEdiyor)
                return;

            if (tablo == null || tablo.Rows.Count == 0)
            {
                XtraMessageBox.Show(
                    "Önce sınav türünü ve dersleri seçmelisin.");
                return;
            }

            gridView.CloseEditor();
            gridView.UpdateCurrentRow();

            kayitDevamEdiyor = true;
            btnKaydet.Enabled = false;

            try
            {
                Deneme deneme;

                if (cmbSinav.Text == "TYT")
                {
                    deneme = new TytDeneme();
                }
                else if (cmbSinav.Text == "AYT" &&
                         !string.IsNullOrWhiteSpace(cmbAlan.Text))
                {
                    deneme = new AytDeneme
                    {
                        Alan = cmbAlan.Text
                    };
                }
                else
                {
                    throw new ArgumentException(
                        "Geçerli bir sınav türü ve alan seçmelisin.");
                }

                deneme.Ad = txtDenemeAdi.Text.Trim();
                deneme.Tarih = DateTime.Today;

                foreach (DataRow r in tablo.Rows)
                {
                    int dersId = Convert.ToInt32(r["DersId"]);

                    Ders ders = mevcutDersler.FirstOrDefault(
                        x => x.Id == dersId);

                    if (ders == null)
                        throw new ArgumentException(
                            "Ders bilgisi bulunamadı.");

                    int dogru = Convert.ToInt32(r["Doğru"]);
                    int yanlis = Convert.ToInt32(r["Yanlış"]);

                    var sonuc = new DersSonucu(ders)
                    {
                        Dogru = dogru,
                        Yanlis = yanlis
                    };

                    deneme.Sonuclar.Add(sonuc);
                }

                if (deneme.Sonuclar.All(
                    s => s.Dogru + s.Yanlis == 0))
                {
                    throw new ArgumentException(
                        "En az bir derse doğru ya da yanlış girmelisin.");
                }

                repo.Ekle(deneme);

                XtraMessageBox.Show(
                    "Deneme başarıyla kaydedildi.\nToplam net: " +
                    deneme.ToplamNet.ToString("0.00"),
                    "Kayıt başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                txtDenemeAdi.Text = "";

                DersleriYukle();
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(
                    ex.Message,
                    "Geçersiz giriş",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası:\n" + ex.Message,
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Beklenmeyen bir hata oluştu:\n" + ex.Message,
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                kayitDevamEdiyor = false;
                btnKaydet.Enabled = true;
            }
        }

        private void RibbonDugmeEkle(string metin, Action islem)
        {
            var dugme = new DevExpress.XtraBars.BarButtonItem(
                ribbonControl1.Manager,
                metin);

            dugme.ItemClick += (s, e) => islem();

            ribbonPageGroup1.ItemLinks.Add(dugme);
        }

        private async void GeminiTestEt()
        {
            try
            {
                var gemini = new GeminiServisi();

                XtraMessageBox.Show(
                    "Gemini'ye mesaj gönderiliyor. Lütfen bekle.",
                    "Gemini Test");

                string cevap = await gemini.MesajGonderAsync(
                    "Merhaba! YKS SMART uygulamasının yapay zeka asistanısın. " +
                    "Kendini kısaca tanıt.");

                XtraMessageBox.Show(
                    cevap,
                    "Gemini Yanıtı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Gemini bağlantısında hata oluştu:\n" + ex.Message,
                    "Bağlantı Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
