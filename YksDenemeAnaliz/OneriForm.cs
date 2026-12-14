using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YksDenemeAnaliz.AI;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz
{
    public class OneriForm : XtraForm
    {
        private ComboBoxEdit cmbSinav;
        private SpinEdit spnSaat;
        private SpinEdit spnGun;
        private SimpleButton btnPlan;
        private LabelControl lblBilgi;
        private GridControl grid;
        private GridView view;
        private MemoEdit memo;

        private readonly IDenemeRepository repo = new SqliteDenemeRepository(Veritabani.BaglantiMetni);
        private readonly IPlanRepository planRepo = new SqlitePlanRepository(Veritabani.BaglantiMetni);

        // Plan üretiminde kullanılan ders ağırlıkları (DersId -> ağırlık)
        private readonly Dictionary<int, double> sonAgirlik = new Dictionary<int, double>();

        // Çok biçimlilik: hepsi IOneriMotoru, form hangisinin ne yaptığını bilmiyor
        private readonly List<IOneriMotoru> motorlar = new List<IOneriMotoru>
        {
            new KuralTabanliOneri(),
            new MlNetTahmin()
        };

        // Bir dersin denemelerdeki sonuçları
        private class DersVerisi
        {
            public int Id;
            public string Ad;
            public int SoruSayisi;
            public List<double> Netler = new List<double>();
            public List<int> Dogrular = new List<int>();
            public List<int> Yanlislar = new List<int>();
        }

        public OneriForm()
        {
            Text = "Akıllı Öneriler";
            Width = 1050;
            Height = 750;
            StartPosition = FormStartPosition.CenterParent;

            var panel = new PanelControl { Dock = DockStyle.Top, Height = 80 };
            panel.Controls.Add(new LabelControl { Text = "Sınav:", Location = new System.Drawing.Point(10, 15) });
            cmbSinav = new ComboBoxEdit { Location = new System.Drawing.Point(55, 12), Width = 80 };
            cmbSinav.Properties.Items.AddRange(new object[] { "TYT", "AYT" });
            cmbSinav.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            panel.Controls.Add(new LabelControl { Text = "Haftalık çalışma saati:", Location = new System.Drawing.Point(160, 15) });
            spnSaat = new SpinEdit { Location = new System.Drawing.Point(300, 12), Width = 70 };
            spnSaat.Properties.MinValue = 1;
            spnSaat.Properties.MaxValue = 100;
            spnSaat.Value = 20;

            panel.Controls.Add(new LabelControl { Text = "Günlük en fazla saat:", Location = new System.Drawing.Point(390, 15) });
            spnGun = new SpinEdit { Location = new System.Drawing.Point(510, 12), Width = 60 };
            spnGun.Properties.MinValue = 1;
            spnGun.Properties.MaxValue = 12;
            spnGun.Value = 4;

            btnPlan = new SimpleButton { Text = "Haftalık Plan Oluştur", Location = new System.Drawing.Point(590, 10), Width = 160 };
            btnPlan.Click += PlanOlustur;

            lblBilgi = new LabelControl { Location = new System.Drawing.Point(10, 50) };
            lblBilgi.Appearance.Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold);

            panel.Controls.AddRange(new Control[] { cmbSinav, spnSaat, spnGun, btnPlan, lblBilgi });

            memo = new MemoEdit { Dock = DockStyle.Bottom, Height = 190 };
            memo.Properties.ReadOnly = true;
            memo.Properties.ScrollBars = ScrollBars.Vertical;

            grid = new GridControl { Dock = DockStyle.Fill };
            view = new GridView();
            grid.ViewCollection.Add(view);
            grid.MainView = view;
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ColumnAutoWidth = true;

            Controls.Add(grid);
            Controls.Add(memo);
            Controls.Add(panel);
            panel.BringToFront();
            memo.BringToFront();
            grid.BringToFront();

            cmbSinav.SelectedIndexChanged += (s, e) => OnerileriHesapla();
            spnSaat.EditValueChanged += (s, e) => OnerileriHesapla();
            cmbSinav.SelectedIndex = 0;
        }

        private void OnerileriHesapla()
        {
            string sinav = cmbSinav.Text;
            var ayar = Veritabani.AyarOku();
            string alan = sinav == "TYT" ? "Ortak" : ayar.Alan;
            double hedefToplam = sinav == "TYT" ? ayar.HedefTYT : ayar.HedefAYT;

            int kalanGun =