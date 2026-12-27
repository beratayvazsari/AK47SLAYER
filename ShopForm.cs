using System;
using System.Drawing;
using System.Windows.Forms;

namespace AK47SLAYER
{
    public class ShopForm : Form
    {
        private readonly UserSession user;
        private const int maxUpgrade = 6;
        private Label lblMoney = new Label();
        private Label lblDmg = new Label(), lblRng = new Label(), lblMag = new Label(), lblHp = new Label();
        private Button btnDmg = new Button(), btnRng = new Button(), btnMag = new Button(), btnHp = new Button();

        public ShopForm(UserSession session)
        {
            this.user = session;
            this.Text = "AK47SLAYER - Yükseltme Mağazası";
            this.ClientSize = new Size(640, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(20, 20, 26);

            var lblTitle = new Label { Text = "AK-47 YÜKSELTME MAĞAZASI", ForeColor = Color.Orange, Font = new Font("Consolas", 20, FontStyle.Bold), Location = new Point(120, 20), AutoSize = true };
            lblMoney.Location = new Point(235, 62); lblMoney.AutoSize = true; lblMoney.ForeColor = Color.LightGreen; lblMoney.Font = new Font("Consolas", 14, FontStyle.Bold);

            SetupRow(lblDmg, btnDmg, 115, (s, e) => Buy("dmg"));
            SetupRow(lblRng, btnRng, 175, (s, e) => Buy("rng"));
            SetupRow(lblMag, btnMag, 235, (s, e) => Buy("mag"));
            SetupRow(lblHp, btnHp, 295, (s, e) => Buy("hp"));

            var btnClose = new Button { Text = "GERİ DÖN", Location = new Point(200, 355), Size = new Size(240, 45), BackColor = Color.FromArgb(70, 70, 80), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 12, FontStyle.Bold) };
            btnClose.Click += (s, e) => this.Close();

            this.Controls.AddRange(new Control[] { lblTitle, lblMoney, btnClose });
            RefreshUI();
        }

        private void SetupRow(Label lbl, Button btn, int y, EventHandler click)
        {
            lbl.Location = new Point(45, y + 10); lbl.AutoSize = true; lbl.ForeColor = Color.White; lbl.Font = new Font("Consolas", 12, FontStyle.Bold);
            btn.Location = new Point(400, y); btn.Size = new Size(195, 42); btn.BackColor = Color.FromArgb(180, 35, 35); btn.ForeColor = Color.White; btn.FlatStyle = FlatStyle.Flat; btn.Font = new Font("Consolas", 11, FontStyle.Bold);
            btn.Click += click;
            this.Controls.Add(lbl);
            this.Controls.Add(btn);
        }

        private int Cost(int lvl) => 50 + (lvl * 40);

        private void Buy(string type)
        {
            if (type == "dmg" && user.DmgLvl < maxUpgrade && user.Money >= Cost(user.DmgLvl)) { user.Money -= Cost(user.DmgLvl); user.DmgLvl++; }
            else if (type == "rng" && user.RngLvl < maxUpgrade && user.Money >= Cost(user.RngLvl)) { user.Money -= Cost(user.RngLvl); user.RngLvl++; }
            else if (type == "mag" && user.MagLvl < maxUpgrade && user.Money >= Cost(user.MagLvl)) { user.Money -= Cost(user.MagLvl); user.MagLvl++; }
            else if (type == "hp" && user.HpLvl < maxUpgrade && user.Money >= Cost(user.HpLvl)) { user.Money -= Cost(user.HpLvl); user.HpLvl++; }
            DatabaseHelper.SaveUserProgress(user);
            RefreshUI();
        }

        private void RefreshUI()
        {
            lblMoney.Text = $"BAKİYE: ${user.Money}";
            lblDmg.Text = $"HASAR  (Lv.{user.DmgLvl}/{maxUpgrade})  [Güç: {1 + user.DmgLvl}]";
            lblRng.Text = $"MENZİL (Lv.{user.RngLvl}/{maxUpgrade}) [Mesafe: {4.5 + user.RngLvl * 1.5:F1}m]";
            lblMag.Text = $"ŞARJÖR (Lv.{user.MagLvl}/{maxUpgrade}) [Kapasite: {30 + user.MagLvl * 3}]";
            lblHp.Text = $"CAN    (Lv.{user.HpLvl}/{maxUpgrade})  [Max: {100 + user.HpLvl * 25}]";

            SetBtn(btnDmg, user.DmgLvl);
            SetBtn(btnRng, user.RngLvl);
            SetBtn(btnMag, user.MagLvl);
            SetBtn(btnHp, user.HpLvl);
        }

        private void SetBtn(Button b, int lvl)
        {
            b.Text = lvl >= maxUpgrade ? "MAX SEVİYE" : $"YÜKSELT (${Cost(lvl)})";
            b.Enabled = lvl < maxUpgrade && user.Money >= Cost(lvl);
        }
    }
}
