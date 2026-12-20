
using System;
using System.Data.SQLite;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class AyarlarForm : XtraForm
    {
        private readonly IAyarRepository repo =
            new SqliteAyarRepository(Veritabani.BaglantiMetni);

        private ComboBoxEdit cmbAlan;
        private SpinEdit spnTYT, spnAYT, spnGunlukSaat;
        private DateEdit dtSinav;
        private LabelControl lblKalan;
        private SimpleButton btnKaydet;
        private SimpleButton btnDemo;

        public AyarlarForm()
        {
            Text = "Ayarlar";
            Width = 400;
            Height = 390;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new LabelControl
            {
                Text = "Alan:",
                Location = new System.Drawing.Point(20, 25)
            });

            cmbAlan = new ComboBoxEdit
            {
                Location = new System.Drawing.Point(170, 22),
                Width = 190
            };

            cmbAlan.Properties.Items.AddRange(
                new object[] { "Sayısal", "Eşit Ağırlık", "Sözel" });

            cmbAlan.Properties.TextEditStyle =
                TextEditStyles.DisableTextEditor;

            Controls.Add(new LabelControl
            {
                Text = "Hedef TYT neti:",
                Location = new System.Drawing.Point(20, 65)
            });

            spnTYT = new SpinEdit
            {
                Location = new System.Drawing.Point(170, 62),
                Width = 190
            };

            spnTYT.Properties.MinValue = 0;
            spnTYT.Properties.MaxValue = 120;

            Controls.Add(new LabelControl
            {
                Text = "Hedef AYT neti:",
                Location = new System.Drawing.Point(20, 105)
            });

            spnAYT = new SpinEdit
            {
                Location = new System.Drawing.Point(170, 102),
                Width = 190
            };

            spnAYT.Properties.MinValue = 0;
            spnAYT.Properties.MaxValue = 80;

            Controls.Add(new LabelControl
            {
                Text = "Günlük çalışma hedefi:",
                Location = new System.Drawing.Point(20, 145)
            });

            spnGunlukSaat = new SpinEdit
            {
                Location = new System.Drawing.Point(170, 142),
                Width = 190
            };

            spnGunlukSaat.Properties.MinValue = 0.5m;
            spnGunlukSaat.Properties.MaxValue = 24m;
            spnGunlukSaat.Properties.Increment = 0.5m;
            spnGunlukSaat.Properties.EditMask = "n1";

            Controls.Add(new LabelControl
            {
                Text = "Saat",
                Location = new System.Drawing.Point(170, 166)
            });

            Controls.Add(new LabelControl
            {
                Text = "YKS tarihi:",
                Location = new System.Drawing.Point(20, 205)
            });

            dtSinav = new DateEdit
            {
                Location = new System.Drawing.Point(170, 202),
                Width = 190
            };

            lblKalan = new LabelControl
            {
                Location = new System.Drawing.Point(20, 240)
            };

            lblKalan.Appearance.Font =
                new System.Drawing.Font(
                    "Segoe UI", 10, System.Drawing.FontStyle.Bold);

            btnKaydet = new SimpleButton
            {
                Text = "Kaydet",
                Location = new System.Drawing.Point(280, 265),
                Width = 80
            };

            btnDemo = new SimpleButton
            {
                Text = "Demo Verisi Yükle (sunum için)",
                Location = new System.Drawing.Point(20, 315),
                Width = 240
            };

            Controls.AddRange(new Control[]
            {
                cmbAlan,
                spnTYT,
                spnAYT,
                spnGunlukSaat,
                dtSinav,
                lblKalan,
                btnKaydet,
                btnDemo
            });

            try
            {
                var a = repo.Oku();

                cmbAlan.Text = a.Alan;
                spnTYT.Value = (decimal)a.HedefTYT;
                spnAYT.Value = (decimal)a.HedefAYT;
                spnGunlukSaat.Value =
                    (decimal)a.GunlukHedefDakika / 60m;
                dtSinav.DateTime = a.SinavTarihi;
            }
            catch (Exception ex) when (
                ex is SQLiteException || ex is ArgumentException)
            {
                XtraMessageBox.Show(
                    "Ayarlar okunamadı: " + ex.Message,
                    "Hata");
            }

            KalanGunGuncelle();

            dtSinav.EditValueChanged +=
                (s, e) => KalanGunGuncelle();

            btnKaydet.Click += BtnKaydet_Click;
            btnDemo.Click += BtnDemo_Click;
        }

        private void KalanGunGuncelle()
        {
            int gun = (int)Math.Ceiling(
                (dtSinav.DateTime.Date - DateTime.Today).TotalDays);

            lblKalan.Text = gun >= 0
                ? "YKS'ye " + gun + " gün kaldı"
                : "Sınav tarihi geçmiş";
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                int gunlukDakika = Convert.ToInt32(
                    Math.Round(
                        spnGunlukSaat.Value * 60m,
                        MidpointRounding.AwayFromZero));

                var ayar = new Ayar
                {
                    Alan = cmbAlan.Text,
                    HedefTYT = (double)spnTYT.Value,
                    HedefAYT = (double)spnAYT.Value,
                    GunlukHedefDakika = gunlukDakika,
                    SinavTarihi = dtSinav.DateTime.Date
                };

                repo.Kaydet(ayar);

                XtraMessageBox.Show("Ayarlar kaydedildi.");
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(
                    ex.Message,
                    "Geçersiz giriş");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata");
            }
        }

        private void BtnDemo_Click(object sender, EventArgs e)
        {
            if (XtraMessageBox.Show(
                "Örnek amaçlı 6 TYT ve 3 AYT denemesi eklenecek. " +
                "Gerçek verilerin silinmez. Devam edilsin mi?",
                "Demo verisi",
                MessageBoxButtons.YesNo) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                DemoVeri.Yukle(
                    new SqliteDenemeRepository(
                        Veritabani.BaglantiMetni),
                    repo.Oku());

                XtraMessageBox.Show("Demo verisi yüklendi.");
            }
            catch (SQLiteException ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hatası: " + ex.Message,
                    "Hata");
            }
            catch (ArgumentException ex)
            {
                XtraMessageBox.Show(
                    ex.Message,
                    "Geçersiz veri");
            }
        }
    }
}
