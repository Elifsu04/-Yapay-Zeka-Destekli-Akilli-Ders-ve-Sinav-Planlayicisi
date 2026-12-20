using System;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class CalismaForm : XtraForm
    {
        // Form yalnızca arayüzü bilir, SQL'i bilmez
        private readonly ICalismaRepository repo = new SqliteCalismaRepository(Veritabani.BaglantiMetni);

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
        private RepositoryItemCheckEdit chk;
        private bool yukleniyor;

        public CalismaForm()
        {
            Text = "Çalışma ve Görevler";
            Width = 1000;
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

            Guvenli(() =>
            {
                DersleriDoldur(cmbDersC);
                DersleriDoldur(cmbDersG);
                CalismalariYukle();
                GorevleriYukle();
            });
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
                XtraMessageBox.Show(
                    ex.Message,
                    "Geçersiz giriş",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Veritabanı hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Beklenmeyen bir hata oluştu: " + ex.Message,
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void DersleriDoldur(ComboBoxEdit cmb)
        {
            var dersler = repo.DersleriGetir(Veritabani.AyarOku().Alan);
            cmb.Properties.Items.Clear();
            foreach (var d in dersler) cmb.Properties.Items.Add(d);   // görünen metin Ders.ToString()
            cmb.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            if (cmb.Properties.Items.Count > 0) cmb.SelectedIndex = 0;
        }

        private GridView GridOlustur(out GridControl grid)
        {
            grid = new GridControl { Dock = DockStyle.Fill };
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
            spnSure.Properties.MinValue = 1;
            spnSure.Properties.MaxValue = 720;
            spnSure.Value = 60;

            var btnEkle = new SimpleButton { Text = "Ekle", Location = new System.Drawing.Point(560, 10), Width = 70 };
            var btnDegistir = new SimpleButton { Text = "Süreyi Değiştir", Location = new System.Drawing.Point(640, 10), Width = 110 };
            var btnSil = new SimpleButton { Text = "Seçiliyi Sil", Location = new System.Drawing.Point(760, 10), Width = 90 };

            lblHafta = new LabelControl { Location = new System.Drawing.Point(10, 55) };
            lblHafta.Appearance.Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold);

            panel.Controls.AddRange(new Control[] { cmbDersC, dtTarihC, spnSure, btnEkle, btnDegistir, btnSil, lblHafta });

            viewC = GridOlustur(out gridC);
            viewC.OptionsBehavior.Editable = false;

            sayfa.Controls.Add(gridC);
            sayfa.Controls.Add(panel);
            panel.BringToFront();
            gridC.BringToFront();

            btnEkle.Click += (s, e) => Guvenli(() =>
            {
                var ders = cmbDersC.SelectedItem as Ders;
                if (ders == null) throw new ArgumentException("Ders seçilmedi.");

                repo.CalismaEkle(new CalismaKaydi
                {
                    Ders = ders,
                    Tarih = dtTarihC.DateTime.Date,
                    SureDakika = (int)spnSure.Value    // geçersizse model hata fırlatır
                });
                CalismalariYukle();
            });

            btnDegistir.Click += (s, e) => Guvenli(() =>
            {
                var satir = viewC.GetFocusedDataRow();
                if (satir == null) return;

                string yeni = XtraInputBox.Show("Yeni süre (dakika):", "Süreyi Değiştir", satir["Süre (dk)"].ToString());
                if (yeni == null) return;   // iptal

                int sure;
                if (!int.TryParse(yeni, out sure)) throw new ArgumentException("Süre için bir sayı girmelisin.");

                repo.CalismaSureGuncelle(Convert.ToInt32(satir["Id"]), sure);
                CalismalariYukle();
            });

            btnSil.Click += (s, e) => Guvenli(() =>
            {
                var satir = viewC.GetFocusedDataRow();
                if (satir == null) return;
                if (XtraMessageBox.Show("Seçili kayıt silinsin mi?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

                repo.CalismaSil(Convert.ToInt32(satir["Id"]));
                CalismalariYukle();
            });
        }

        private void CalismalariYukle()
        {
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("Tarih", typeof(string));
            dt.Columns.Add("Ders", typeof(string));
            dt.Columns.Add("Sınav", typeof(string));
            dt.Columns.Add("Süre (dk)", typeof(int));

            foreach (var k in repo.CalismalariListele())
                dt.Rows.Add(k.Id, k.Tarih.ToString("yyyy-MM-dd"), k.Ders.Ad, k.Ders.SinavTuru, k.SureDakika);

            gridC.DataSource = dt;
            viewC.Columns["Id"].Visible = false;
            viewC.BestFitColumns();

            // Bu haftanın toplamı (Pazartesi'den bugüne)
            DateTime pazartesi = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            int dk = repo.HaftalikToplamDakika(pazartesi);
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
            var btnDuzenle = new SimpleButton { Text = "Başlığı Düzenle", Location = new System.Drawing.Point(795, 10), Width = 110 };
            var btnSil = new SimpleButton { Text = "Seçiliyi Sil", Location = new System.Drawing.Point(915, 10), Width = 90 };

            panel.Controls.AddRange(new Control[] { cmbDersG, txtGorev, dtSonTarih, btnEkle, btnDuzenle, btnSil });

            viewG = GridOlustur(out gridG);

            // Tamamlandı sütunu: tıklayınca anında kaydedilen onay kutusu
            chk = new RepositoryItemCheckEdit();
            gridG.RepositoryItems.Add(chk);
            chk.CheckedChanged += (s, e) => viewG.PostEditor();
            viewG.OptionsBehavior.EditorShowMode = DevExpress.Utils.EditorShowMode.MouseDown;
            viewG.CellValueChanged += GorevHucreDegisti;

            sayfa.Controls.Add(gridG);
            sayfa.Controls.Add(panel);
            panel.BringToFront();
            gridG.BringToFront();

            btnEkle.Click += (s, e) => Guvenli(() =>
            {
                var ders = cmbDersG.SelectedItem as Ders;
                if (ders == null) throw new ArgumentException("Ders seçilmedi.");

                repo.GorevEkle(new Gorev
                {
                    Ders = ders,
                    Baslik = txtGorev.Text,            // boşsa model hata fırlatır
                    SonTarih = dtSonTarih.DateTime.Date
                });
                txtGorev.Text = "";
                GorevleriYukle();
            });

            btnDuzenle.Click += (s, e) => Guvenli(() =>
            {
                var satir = viewG.GetFocusedDataRow();
                if (satir == null) return;

                string yeni = XtraInputBox.Show("Yeni görev başlığı:", "Başlığı Düzenle", satir["Görev"].ToString());
                if (yeni == null) return;

                repo.GorevBaslikGuncelle(Convert.ToInt32(satir["Id"]), yeni);
                GorevleriYukle();
            });

            btnSil.Click += (s, e) => Guvenli(() =>
            {
                var satir = viewG.GetFocusedDataRow();
                if (satir == null) return;
                if (XtraMessageBox.Show("Seçili görev silinsin mi?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

                repo.GorevSil(Convert.ToInt32(satir["Id"]));
                GorevleriYukle();
            });
        }

        private void GorevleriYukle()
        {
            yukleniyor = true;
            try
            {
                var dt = new DataTable();
                dt.Columns.Add("Id", typeof(int));
                dt.Columns.Add("Ders", typeof(string));
                dt.Columns.Add("Görev", typeof(string));
                dt.Columns.Add("Son Tarih", typeof(string));
                dt.Columns.Add("Durum", typeof(string));
                dt.Columns.Add("Tamamlandı", typeof(bool));

                foreach (var g in repo.GorevleriListele())
                    dt.Rows.Add(g.Id, g.Ders.Ad, g.Baslik, g.SonTarih.ToString("yyyy-MM-dd"),
                                g.Gecikmis ? "Gecikmiş" : "", g.Tamamlandi);

                gridG.DataSource = dt;
                viewG.Columns["Id"].Visible = false;
                foreach (var ad in new[] { "Ders", "Görev", "Son Tarih", "Durum" })
                    viewG.Columns[ad].OptionsColumn.AllowEdit = false;
                viewG.Columns["Tamamlandı"].ColumnEdit = chk;
                viewG.BestFitColumns();
            }
            finally
            {
                yukleniyor = false;
            }
        }

        private void GorevHucreDegisti(object sender, DevExpress.XtraGrid.Views.Base.CellValueChangedEventArgs e)
        {
            if (yukleniyor || e.Column.FieldName != "Tamamlandı") return;

            var satir = viewG.GetDataRow(e.RowHandle);
            Guvenli(() => repo.GorevDurumuGuncelle(
                Convert.ToInt32(satir["Id"]), Convert.ToBoolean(satir["Tamamlandı"])));
        }
    }
}