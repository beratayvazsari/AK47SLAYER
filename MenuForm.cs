using System;
using System.Drawing;
using System.Windows.Forms;

namespace AK47SLAYER
{
    public class MenuForm : Form
    {
        private readonly UserSession user;
        private Label lblWelcome = new Label();

        public MenuForm(UserSession session)
        {
            this.user = session;
            this.Text = "AK47SLAYER - Ana Menü";
            this.ClientSize = new Size(640, 440);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(18, 18, 22);

            // Klasik MenuStrip (Ödev şartı)
            var menuStrip = new MenuStrip();
            var mOyun = new ToolStripMenuItem("Oyun");
            mOyun.DropDownItems.Add("Oyuna Başla", null, (s, e) => OpenGame());
            mOyun.DropDownItems.Add("AK-47 Yükselt", null, (s, e) => OpenShop());
            mOyun.DropDownItems.Add("İstatistikler ve Grafik", null, (s, e) => OpenStats());
            mOyun.DropDownItems.Add("Çıkış", null, (s, e) => this.Close());
            menuStrip.Items.Add(mOyun);
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);

            var lblTitle = new Label { Text = "AK47SLAYER", ForeColor = Color.OrangeRed, Font = new Font("Consolas", 38, FontStyle.Bold), Location = new Point(155, 50), AutoSize = true };
            lblWelcome.Location = new Point(155, 120); lblWelcome.AutoSize = true; lblWelcome.ForeColor = Color.LightGreen; lblWelcome.Font = new Font("Consolas", 13, FontStyle.Bold);

            var btnPlay = MakeBtn("OYUNA GİR", 200, 175, (s, e) => OpenGame());
            var btnShop = MakeBtn("AK-47 YÜKSELT", 200, 235, (s, e) => OpenShop());
            var btnStats = MakeBtn("İSTATİSTİK / GRAFİK", 200, 295, (s, e) => OpenStats());
            var btnExit = MakeBtn("ÇIKIŞ", 200, 355, (s, e) => this.Close());

            this.Controls.AddRange(new Control[] { lblTitle, lblWelcome, btnPlay, btnShop, btnStats, btnExit });
            RefreshHeader();
        }

        private Button MakeBtn(string text, int x, int y, EventHandler click)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(240, 48), BackColor = Color.FromArgb(180, 35, 35), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 12, FontStyle.Bold) };
            b.FlatAppearance.BorderColor = Color.Orange;
            b.Click += click;
            return b;
        }

        public void RefreshHeader()
        {
            lblWelcome.Text = $"Oyuncu: {user.Username}   |   Bakiye: ${user.Money}";
        }

        private void OpenGame()
        {
            this.Hide();
            using (var gf = new GameForm(user))
            {
                gf.ShowDialog();
            }
            DatabaseHelper.SaveUserProgress(user);
            RefreshHeader();
            this.Show();
        }

        private void OpenShop()
        {
            using (var sf = new ShopForm(user))
            {
                sf.ShowDialog();
            }
            DatabaseHelper.SaveUserProgress(user);
            RefreshHeader();
        }

        private void OpenStats()
        {
            using (var st = new StatsForm(user))
            {
                st.ShowDialog();
            }
        }
    }
}
