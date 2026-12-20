
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using YksDenemeAnaliz.AI;
using YksDenemeAnaliz.Data;

namespace YksDenemeAnaliz
{
    public class GeminiSohbetForm : XtraForm
    {
        private readonly GeminiServisi gemini =
            new GeminiServisi();
        private readonly GeminiOgrenciContextServisi ogrenciContext;
        private readonly List<string> sohbetGecmisi =
            new List<string>();

        private FlowLayoutPanel sohbetPaneli;
        private TextBox txtMesaj;
        private Button btnGonder;
        private Button btnYeniSohbet;
        private bool gonderiliyor = false;

        private readonly Color arkaPlan =
            Color.FromArgb(250, 247, 253);

        private readonly Color mor =
            Color.FromArgb(238, 228, 250);

        private readonly Color turkuaz =
            Color.FromArgb(220, 245, 240);

        public GeminiSohbetForm(
            IDenemeRepository denemeRepo,
            ICalismaRepository calismaRepo)
        {
            ogrenciContext = new GeminiOgrenciContextServisi(
                denemeRepo,
                calismaRepo);

            Text = "YKS SMART - Yapay Zeka Asistanı";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(950, 700);
            MinimumSize = new Size(650, 450);
            BackColor = arkaPlan;

            ArayuzuOlustur();

            MesajEkle(
                "Merhaba! YKS SMART asistanına hoş geldin. 💜" +
                Environment.NewLine +
                "TYT, AYT, deneme analizi ve çalışma planı " +
                "hakkında bana soru sorabilirsin.",
                false);
        }

        private void ArayuzuOlustur()
        {
            var anaPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = arkaPlan
            };

