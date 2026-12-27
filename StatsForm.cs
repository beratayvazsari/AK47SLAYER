using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace AK47SLAYER
{
    public class StatsForm : Form
    {
        private readonly UserSession user;
        private readonly List<MatchRecord> history;

        public StatsForm(UserSession session)
        {
            this.user = session;
            this.history = DatabaseHelper.GetMatchHistory(user.Id);
            this.Text = "AK47SLAYER - İstatistikler, Grafik ve Rapor";
            this.ClientSize = new Size(760, 500);
            this.DoubleBuffered = true;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(20, 20, 26);

            var btnExport = new Button { Text = "RAPORU DOSYAYA KAYDET (.TXT)", Location = new Point(40, 435), Size = new Size(290, 42), BackColor = Color.FromArgb(40, 120, 60), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 11, FontStyle.Bold) };
            var btnClose = new Button { Text = "KAPAT", Location = new Point(540, 435), Size = new Size(180, 42), BackColor = Color.FromArgb(180, 35, 35), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Consolas", 11, FontStyle.Bold) };

            btnExport.Click += ExportToFile;
            btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(btnExport);
            this.Controls.Add(btnClose);
        }

        private void ExportToFile(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog { Filter = "Metin Dosyası (*.txt)|*.txt|CSV Dosyası (*.csv)|*.csv", FileName = $"{user.Username}_AK47SLAYER_Rapor.txt" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"AK47SLAYER OYUNCU RAPORU - {user.Username}");
                    sb.AppendLine($"Tarih: {DateTime.Now}");
                    sb.AppendLine($"Mevcut Bakiye: ${user.Money}");
                    sb.AppendLine("---------------------------------------------");
                    sb.AppendLine("Bölüm\tLeş\tMermi\tSkor\tTarih");
                    foreach (var m in history)
                        sb.AppendLine($"{m.LevelReached}\t{m.Kills}\t{m.Shots}\t{m.Score}\t{m.PlayedAt}");
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Rapor başarıyla kaydedildi!", "Dosyalama");
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.DrawString($"İSTATİSTİK & SKOR GRAFİĞİ - {user.Username.ToUpper()}", new Font("Consolas", 18, FontStyle.Bold), Brushes.Orange, 40, 22);

            if (history.Count == 0)
            {
                g.DrawString("Henüz kayıtlı maç yok. Önce biraz oyna!", new Font("Consolas", 14, FontStyle.Bold), Brushes.White, 175, 210);
                return;
            }

            // Sütun Grafiği (Chart)
            int cx = 60, cy = 80, cw = 640, ch = 260;
            g.DrawRectangle(Pens.Gray, cx, cy, cw, ch);

            var data = history.Take(8).Reverse().ToList();
            int maxScore = Math.Max(100, data.Max(x => x.Score));
            int barW = Math.Min(55, (cw - 40) / data.Count - 12);

            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                int bh = (int)((d.Score / (double)maxScore) * (ch - 45));
                int bx = cx + 25 + i * (barW + 18);
                int by = cy + ch - bh - 20;

                g.FillRectangle(Brushes.OrangeRed, bx, by, barW, bh);
                g.DrawRectangle(Pens.Yellow, bx, by, barW, bh);
                g.DrawString(d.Score.ToString(), new Font("Consolas", 9, FontStyle.Bold), Brushes.LightGreen, bx, by - 16);
                g.DrawString($"B{d.LevelReached}", new Font("Consolas", 9), Brushes.White, bx + 6, cy + ch - 18);
            }

            int totalKills = history.Sum(x => x.Kills);
            int bestScore = history.Max(x => x.Score);
            g.DrawString($"Son {history.Count} Maç  |  Toplam Leş: {totalKills}  |  En Yüksek Skor: {bestScore}",
                         new Font("Consolas", 12, FontStyle.Bold), Brushes.Cyan, 45, 370);
        }
    }
}
