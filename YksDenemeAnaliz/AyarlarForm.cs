using System;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class AyarlarForm : XtraForm
    {
        private readonly IAyarRepository repo = new SqliteAyarRepository(Veritabani.BaglantiMetni);

        private ComboBoxEdit cmbAlan;
        private SpinEdit spnTYT, spnAYT;
        private DateEdit dtSinav;
        private LabelControl lblKalan;
        private SimpleButton btnKaydet;
        private SimpleButton btnDemo;

        public AyarlarForm()
        {
            Text = "Ayarlar";
            Width = 380;
            Height = 310;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new LabelControl { Text = "Alan:", Location = new System.Drawing.Point(20, 25) });
            cmbAlan = new ComboBoxEdit { Location = new System.Drawing.Point(150, 22), Width = 190 };
            cmbAlan.Properties.Items.AddRange(new object[] { "Sayısal", "Eşit Ağırlık", "Sözel" });
            cmbAlan.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            Controls.Add(new LabelControl { Text = "Hedef TYT neti:", Location = new System.Drawing.Point(20, 65) });
            spnTYT = new SpinEdit { Location = new System.Drawing.Point(150, 62), Width = 190 };
            spnTYT.Properties.MinValue = 0;
            spnTYT.Properties.MaxValue = 120;

            Controls.Add(new LabelControl { Text = "Hedef AYT neti:", Location = new System.Drawing.Point(20, 105) });
            spnAYT = new SpinEdit { Location = new System.Drawing.Point(150, 102), Width = 190 };
            spnAYT.Properties.MinValue = 0;
            spnAYT.Properties.MaxValue = 80;

            Controls.Add(new LabelControl { Text = "YKS tarihi:", Location = new System.Drawing.Point(20, 145) });
            dtSinav = new DateEdit { Location = new System.Drawing.Point(150, 142), Width = 190 };

            lblKalan = new LabelControl { Location = new System.Drawing.Point(20, 180) };
            lblKalan.Appearance.Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold);

            btnKaydet = new SimpleButton { Text = "Kaydet", Location = new System.Drawing.Point(260, 195), Width = 80 };
            btnDemo = new SimpleButton { Text = "Demo Verisi Yükle (sunum için)", Location = new System.Drawing.Point(20, 235), Width = 220 };
            btnDemo.Click += BtnDemo_Click;

            Controls.AddRange(new Control[] { cmbAlan, spnTYT, spnAYT, dtSinav, lblKalan, btnKaydet, btnDemo });

            try
            {
                var a = repo.Oku();
                cmbAlan.Text = a.Alan;
                spnTYT.Value = (decimal)a.HedefTYT;
                spnAYT.Value = (decimal)a.HedefAYT;
                dtSinav.DateTime = a.SinavTarihi;
            }
            catch (Exception ex) when (ex is SQLiteException || ex is ArgumentException)
            {
                XtraMessageBox.Show("Ayarlar okunamadı: " + ex.Message, "Hata");
            }
            KalanGunGuncelle();

            dtSinav.EditValueChanged += (s, e) => KalanGunGuncelle();
            btnKaydet.Click += BtnKaydet_Click;
        }

        private void KalanGunGuncelle()
        {
            int gun = (int)Math.Ceiling((dtSinav.DateTime.Date - DateTime.Today).TotalDays);
            lblKalan.Text = gun >= 0 ? "YKS'ye " + gun + " gün kaldı" : "Sınav tarihi geçmiş";
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                // Geçersiz değerde model ArgumentException fırlatır
                var ayar = new Ayar
                {
                    Alan = cmbAlan.Text,
                    HedefTYT = (double)spnTYT.Value,
                    HedefAYT = (double)spnAYT.Value,
                    SinavTarihi = dtSinav.DateTime.Date
                };
                repo.Kaydet(ayar);

                XtraMessageBox.Show("Ayarlar kaydedildi.");
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Geçersiz giriş");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
            }
        }
        private void BtnDemo_Click(object sender, EventArgs e)
        {
            if (XtraMessageBox.Show(
                    "Örnek amaçlı 6 TYT ve 3 AYT denemesi eklenecek. Gerçek verilerin silinmez. Devam edilsin mi?",
                    "Demo verisi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            try
            {
                DemoVeri.Yukle(new SqliteDenemeRepository(Veritabani.BaglantiMetni), repo.Oku());
                XtraMessageBox.Show("Demo verisi yüklendi.");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(ex.Message, "Geçersiz veri");
            }
        }
    }
}