
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class DashboardControl : XtraUserControl
    {
        private readonly IDenemeRepository denemeRepo;
        private readonly ICalismaRepository calismaRepo;

        private readonly IAyarRepository ayarRepo =
            new SqliteAyarRepository(Veritabani.BaglantiMetni);

        private FlowLayoutPanel kartPaneli;
        private PanelControl sonDenemelerPaneli;
        private FlowLayoutPanel grafikPaneli;
        private PanelControl tytGrafikPaneli;
        private PanelControl aytGrafikPaneli;

        private FlowLayoutPanel calismaGrafikPaneli;
        private PanelControl son7GunGrafikPaneli;
        private PanelControl dersCalismaGrafikPaneli;

        private System.Collections.Generic.List<CalismaKaydi> calismaVerileri =
            new System.Collections.Generic.List<CalismaKaydi>();

        private PanelControl hedefPaneli;

        private LabelControl lblGunlukHedef;
        private LabelControl lblHaftalikHedef;

        private PanelControl barGunlukZemin;
        private PanelControl barHaftalikZemin;

        private PanelControl barGunluk;
        private PanelControl barHaftalik;

        private System.Collections.Generic.List<Deneme> denemeVerileri =
            new System.Collections.Generic.List<Deneme>();

        private LabelControl lblBaslik;
        private LabelControl lblTarih;
        private LabelControl lblSinavaKalan;

        private readonly Color lacivert =
            Color.FromArgb(91, 65, 100);

        private readonly Color turkuaz =
            Color.FromArgb(92, 190, 183);

        private readonly Color arkaPlan =
            Color.FromArgb(248, 241, 247);

        private readonly Color pembe =
            Color.FromArgb(231, 174, 199);

        private readonly Color mor =
            Color.FromArgb(183, 160, 216);

        private readonly Color acikTurkuaz =
            Color.FromArgb(188, 232, 226);

        public DashboardControl(
            IDenemeRepository denemeRepository,
            ICalismaRepository calismaRepository)
        {
            denemeRepo = denemeRepository;
            calismaRepo = calismaRepository;

            ArayuzuOlustur();
            VerileriYukle();
        }

        private void ArayuzuOlustur()
        {
            Dock = DockStyle.Fill;
            BackColor = arkaPlan;

            var ana = new PanelControl
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = arkaPlan
            };

            var ustPanel = new PanelControl
            {
                Location = new Point(0, 0),
                Size = new Size(1100, 115),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = arkaPlan
            };

            lblBaslik = new LabelControl
            {
                Text = "YKS SMART",
                Location = new Point(28, 22)
            };

            lblBaslik.Appearance.Font =
                new Font("Segoe UI", 22, FontStyle.Bold);
            lblBaslik.Appearance.ForeColor = lacivert;

            lblTarih = new LabelControl
            {
                Text = DateTime.Now.ToString("dd MMMM yyyy, dddd"),
                Location = new Point(31, 65)
            };

            lblTarih.Appearance.Font = new Font("Segoe UI", 10);
            lblTarih.Appearance.ForeColor =
                Color.FromArgb(100, 116, 130);

            ustPanel.Controls.Add(lblBaslik);
            ustPanel.Controls.Add(lblTarih);

            // YKS GERİ SAYIM KARTI

            var sinavKart = new PanelControl
            {
                Location = new Point(300, 42),
                Size = new Size(250, 65),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.FromArgb(243, 234, 248)
            };

            lblSinavaKalan = new LabelControl
            {
                Text = "YKS'YE KALAN SÜRE",
                Location = new Point(15, 8),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(220, 18)
            };

            lblSinavaKalan.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            lblSinavaKalan.Appearance.ForeColor = lacivert;

            var lblSinavAciklama = new LabelControl
            {
                Text = "Hesaplanıyor...",
                Name = "lblSinavAciklama",
                Location = new Point(15, 27),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(220, 30)
            };

            lblSinavAciklama.Appearance.Font =
                new Font("Segoe UI", 17, FontStyle.Bold);

            lblSinavAciklama.Appearance.ForeColor = mor;

            sinavKart.Controls.Add(lblSinavaKalan);
            sinavKart.Controls.Add(lblSinavAciklama);

            lblSinavaKalan.Appearance.Font =
                new Font("Segoe UI", 14, FontStyle.Bold);

            lblSinavaKalan.Appearance.ForeColor = mor;

            kartPaneli = new FlowLayoutPanel
            {
                Location = new Point(25, 105),
                Height = 145,
                Width = 1000,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BackColor = arkaPlan,
                WrapContents = false,
                AutoScroll = false
            };

            // GÜNLÜK VE HAFTALIK HEDEF PANELİ

            hedefPaneli = new PanelControl
            {
                Location = new Point(25, 265),
                Width = 1000,
                Height = 90,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            lblGunlukHedef = new LabelControl
            {
                Location = new Point(18, 10),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(440, 20)
            };

            lblHaftalikHedef = new LabelControl
            {
                Location = new Point(510, 10),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(440, 20)
            };

            lblGunlukHedef.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            lblHaftalikHedef.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            lblGunlukHedef.Appearance.ForeColor = lacivert;
            lblHaftalikHedef.Appearance.ForeColor = lacivert;

            // GÜNLÜK HEDEF ÇUBUĞU

            barGunlukZemin = new PanelControl
            {
                Location = new Point(18, 37),
                Size = new Size(440, 14),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.FromArgb(245, 235, 243)
            };

            barGunluk = new PanelControl
            {
                Location = new Point(0, 0),
                Size = new Size(0, 14),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = pembe
            };

            barGunlukZemin.Controls.Add(barGunluk);

            // HAFTALIK HEDEF ÇUBUĞU

            barHaftalikZemin = new PanelControl
            {
                Location = new Point(510, 37),
                Size = new Size(440, 14),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.FromArgb(235, 245, 243)
            };

            barHaftalik = new PanelControl
            {
                Location = new Point(0, 0),
                Size = new Size(0, 14),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = turkuaz
            };

            barHaftalikZemin.Controls.Add(barHaftalik);

            hedefPaneli.Controls.Add(lblGunlukHedef);
            hedefPaneli.Controls.Add(lblHaftalikHedef);
            hedefPaneli.Controls.Add(barGunlukZemin);
            hedefPaneli.Controls.Add(barHaftalikZemin);

            // NET GRAFİKLERİ

            grafikPaneli = new FlowLayoutPanel
            {
                Location = new Point(25, 375),
                Height = 245,
                Width = 1000,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BackColor = arkaPlan,
                WrapContents = false,
                AutoScroll = true
            };

            tytGrafikPaneli = new PanelControl
            {
                Width = 480,
                Height = 225,
                Margin = new Padding(0, 0, 20, 0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            aytGrafikPaneli = new PanelControl
            {
                Width = 480,
                Height = 225,
                Margin = new Padding(0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            tytGrafikPaneli.Paint += (s, e) =>
                GrafikCiz(
                    e.Graphics,
                    tytGrafikPaneli.ClientRectangle,
                    "TYT");

            aytGrafikPaneli.Paint += (s, e) =>
                GrafikCiz(
                    e.Graphics,
                    aytGrafikPaneli.ClientRectangle,
                    "AYT");

            grafikPaneli.Controls.Add(tytGrafikPaneli);
            grafikPaneli.Controls.Add(aytGrafikPaneli);

            // ÇALIŞMA SÜRESİ GRAFİKLERİ

            calismaGrafikPaneli = new FlowLayoutPanel
            {
                Location = new Point(25, 645),
                Height = 245,
                Width = 1000,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BackColor = arkaPlan,
                WrapContents = false,
                AutoScroll = true
            };

            son7GunGrafikPaneli = new PanelControl
            {
                Width = 480,
                Height = 225,
                Margin = new Padding(0, 0, 20, 0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            dersCalismaGrafikPaneli = new PanelControl
            {
                Width = 480,
                Height = 225,
                Margin = new Padding(0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            son7GunGrafikPaneli.Paint += (s, e) =>
                Son7GunGrafikCiz(e.Graphics, son7GunGrafikPaneli.ClientRectangle);

            dersCalismaGrafikPaneli.Paint += (s, e) =>
                DersCalismaGrafikCiz(e.Graphics, dersCalismaGrafikPaneli.ClientRectangle);

            calismaGrafikPaneli.Controls.Add(son7GunGrafikPaneli);
            calismaGrafikPaneli.Controls.Add(dersCalismaGrafikPaneli);

            // SON DENEMELER

            sonDenemelerPaneli = new PanelControl
            {
                Location = new Point(25, 915),
                Width = 1000,
                Height = 300,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            ustPanel.Controls.Add(sinavKart);
            ana.Controls.Add(ustPanel);
            ana.Controls.Add(kartPaneli);
            ana.Controls.Add(hedefPaneli);
            ana.Controls.Add(grafikPaneli);
            ana.Controls.Add(calismaGrafikPaneli);
            ana.Controls.Add(sonDenemelerPaneli);

            ana.AutoScrollMinSize = new Size(0, 1240);

            Controls.Add(ana);

            Resize += (s, e) =>
            {
                kartPaneli.Width = Math.Max(300, Width - 50);
                hedefPaneli.Width = Math.Max(300, Width - 50);
                grafikPaneli.Width = Math.Max(300, Width - 50);
                calismaGrafikPaneli.Width = Math.Max(300, Width - 50);
                sonDenemelerPaneli.Width = Math.Max(300, Width - 50);

                KartGenislikleriniAyarla();
            };
        }

        private PanelControl KartOlustur(
            string baslik,
            string deger,
            string aciklama,
            Color vurgu)
        {
            var kart = new PanelControl
            {
                Width = Math.Max(100, (kartPaneli.ClientSize.Width - 90) / 6),
                Height = 125,
                Margin = new Padding(0, 0, 15, 10),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                BackColor = Color.White
            };

            var lblKartBaslik = new LabelControl
            {
                Text = baslik,
                Location = new Point(17, 14)
            };

            lblKartBaslik.Appearance.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            lblKartBaslik.Appearance.ForeColor =
                Color.FromArgb(100, 116, 130);

            var lblDeger = new LabelControl
            {
                Text = deger,
                Location = new Point(17, 42)
            };

            lblDeger.Appearance.Font =
                new Font("Segoe UI", 23, FontStyle.Bold);

            lblDeger.Appearance.ForeColor = vurgu;

            var lblAciklama = new LabelControl
            {
                Text = aciklama,
                Location = new Point(18, 91)
            };

            lblAciklama.Appearance.Font =
                new Font("Segoe UI", 8);

            if (aciklama.Contains("artış"))
            {
                lblAciklama.Appearance.ForeColor =
                    Color.FromArgb(70, 170, 145);
            }
            else if (aciklama.Contains("düşüş"))
            {
                lblAciklama.Appearance.ForeColor =
                    Color.FromArgb(210, 115, 145);
            }
            else
            {
                lblAciklama.Appearance.ForeColor =
                    Color.FromArgb(130, 130, 140);
            }

            kart.Controls.Add(lblKartBaslik);
            kart.Controls.Add(lblDeger);
            kart.Controls.Add(lblAciklama);

            return kart;
        }
        private void KartGenislikleriniAyarla()
        {
            if (kartPaneli == null) return;

            int kartGenisligi = Math.Max(
                100,
                (kartPaneli.ClientSize.Width - 90) / 6
            );

            foreach (Control kart in kartPaneli.Controls)
            {
                kart.Width = kartGenisligi;
            }
        }

        private string DegisimMetni(double? degisim)
        {
            if (!degisim.HasValue)
                return "Önceki deneme bulunamadı";

            double fark = degisim.Value;

            if (fark > 0)
                return "↑ " + fark.ToString("0.00") + " net artış";

            if (fark < 0)
                return "↓ " + Math.Abs(fark).ToString("0.00") + " net düşüş";

            return "→ Değişim yok";
        }

        public void VerileriYukle()
        {
            try
            {
                kartPaneli.Controls.Clear();

                var denemeler = denemeRepo.Listele()
                    ?? new System.Collections.Generic.List<Deneme>();

                denemeVerileri = denemeler;

                var calismalar = calismaRepo.CalismalariListele()
                    ?? new System.Collections.Generic.List<CalismaKaydi>();

                calismaVerileri = calismalar;

                var gorevler = calismaRepo.GorevleriListele()
                    ?? new System.Collections.Generic.List<Gorev>();

                var bugun = DateTime.Today;

                int toplamDeneme = denemeler.Count;

                double sonTytNet = denemeler
                    .Where(x => x.Tur == "TYT")
                    .OrderByDescending(x => x.Tarih)
                    .ThenByDescending(x => x.Id)
                    .Select(x => (double?)x.ToplamNet)
                    .FirstOrDefault() ?? 0;

                double sonAytNet = denemeler
                    .Where(x => x.Tur == "AYT")
                    .OrderByDescending(x => x.Tarih)
                    .ThenByDescending(x => x.Id)
                    .Select(x => (double?)x.ToplamNet)
                    .FirstOrDefault() ?? 0;

                // Bir önceki TYT denemesi
                var oncekiTytDeneme = denemeler
                    .Where(x => x.Tur == "TYT")
                    .OrderByDescending(x => x.Tarih)
                    .ThenByDescending(x => x.Id)
                    .Skip(1)
                    .FirstOrDefault();

                double? oncekiTytNet = oncekiTytDeneme == null
                    ? (double?)null
                    : (double?)oncekiTytDeneme.ToplamNet;


                // Bir önceki AYT denemesi
                var oncekiAytDeneme = denemeler
                    .Where(x => x.Tur == "AYT")
                    .OrderByDescending(x => x.Tarih)
                    .ThenByDescending(x => x.Id)
                    .Skip(1)
                    .FirstOrDefault();

                double? oncekiAytNet = oncekiAytDeneme == null
                    ? (double?)null
                    : (double?)oncekiAytDeneme.ToplamNet;


                // Net değişimleri
                double? tytDegisim = oncekiTytNet.HasValue
                    ? sonTytNet - oncekiTytNet.Value
                    : (double?)null;

                double? aytDegisim = oncekiAytNet.HasValue
                    ? sonAytNet - oncekiAytNet.Value
                    : (double?)null;

                int bugunDakika = calismalar
                    .Where(x => x.Tarih.Date == bugun)
                    .Sum(x => x.SureDakika);

                DateTime pazartesi =
                    bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));

                int haftaDakika =
                    calismaRepo.HaftalikToplamDakika(pazartesi);

                int tamamlanan = gorevler.Count(x => x.Tamamlandi);
                int bekleyen = gorevler.Count(x => !x.Tamamlandi);

                // GÜNLÜK VE HAFTALIK HEDEF HESAPLAMALARI

                var ayar = ayarRepo.Oku();

                int kalanGun = ayar.KalanGun;

                var sinavYazi = Controls.Find(
                    "lblSinavAciklama", true
                ).FirstOrDefault() as LabelControl;

                if (sinavYazi != null)
                {
                    if (kalanGun > 0)
                        sinavYazi.Text = kalanGun + " GÜN";
                    else if (kalanGun == 0)
                        sinavYazi.Text = "BUGÜN!";
                    else
                        sinavYazi.Text = "TARİH GEÇTİ";
                }

                int gunlukHedef = ayar.GunlukHedefDakika;
                int haftalikHedef = gunlukHedef * 7;

                int gunlukYuzde = gunlukHedef > 0
                    ? (int)Math.Min(
                        100,
                        (long)bugunDakika * 100 / gunlukHedef)
                    : 0;

                int haftalikYuzde = haftalikHedef > 0
                    ? (int)Math.Min(
                        100,
                        (long)haftaDakika * 100 / haftalikHedef)
                    : 0;

                lblGunlukHedef.Text =
                    "GÜNLÜK HEDEF: " +
                    SureMetni(bugunDakika) +
                    " / " +
                    SureMetni(gunlukHedef) +
                    "  (%" + gunlukYuzde + ")";

                lblHaftalikHedef.Text =
                    "HAFTALIK HEDEF: " +
                    SureMetni(haftaDakika) +
                    " / " +
                    SureMetni(haftalikHedef) +
                    "  (%" + haftalikYuzde + ")";

                barGunluk.Width = 440 * gunlukYuzde / 100;
                barHaftalik.Width = 440 * haftalikYuzde / 100;

                // DASHBOARD KARTLARI

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "TOPLAM DENEME",
                        toplamDeneme.ToString(),
                        "Kaydedilmiş denemeler",
                        pembe));

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "SON TYT NETİ",
                        sonTytNet.ToString("0.00"),
                        DegisimMetni(tytDegisim),
                        turkuaz));

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "SON AYT NETİ",
                        sonAytNet.ToString("0.00"),
                        DegisimMetni(aytDegisim),
                        mor));

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "BUGÜNKÜ ÇALIŞMA",
                        SureMetni(bugunDakika),
                        "Bugün kaydedilen süre",
                        pembe));

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "BU HAFTAKİ ÇALIŞMA",
                        SureMetni(haftaDakika),
                        "Pazartesi – bugün",
                        turkuaz));

                kartPaneli.Controls.Add(
                    KartOlustur(
                        "GÖREVLER",
                        tamamlanan + " / " + gorevler.Count,
                        bekleyen + " bekleyen görev",
                        mor));

                SonDenemeleriGoster(denemeler);

                tytGrafikPaneli.Invalidate();
                aytGrafikPaneli.Invalidate();
                son7GunGrafikPaneli.Invalidate();
                dersCalismaGrafikPaneli.Invalidate();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Dashboard verileri yüklenemedi:\n" + ex.Message,
                    "Veri yükleme hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void SonDenemeleriGoster(
            System.Collections.Generic.List<Deneme> denemeler)
        {
            sonDenemelerPaneli.Controls.Clear();

            var baslik = new LabelControl
            {
                Text = "SON DENEMELER",
                Location = new Point(20, 18)
            };

            baslik.Appearance.Font =
                new Font("Segoe UI", 13, FontStyle.Bold);

            baslik.Appearance.ForeColor = lacivert;

            sonDenemelerPaneli.Controls.Add(baslik);

            var liste = denemeler
                .OrderByDescending(x => x.Tarih)
                .ThenByDescending(x => x.Id)
                .Take(5)
                .ToList();

            int y = 65;

            if (liste.Count == 0)
            {
                var bos = new LabelControl
                {
                    Text = "Henüz deneme kaydı bulunmuyor.",
                    Location = new Point(22, y)
                };

                bos.Appearance.ForeColor = Color.Gray;

                sonDenemelerPaneli.Controls.Add(bos);
                return;
            }

            foreach (var deneme in liste)
            {
                string satir =
                    deneme.Tur + "   |   " +
                    deneme.Ad + "   |   " +
                    deneme.Tarih.ToString("dd.MM.yyyy") +
                    "   |   " +
                    deneme.ToplamNet.ToString("0.00") + " net";

                var lbl = new LabelControl
                {
                    Text = satir,
                    Location = new Point(22, y),
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Size = new Size(
                        Math.Max(250, sonDenemelerPaneli.Width - 50),
                        28)
                };

                lbl.Appearance.Font =
                    new Font("Segoe UI", 10);

                lbl.Appearance.ForeColor = lacivert;

                sonDenemelerPaneli.Controls.Add(lbl);

                y += 42;
            }
        }

        private void Son7GunGrafikCiz(Graphics g, Rectangle alan)
        {
            g.Clear(Color.White);

            using (Font baslikFont = new Font("Segoe UI", 11, FontStyle.Bold))
            using (Font yaziFont = new Font("Segoe UI", 8))
            using (Brush baslikFirca = new SolidBrush(lacivert))
            using (Brush yaziFirca = new SolidBrush(Color.Gray))
            using (Brush cubukFirca = new SolidBrush(turkuaz))
            using (Pen eksen = new Pen(Color.LightGray, 1))
            {
                g.DrawString("SON 7 GÜNLÜK ÇALIŞMA", baslikFont, baslikFirca, 15, 12);

                DateTime bugun = DateTime.Today;
                var gunler = Enumerable.Range(0, 7)
                    .Select(i => bugun.AddDays(-6 + i))
                    .ToList();

                var degerler = gunler.Select(gun =>
                    calismaVerileri
                        .Where(x => x.Tarih.Date == gun.Date)
                        .Sum(x => x.SureDakika))
                    .ToList();

                int enYuksek = Math.Max(60, degerler.DefaultIfEmpty(0).Max());
                float sol = 38, ust = 55, alt = alan.Height - 35;
                float grafikYukseklik = alt - ust;
                float sutunGenislik = 34;
                float aralik = (alan.Width - 65) / 7f;

                g.DrawLine(eksen, sol, alt, alan.Width - 15, alt);

                for (int i = 0; i < gunler.Count; i++)
                {
                    float x = sol + i * aralik + (aralik - sutunGenislik) / 2f;
                    float yukseklik = grafikYukseklik * degerler[i] / enYuksek;
                    float y = alt - yukseklik;

                    if (yukseklik > 0)
                        g.FillRectangle(cubukFirca, x, y, sutunGenislik, yukseklik);

                    string saat = degerler[i] >= 60
                        ? (degerler[i] / 60).ToString() + "s"
                        : degerler[i].ToString() + "d";

                    g.DrawString(saat, yaziFont, yaziFirca, x - 2, Math.Max(ust - 2, y - 15));
                    g.DrawString(gunler[i].ToString("dd.MM"), yaziFont, yaziFirca, x - 5, alt + 7);
                }
            }
        }

        private void DersCalismaGrafikCiz(Graphics g, Rectangle alan)
        {
            g.Clear(Color.White);

            using (Font baslikFont = new Font("Segoe UI", 11, FontStyle.Bold))
            using (Font yaziFont = new Font("Segoe UI", 8))
            using (Brush baslikFirca = new SolidBrush(lacivert))
            using (Brush yaziFirca = new SolidBrush(Color.Gray))
            using (Brush cubukFirca = new SolidBrush(mor))
            using (Pen arkaCubuk = new Pen(Color.FromArgb(240, 235, 245), 8))
            {
                g.DrawString("DERSLERE GÖRE ÇALIŞMA", baslikFont, baslikFirca, 15, 12);

                var dersler = calismaVerileri
                    .Where(x => x.Ders != null)
                    .GroupBy(x => x.Ders.Ad)
                    .Select(grup => new
                    {
                        Ders = grup.Key,
                        Dakika = grup.Sum(x => x.SureDakika)
                    })
                    .OrderByDescending(x => x.Dakika)
                    .Take(6)
                    .ToList();

                if (dersler.Count == 0)
                {
                    g.DrawString("Henüz çalışma kaydı bulunmuyor.", yaziFont, yaziFirca, 20, 90);
                    return;
                }

                int enYuksek = Math.Max(1, dersler.Max(x => x.Dakika));
                float etiketX = 15;
                float cubukX = 125;
                float cubukMax = Math.Max(100, alan.Width - cubukX - 65);
                float baslangicY = 58;
                float satirAralik = 25;

                for (int i = 0; i < dersler.Count; i++)
                {
                    float y = baslangicY + i * satirAralik;
                    float genislik = cubukMax * dersler[i].Dakika / enYuksek;

                    string dersAdi = dersler[i].Ders.Length > 15
                        ? dersler[i].Ders.Substring(0, 14) + "…"
                        : dersler[i].Ders;

                    g.DrawString(dersAdi, yaziFont, yaziFirca, etiketX, y - 6);
                    g.DrawLine(arkaCubuk, cubukX, y, cubukX + cubukMax, y);
                    if (genislik > 0)
                        g.FillRectangle(cubukFirca, cubukX, y - 4, genislik, 8);

                    g.DrawString(SureMetni(dersler[i].Dakika), yaziFont, yaziFirca,
                        cubukX + cubukMax + 5, y - 6);
                }
            }
        }

        private string SureMetni(int dakika)
        {
            int saat = dakika / 60;
            int kalanDakika = dakika % 60;

            return saat + " sa " + kalanDakika + " dk";
        }

        private void GrafikCiz(
            Graphics g,
            Rectangle alan,
            string sinavTuru)
        {
            g.Clear(Color.White);

            using (Font baslikFont =
                new Font("Segoe UI", 11, FontStyle.Bold))
            using (Font yaziFont =
                new Font("Segoe UI", 8))
            using (Brush baslikFirca =
                new SolidBrush(lacivert))
            using (Brush yaziFirca =
                new SolidBrush(Color.Gray))
            using (Pen eksen =
                new Pen(Color.LightGray, 1))
            {
                g.DrawString(
                    sinavTuru + " NET GELİŞİMİ",
                    baslikFont,
                    baslikFirca,
                    15, 12);

                var liste = denemeVerileri
                    .Where(x => x.Tur == sinavTuru)
                    .OrderBy(x => x.Tarih)
                    .ThenBy(x => x.Id)
                    .ToList();

                if (liste.Count > 10)
                {
                    liste = liste
                        .Skip(liste.Count - 10)
                        .ToList();
                }

                if (liste.Count == 0)
                {
                    g.DrawString(
                        "Henüz grafik oluşturacak deneme kaydı yok.",
                        yaziFont,
                        yaziFirca,
                        20, 90);

                    return;
                }

                float sol = 45;
                float ust = 55;
                float sag = alan.Width - 20;
                float alt = alan.Height - 35;

                double enYuksek = Math.Max(
                    10,
                    liste.Max(x => x.ToplamNet) * 1.2);

                for (int i = 0; i <= 4; i++)
                {
                    float y = alt - (alt - ust) * i / 4f;

                    g.DrawLine(eksen, sol, y, sag, y);

                    double deger = enYuksek * i / 4;

                    g.DrawString(
                        deger.ToString("0"),
                        yaziFont,
                        yaziFirca,
                        5, y - 7);
                }

                float aralik = liste.Count > 1
                    ? (sag - sol) / (liste.Count - 1)
                    : 0;

                using (Pen cizgi = new Pen(
                    sinavTuru == "TYT" ? turkuaz : mor, 3))
                using (Brush nokta = new SolidBrush(
                    sinavTuru == "TYT" ? turkuaz : mor))
                {
                    PointF onceki = PointF.Empty;

                    for (int i = 0; i < liste.Count; i++)
                    {
                        float x = liste.Count == 1
                            ? (sol + sag) / 2
                            : sol + i * aralik;

                        float y = alt -
                            (float)(liste[i].ToplamNet / enYuksek) *
                            (alt - ust);

                        PointF simdiki = new PointF(x, y);

                        if (i > 0)
                            g.DrawLine(cizgi, onceki, simdiki);

                        g.FillEllipse(
                            nokta,
                            x - 4, y - 4, 8, 8);

                        g.DrawString(
                            liste[i].Tarih.ToString("dd.MM"),
                            yaziFont,
                            yaziFirca,
                            x - 17, alt + 7);

                        onceki = simdiki;
                    }
                }
            }
        }
    }
}
