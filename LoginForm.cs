using System;
using System.Drawing;
using System.Windows.Forms;

namespace AK47SLAYER
{
    public class LoginForm : Form
    {
        TextBox txtUser = new TextBox();
        TextBox txtPass = new TextBox();
        Label lblMsg = new Label();

        public LoginForm()
        {
            this.Text = "AK47SLAYER - Giriş / Kayıt";
            this.ClientSize = new Size(420, 320);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(20, 20, 26);

            var lblTitle = new Label { Text = "AK47SLAYER", ForeColor = Color.OrangeRed, Font = new Font("Consolas", 26, FontStyle.Bold), Location = new Point(95, 25), AutoSize = true };
            var lblU = new Label { Text = "Kullanıcı Adı:", ForeColor = Color.White, Location = new Point(55, 95), AutoSize = true, Font = new Font("Consolas", 11) };
            txtUser.Location = new Point(55, 118); txtUser.Size = new Size(310, 26); txtUser.Font = new Font("Consolas", 12);

            var lblP = new Label { Text = "Şifre:", ForeColor = Color.White, Location = new Point(55, 155), AutoSize = true, Font = new Font("Consolas", 11) };
            txtPass.Location = new Point(55, 178); txtPass.Size = new Size(310, 26); txtPass.Font = new Font("Consolas", 12); txtPass.UseSystemPasswordChar = true;

            var btnLogin = new Button { Text = "GİRİŞ YAP", Location = new Point(55, 225), Size = new Size(148, 42), BackColor = Color.FromArgb(180, 35, 35), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 11, FontStyle.Bold) };
            var btnReg = new Button { Text = "KAYIT OL", Location = new Point(217, 225), Size = new Size(148, 42), BackColor = Color.FromArgb(40, 120, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 11, FontStyle.Bold) };

            lblMsg.Location = new Point(55, 280); lblMsg.Size = new Size(310, 30); lblMsg.ForeColor = Color.Orange; lblMsg.Font = new Font("Consolas", 9.5f);

            btnLogin.Click += (s, e) =>
            {
                var session = DatabaseHelper.Login(txtUser.Text, txtPass.Text);
                if (session == null) { lblMsg.Text = "Hatalı kullanıcı adı veya şifre!"; return; }
                this.Hide();
                var menu = new MenuForm(session);
                menu.FormClosed += (ms, me) => this.Close();
                menu.Show();
            };

            btnReg.Click += (s, e) =>
            {
                if (DatabaseHelper.Register(txtUser.Text, txtPass.Text, out string err))
                {
                    lblMsg.ForeColor = Color.LightGreen;
                    lblMsg.Text = "Kayıt başarılı! Şimdi giriş yapabilirsin.";
                }
                else
                {
                    lblMsg.ForeColor = Color.Orange;
                    lblMsg.Text = err;
                }
            };

            this.Controls.AddRange(new Control[] { lblTitle, lblU, txtUser, lblP, txtPass, btnLogin, btnReg, lblMsg });
        }
    }
}
