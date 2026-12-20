using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraEditors.Controls;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class GecmisForm : XtraForm
    {
        private readonly IDenemeRepository repo =
            new SqliteDenemeRepository(Veritabani.BaglantiMetni);

        private GridControl gridUst, gridAlt;
        private GridView viewUst, viewAlt;
        private List<Deneme> kayitlar = new List<Deneme>();

        private readonly Color arkaPlan =
            Color.FromArgb(248, 241, 247);

        private readonly Color pembe =
            Color.FromArgb(231, 174, 199);

        private readonly Color mor =
            Color.FromArgb(183, 160, 216);

        private readonly Color turkuaz =
            Color.FromArgb(92, 190, 183);

        private readonly Color koyuYazi =
            Color.FromArgb(91, 65, 100);

        public GecmisForm()
        {
            Text = "YKS SMART - Geçmiş Denemeler";
            Width = 1100;
            Height = 700;
            MinimumSize = new Size(800, 550);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = arkaPlan;

            // ÜST BUTON PANELİ
            var panel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 60,
                BorderStyle = BorderStyles.NoBorder,
                BackColor = arkaPlan
            };

            var btnAd = new SimpleButton
            {
                Text = "Adı Değiştir",
                Location = new Point(15, 12),
                Size = new Size(125, 36)
            };

            var btnSil = new SimpleButton
            {
                Text = "Seçiliyi Sil",
                Location = new Point(150, 12),
                Size = new Size(125, 36)
            };

            btnAd.Appearance.BackColor = pembe;
            btnAd.Appearance.ForeColor = koyuYazi;
            btnAd.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);
            btnAd.Appearance.Options.UseBackColor = true;
            btnAd.Appearance.Options.UseForeColor = true;
            btnAd.Appearance.Options.UseFont = true;

            btnSil.Appearance.BackColor = mor;
            btnSil.Appearance.ForeColor = Color.White;
            btnSil.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);
            btnSil.Appearance.Options.UseBackColor = true;
            btnSil.Appearance.Options.UseForeColor = true;
            btnSil.Appearance.Options.UseFont = true;

            panel.Controls.Add(btnAd);
            panel.Controls.Add(btnSil);

            btnAd.Click += (s, e) => AdiDegistir();
            btnSil.Click += (s, e) => DenemeSil();

            // ÜST DENEME TABLOSU
            gridUst = new GridControl
            {
                Dock = DockStyle.Fill
            };

            viewUst = new GridView(gridUst);
            gridUst.MainView = viewUst;
            gridUst.ViewCollection.Add(viewUst);

            // ALT DERS DETAY TABLOSU
            gridAlt = new GridControl
            {
                Dock = DockStyle.Fill
            };

            viewAlt = new GridView(gridAlt);
            gridAlt.MainView = viewAlt;
            gridAlt.ViewCollection.Add(viewAlt);

            // TABLO AYARLARI
            TabloAyarlari(viewUst);
            TabloAyarlari(viewAlt);

            viewUst.FocusedRowChanged +=
                (s, e) => DetayGoster();

            // İKİ TABLOYU BÖLEN ALAN
            var bolme = new SplitContainerControl
            {
                Dock = DockStyle.Fill,
                Horizontal = false,
                SplitterPosition = 470,
                FixedPanel = SplitFixedPanel.None
            };

            bolme.Panel1.Controls.Add(gridUst);
            bolme.Panel2.Controls.Add(gridAlt);

            // FORM YERLEŞİMİ
            Controls.Add(bolme);
            Controls.Add(panel);

            // DÜZELTME: Panel en arkaya alınmalı ki ÖNCE o yerleşsin (Top),
            // bölme alanı (Fill) kalan boşluğu doldursun. BringToFront()
            // panelin tablonun üst 60 pikselini kapatmasına neden oluyordu.
            panel.SendToBack();

            DenemeleriYukle();
        }

        private void TabloAyarlari(GridView view)
        {
            view.OptionsBehavior.Editable = false;
            view.OptionsBehavior.ReadOnly = true;

            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowColumnHeaders = true;
            view.OptionsView.ShowIndicator = true;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.EnableAppearanceOddRow = true;
            view.OptionsView.ColumnAutoWidth = true;

            view.OptionsSelection.EnableAppearanceFocusedCell = false;

            view.RowHeight = 25;
            view.Appearance.HeaderPanel.BackColor = pembe;
            view.Appearance.HeaderPanel.ForeColor = koyuYazi;
            view.Appearance.HeaderPanel.Font =
                new Font("Segoe UI", 10, FontStyle.Bold);

            view.Appearance.HeaderPanel.Options.UseBackColor = true;
            view.Appearance.HeaderPanel.Options.UseForeColor = true;
            view.Appearance.HeaderPanel.Options.UseFont = true;

            view.Appearance.Row.BackColor = Color.White;
            view.Appearance.Row.ForeColor = koyuYazi;
            view.Appearance.Row.Font =
                new Font("Segoe UI", 9);

            view.Appearance.Row.Options.UseBackColor = true;
            view.Appearance.Row.Options.UseForeColor = true;
            view.Appearance.Row.Options.UseFont = true;

            view.Appearance.EvenRow.BackColor =
                Color.FromArgb(248, 241, 247);

            view.Appearance.EvenRow.Options.UseBackColor = true;

            view.Appearance.FocusedRow.BackColor = turkuaz;
            view.Appearance.FocusedRow.ForeColor = Color.White;

            view.Appearance.FocusedRow.Options.UseBackColor = true;
            view.Appearance.FocusedRow.Options.UseForeColor = true;

            view.Appearance.FocusedCell.BackColor = turkuaz;
            view.Appearance.FocusedCell.ForeColor = Color.White;

            view.Appearance.FocusedCell.Options.UseBackColor = true;
            view.Appearance.FocusedCell.Options.UseForeColor = true;
        }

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
                    "Geçersiz Veri",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata",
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

        private void DenemeleriYukle()
        {
            Guvenli(() =>
            {
                kayitlar = repo.Listele() ?? new List<Deneme>();

                var dt = new DataTable();

                dt.Columns.Add("Id", typeof(int));
                dt.Columns.Add("Tarih", typeof(DateTime));
                dt.Columns.Add("Sınav", typeof(string));
                dt.Columns.Add("Deneme Adı", typeof(string));
                dt.Columns.Add("Toplam Net", typeof(double));

                foreach (var d in kayitlar)
                {
                    dt.Rows.Add(
                        d.Id,
                        d.Tarih,
                        d.Tur,
                        d.Ad,
                        d.ToplamNet
                    );
                }

                // Gerçek tarih alanına göre azalan sıralama
                dt.DefaultView.Sort = "Tarih DESC, Id DESC";

                // Önce eski görünüm ayarlarını temizle
                viewUst.BeginUpdate();

                try
                {
                    viewUst.ActiveFilter.Clear();
                    viewUst.ClearColumnsFilter();
                    viewUst.ClearSorting();

                    gridUst.DataSource = null;
                    gridUst.DataSource = dt.DefaultView;

                    viewUst.PopulateColumns();
                    viewUst.SortInfo.Clear();

                    viewUst.SortInfo.Add(
                        new DevExpress.XtraGrid.Columns.GridColumnSortInfo(
                            viewUst.Columns["Tarih"],
                            DevExpress.Data.ColumnSortOrder.Descending));

                    viewUst.SortInfo.Add(
                        new DevExpress.XtraGrid.Columns.GridColumnSortInfo(
                            viewUst.Columns["Id"],
                            DevExpress.Data.ColumnSortOrder.Descending));

                    viewUst.OptionsCustomization.AllowSort = false;
                    viewUst.OptionsView.ShowAutoFilterRow = false;

                    viewUst.Columns["Id"].Visible = false;

                    viewUst.Columns["Tarih"].DisplayFormat.FormatType =
                        DevExpress.Utils.FormatType.DateTime;

                    viewUst.Columns["Tarih"].DisplayFormat.FormatString =
                        "dd.MM.yyyy";

                    viewUst.Columns["Toplam Net"].DisplayFormat.FormatType =
                        DevExpress.Utils.FormatType.Numeric;

                    viewUst.Columns["Toplam Net"].DisplayFormat.FormatString =
                        "0.00";

                    viewUst.BestFitColumns();

                    if (viewUst.DataRowCount > 0)
                    {
                        viewUst.FocusedRowHandle = 0;
                        viewUst.TopRowIndex = 0;
                    }
                }
                finally
                {
                    viewUst.EndUpdate();
                }

                DetayGoster();
            });
        }

        private void DetayGoster()
        {
            if (viewUst == null || gridAlt == null)
                return;

            var satir = viewUst.GetFocusedDataRow();

            if (satir == null)
            {
                gridAlt.DataSource = null;
                return;
            }

            int id = Convert.ToInt32(satir["Id"]);

            var deneme = kayitlar.FirstOrDefault(x => x.Id == id);

            if (deneme == null)
            {
                gridAlt.DataSource = null;
                return;
            }

            var dt = new DataTable();

            dt.Columns.Add("Ders", typeof(string));
            dt.Columns.Add("Doğru", typeof(int));
            dt.Columns.Add("Yanlış", typeof(int));
            dt.Columns.Add("Boş", typeof(int));
            dt.Columns.Add("Net", typeof(double));

            foreach (var sonuc in deneme.Sonuclar)
            {
                dt.Rows.Add(
                    sonuc.Ders.Ad,
                    sonuc.Dogru,
                    sonuc.Yanlis,
                    sonuc.Bos,
                    sonuc.Net);
            }

            gridAlt.DataSource = dt;

            viewAlt.PopulateColumns();
            viewAlt.OptionsView.ShowColumnHeaders = true;

            if (viewAlt.Columns["Net"] != null)
            {
                viewAlt.Columns["Net"].DisplayFormat.FormatType =
                    DevExpress.Utils.FormatType.Numeric;

                viewAlt.Columns["Net"].DisplayFormat.FormatString =
                    "0.00";
            }

            viewAlt.BestFitColumns();
        }

        private void AdiDegistir()
        {
            var satir = viewUst.GetFocusedDataRow();

            if (satir == null)
            {
                XtraMessageBox.Show(
                    "Lütfen önce bir deneme seç.",
                    "Bilgi");
                return;
            }

            string yeni = XtraInputBox.Show(
                "Yeni deneme adını gir:",
                "Deneme Adını Değiştir",
                satir["Deneme Adı"].ToString());

            if (yeni == null)
                return;

            yeni = yeni.Trim();

            if (string.IsNullOrWhiteSpace(yeni))
            {
                XtraMessageBox.Show(
                    "Deneme adı boş bırakılamaz.",
                    "Uyarı");
                return;
            }

            Guvenli(() =>
            {
                int id = Convert.ToInt32(satir["Id"]);

                repo.AdGuncelle(id, yeni);

                DenemeleriYukle();
            });
        }

        private void DenemeSil()
        {
            var satir = viewUst.GetFocusedDataRow();

            if (satir == null)
            {
                XtraMessageBox.Show(
                    "Lütfen silmek istediğin denemeyi seç.",
                    "Bilgi");
                return;
            }

            DialogResult cevap = XtraMessageBox.Show(
                "Seçili deneme ve ona ait ders sonuçları silinsin mi?",
                "Deneme Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (cevap != DialogResult.Yes)
                return;

            Guvenli(() =>
            {
                int id = Convert.ToInt32(satir["Id"]);

                repo.Sil(id);

                DenemeleriYukle();
            });
        }
    }
}