            anaPanel.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 75));

            anaPanel.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            anaPanel.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 115));

            // BAŞLIK
            var baslik = new Label
            {
                Text = "YKS SMART  |  Yapay Zeka Asistanı",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(
                    "Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 75, 150),
                BackColor = Color.FromArgb(238, 228, 250)
            };

            var baslikPaneli = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(238, 228, 250)
            };

            baslik.Dock = DockStyle.Fill;

            btnYeniSohbet = new Button
            {
                Text = "＋ Yeni Sohbet",
                Size = new Size(125, 36),
                Location = new Point(0, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(190, 160, 225),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            btnYeniSohbet.FlatAppearance.BorderSize = 0;
            btnYeniSohbet.Click += (s, e) => YeniSohbetBaslat();

            baslikPaneli.Controls.Add(baslik);
            baslikPaneli.Controls.Add(btnYeniSohbet);
            btnYeniSohbet.BringToFront();
            baslikPaneli.Resize += (s, e) =>
            {
                btnYeniSohbet.Location = new Point(
                    baslikPaneli.ClientSize.Width - 140,
                    20);
            };

            // SOHBET ALANI
            sohbetPaneli = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            sohbetPaneli.SizeChanged += (s, e) =>
            {
                SatirlariYenidenBoyutlandir();
            };

            // MESAJ PANELİ
            var mesajPaneli = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 238, 252),
                Padding = new Padding(12)
            };

            txtMesaj = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 11),
                Location = new Point(12, 15),
                Size = new Size(650, 75),
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Bottom |
                         AnchorStyles.Left |
                         AnchorStyles.Right
            };

            btnGonder = new Button
            {
                Text = "Gönder",
                Width = 110,
                Height = 42,
                BackColor = Color.FromArgb(190, 160, 225),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(
                    "Segoe UI", 10, FontStyle.Bold),
                Anchor = AnchorStyles.Right |
                         AnchorStyles.Bottom
            };

            btnGonder.FlatAppearance.BorderSize = 0;

            mesajPaneli.Resize += (s, e) =>
            {
                txtMesaj.Size = new Size(
                    Math.Max(100,
                        mesajPaneli.ClientSize.Width - 150),
                    Math.Max(40,
                        mesajPaneli.ClientSize.Height - 30));

                btnGonder.Location = new Point(
                    mesajPaneli.ClientSize.Width - 125,
                    mesajPaneli.ClientSize.Height - 55);
            };

            btnGonder.Click += async (s, e) =>
                await MesajGonderAsync();

            txtMesaj.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    await MesajGonderAsync();
                }
            };

            mesajPaneli.Controls.Add(txtMesaj);
            mesajPaneli.Controls.Add(btnGonder);

            anaPanel.Controls.Add(baslikPaneli, 0, 0);
            anaPanel.Controls.Add(sohbetPaneli, 0, 1);
            anaPanel.Controls.Add(mesajPaneli, 0, 2);

            Controls.Add(anaPanel);
        }

        // YENİ MESAJ BALONCUĞU
        private void MesajEkle(string metin, bool ogrenci)
        {
            int panelGenislik = Math.Max(
                300, sohbetPaneli.ClientSize.Width - 45);

            int balonGenislik = Math.Max(
                220, (int)(panelGenislik * 0.78));

            using (Font olcumFont =
                new Font("Segoe UI", 10))
            {
                Size olcum = TextRenderer.MeasureText(
                    metin,
                    olcumFont,
                    new Size(balonGenislik - 30, 2000),
                    TextFormatFlags.WordBreak |
                    TextFormatFlags.TextBoxControl);

                int balonYukseklik = Math.Max(
                    55, olcum.Height + 30);

                var satir = new Panel
                {
                    Width = panelGenislik,
                    Height = balonYukseklik + 16,
                    Margin = new Padding(0, 5, 0, 5),
                    BackColor = Color.White
                };

                var baloncuk = new RichTextBox
                {
                    Width = balonGenislik,
                    Height = balonYukseklik,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    ScrollBars = RichTextBoxScrollBars.None,
                    WordWrap = true,
                    DetectUrls = true,
                    BackColor = ogrenci ? turkuaz : mor,
                    ForeColor = Color.FromArgb(65, 55, 80),
                    Font = new Font("Segoe UI", 10),
                    Location = new Point(
                        ogrenci
                            ? panelGenislik - balonGenislik
                            : 0,
                        0)
                };

                if (ogrenci)
                {
                    baloncuk.SelectionFont =
                        new Font("Segoe UI", 9, FontStyle.Bold);

                    baloncuk.SelectionColor =
                        Color.FromArgb(50, 125, 115);

                    baloncuk.AppendText(
                        "SEN" + Environment.NewLine);
                }
                else
                {
                    baloncuk.SelectionFont =
                        new Font("Segoe UI", 9, FontStyle.Bold);

                    baloncuk.SelectionColor =
                        Color.FromArgb(112, 76, 160);

                    baloncuk.AppendText(
                        "YKS SMART" + Environment.NewLine);
                }

                MarkdownYaz(baloncuk, metin);

                baloncuk.SelectionStart =
                    baloncuk.TextLength;

                baloncuk.SelectionLength = 0;

                satir.Controls.Add(baloncuk);
                sohbetPaneli.Controls.Add(satir);
            }

            SohbetiAsagiKaydir();
        }

        // MARKDOWN BİÇİMLENDİRME
        private void MarkdownYaz(
            RichTextBox alan, string metin)
        {
            Font normal =
                new Font("Segoe UI", 10);

            Font kalin =
                new Font("Segoe UI", 10, FontStyle.Bold);

            Color koyu =
                Color.FromArgb(65, 55, 80);

            Color baslikRengi =
                Color.FromArgb(112, 76, 160);

            foreach (string satir in metin.Split('\n'))
            {
                string icerik = satir.TrimEnd('\r');
                string temiz = icerik.TrimStart();

                if (string.IsNullOrWhiteSpace(temiz))
                {
                    alan.AppendText(Environment.NewLine);
                    continue;
                }

                if (temiz.StartsWith("### "))
                {
                    alan.SelectionFont =
                        new Font("Segoe UI", 12, FontStyle.Bold);

                    alan.SelectionColor = baslikRengi;

                    alan.AppendText(
                        temiz.Substring(4) +
                        Environment.NewLine);
                }
                else if (temiz.StartsWith("## "))
                {
                    alan.SelectionFont =
                        new Font("Segoe UI", 14, FontStyle.Bold);

                    alan.SelectionColor = baslikRengi;

                    alan.AppendText(
                        temiz.Substring(3) +
                        Environment.NewLine);
                }
                else if (temiz.StartsWith("# "))
                {
                    alan.SelectionFont =
                        new Font("Segoe UI", 16, FontStyle.Bold);

                    alan.SelectionColor = baslikRengi;

                    alan.AppendText(
                        temiz.Substring(2) +
                        Environment.NewLine);
                }
                else if (temiz.StartsWith("---"))
                {
                    alan.SelectionFont = normal;
                    alan.SelectionColor = baslikRengi;

                    alan.AppendText(
                        "────────────────────" +
                        Environment.NewLine);
                }
                else
                {
                    string[] parcalar = temiz.Split(
                        new string[] { "**" },
                        StringSplitOptions.None);

                    for (int i = 0; i < parcalar.Length; i++)
                    {
                        alan.SelectionFont =
                            i % 2 == 1 ? kalin : normal;

                        alan.SelectionColor = koyu;

                        alan.AppendText(parcalar[i]);
                    }

                    alan.AppendText(Environment.NewLine);
                }
            }
        }

        // PENCERE BOYUTU DEĞİŞİNCE MESAJ SATIRLARINI AYARLA
        private void SatirlariYenidenBoyutlandir()
        {
            if (sohbetPaneli == null)
                return;

            int genislik = Math.Max(
                300, sohbetPaneli.ClientSize.Width - 45);

            foreach (Control kontrol in sohbetPaneli.Controls)
            {
                if (!(kontrol is Panel satir))
                    continue;

                satir.Width = genislik;

                if (satir.Controls.Count == 0)
                    continue;

                var baloncuk =
                    satir.Controls[0] as RichTextBox;

                if (baloncuk == null)
                    continue;

                bool ogrenci =
                    baloncuk.BackColor == turkuaz;

                int yeniGenislik = Math.Max(
                    220, (int)(genislik * 0.78));

                baloncuk.Width = yeniGenislik;

                baloncuk.Location = new Point(
                    ogrenci ? genislik - yeniGenislik : 0,
                    0);
            }
        }

        // SOHBETİ AŞAĞI KAYDIR
        private void SohbetiAsagiKaydir()
        {
            if (sohbetPaneli.Controls.Count == 0)
                return;

            Control sonMesaj =
                sohbetPaneli.Controls[
                    sohbetPaneli.Controls.Count - 1];

            sohbetPaneli.ScrollControlIntoView(sonMesaj);
        }

        private void YeniSohbetBaslat()
        {
            if (gonderiliyor)
            {
                XtraMessageBox.Show(
                    "Yanıt hazırlanırken yeni sohbet başlatamazsın.",
                    "Bilgi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            var sonuc = XtraMessageBox.Show(
                "Mevcut sohbet geçmişi silinecek. Yeni sohbet başlatılsın mı?",
                "Yeni Sohbet",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (sonuc != DialogResult.Yes)
                return;

            sohbetPaneli.Controls.Clear();
            sohbetGecmisi.Clear();

            MesajEkle(
                "Merhaba! YKS SMART asistanına hoş geldin. 💜" +
                Environment.NewLine +
                "Yeni sohbetimiz başladı. Sana nasıl yardımcı olabilirim?",
                false);
        }

        // MESAJ GÖNDER
        private async Task MesajGonderAsync()
        {
            if (gonderiliyor)
                return;

            string mesaj = txtMesaj.Text.Trim();

            if (string.IsNullOrWhiteSpace(mesaj))
                return;

            gonderiliyor = true;
            btnGonder.Enabled = false;

            txtMesaj.Clear();

            MesajEkle(mesaj, true);

            sohbetGecmisi.Add(
                "Öğrenci: " + mesaj);

            Panel beklemePaneli = null;

            try
            {
                beklemePaneli = new Panel
                {
                    Width = Math.Max(
                        300, sohbetPaneli.ClientSize.Width - 45),
                    Height = 45,
                    Margin = new Padding(0, 5, 0, 5),
                    BackColor = Color.White
                };

                var bekleme = new Label
                {
                    Text = "YKS SMART yanıt hazırlıyor...",
                    AutoSize = true,
                    Location = new Point(8, 10),
                    ForeColor = Color.FromArgb(112, 76, 160),
                    Font = new Font(
                        "Segoe UI", 10, FontStyle.Italic)
                };

                beklemePaneli.Controls.Add(bekleme);
                sohbetPaneli.Controls.Add(beklemePaneli);

                SohbetiAsagiKaydir();

                var prompt = new StringBuilder();

                prompt.AppendLine(
                    "Sen YKS SMART uygulamasının Türkçe konuşan " +
                    "eğitim asistanısın.");

                prompt.AppendLine(
                    "TYT ve AYT hazırlığında öğrencilere " +
                    "açıklayıcı, motive edici ve gerçekçi destek ver.");

                prompt.AppendLine(
                    "Başlıklar ve önemli noktalar için Markdown kullan.");

                prompt.AppendLine(
                    "Bilmediğin konularda bilgi uydurma.");

                prompt.AppendLine(
                    "Öğrencinin aşağıda verilen gerçek verilerini dikkate al. " +
                    "Önerilerini bu verilere göre kişiselleştir. " +
                    "Verilerde bulunmayan bilgileri uydurma.");

                prompt.AppendLine();
                prompt.AppendLine("=== ÖĞRENCİNİN GÜNCEL VERİLERİ ===");

                string ogrenciBilgileri =
                    ogrenciContext.OgrenciBaglamiOlustur();

                prompt.AppendLine(ogrenciBilgileri);

                prompt.AppendLine("=== ÖĞRENCİ VERİLERİ SONU ===");

                prompt.AppendLine();
                prompt.AppendLine("Önceki konuşmalar:");

                foreach (string satir in sohbetGecmisi)
                    prompt.AppendLine(satir);

                prompt.AppendLine();
                prompt.AppendLine("Asistan:");

                string cevap = await gemini.MesajGonderAsync(
                    prompt.ToString());

                if (beklemePaneli != null)
                {
                    sohbetPaneli.Controls.Remove(beklemePaneli);
                    beklemePaneli.Dispose();
                    beklemePaneli = null;
                }

                MesajEkle(cevap, false);

                sohbetGecmisi.Add(
                    "Asistan: " + cevap);
            }
            catch (Exception ex)
            {
                if (beklemePaneli != null)
                {
                    sohbetPaneli.Controls.Remove(beklemePaneli);
                    beklemePaneli.Dispose();
                }

                MesajEkle(
                    "Bağlantı hatası: " + ex.Message,
                    false);
            }
            finally
            {
                gonderiliyor = false;
                btnGonder.Enabled = true;
                txtMesaj.Focus();
            }
        }
    }
}
