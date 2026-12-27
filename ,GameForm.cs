using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AK47SLAYER
{
    public class GameForm : Form
    {
        private readonly UserSession user;
        enum ScreenState { Playing, Dead }
        ScreenState state = ScreenState.Playing;

        double px = 1.5, py = 1.5, pa = 0;
        int hp = 100, ammo = 30, level = 1;
        int muzzleTimer = 0, recoil = 0, shootCooldown = 0, damageFlash = 0;
        bool[] keys = new bool[256];

        int MaxHp => 100 + (user.HpLvl * 25);
        int MaxAmmo => 30 + (user.MagLvl * 3);
        int WeaponDamage => 1 + user.DmgLvl;
        double WeaponRange => 4.5 + (user.RngLvl * 1.5);

        int sessionKills = 0, sessionShots = 0;

        class Enemy
        {
            public double X, Y;
            public int Hp, MaxHp, Type;
            public bool Alive = true;
            public int HitFlash = 0;
        }
        List<Enemy> enemies = new List<Enemy>();

        string[][] maps = new string[][]
        {
            new[] { "##########","#........#","#..##....#","#........#","#....#...#","#..#.#...#","#........#","#...##...#","#........#","##########" },
            new[] { "##########","#...#....#","#.#.#.##.#","#.#......#","#...##...#","#.###..#.#","#......#.#","#.##.#...#","#....#...#","##########" },
            new[] { "##########","#.#....#.#","#.#.##.#.#","#........#","##.#..#.##","#........#","#.##..##.#","#..#..#..#","#........#","##########" }
        };

        Button btnRestart = new Button();
        Button btnDeadShop = new Button();
        Button btnDeadMenu = new Button();
        System.Windows.Forms.Timer gameTimer = new System.Windows.Forms.Timer();
        Random rnd = new Random();

        public GameForm(UserSession session)
        {
            this.user = session;
            this.Text = "AK47SLAYER";
            this.ClientSize = new Size(800, 500);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 18, 22);

            SetupBtn(btnRestart, "YENİDEN BAŞLA", 280, 250, (s, e) => StartNewGame());
            SetupBtn(btnDeadShop, "YÜKSELTMELER", 280, 310, (s, e) => { using (var sf = new ShopForm(user)) sf.ShowDialog(); });
            SetupBtn(btnDeadMenu, "ANA MENÜYE DÖN", 280, 370, (s, e) => this.Close());
            this.Controls.AddRange(new Control[] { btnRestart, btnDeadShop, btnDeadMenu });

            this.KeyDown += (s, e) => {
                if (e.KeyValue < 256) keys[e.KeyValue] = true;
                if (state == ScreenState.Playing)
                {
                    if (e.KeyCode == Keys.R) ammo = MaxAmmo;
                    if (e.KeyCode == Keys.U) { gameTimer.Stop(); using (var sf = new ShopForm(user)) sf.ShowDialog(); gameTimer.Start(); this.Focus(); }
                    if (e.KeyCode == Keys.Escape) { SaveMatch(); this.Close(); }
                }
            };
            this.KeyUp += (s, e) => { if (e.KeyValue < 256) keys[e.KeyValue] = false; };
            this.MouseDown += (s, e) => { if (state == ScreenState.Playing && e.Button == MouseButtons.Left) Shoot(); };

            gameTimer.Interval = 30;
            gameTimer.Tick += GameLoop;
            StartNewGame();
            gameTimer.Start();
        }

        private void SetupBtn(Button b, string t, int x, int y, EventHandler c)
        {
            b.Text = t; b.Size = new Size(240, 48); b.Location = new Point(x, y);
            b.Font = new Font("Consolas", 12, FontStyle.Bold);
            b.BackColor = Color.FromArgb(180, 35, 35); b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.Orange;
            b.Click += c; b.Visible = false;
        }

        private void SaveMatch()
        {
            int score = sessionKills * 25 + level * 100;
            DatabaseHelper.SaveUserProgress(user);
            DatabaseHelper.AddMatchRecord(user.Id, level, sessionKills, sessionShots, score);
        }

        private void StartNewGame()
        {
            level = 1; sessionKills = 0; sessionShots = 0;
            hp = MaxHp; ammo = MaxAmmo; damageFlash = 0;
            state = ScreenState.Playing;
            btnRestart.Visible = btnDeadShop.Visible = btnDeadMenu.Visible = false;
            LoadLevel(level);
            this.Focus();
        }

        private void LoadLevel(int lvl)
        {
            px = 1.5; py = 1.5; pa = 0;
            enemies.Clear();
            int enemyHp = lvl == 1 ? 3 : lvl == 2 ? 5 : 8;
            while (enemies.Count < 2 + lvl)
            {
                double ex = rnd.Next(2, 9) + 0.5, ey = rnd.Next(2, 9) + 0.5;
                if (!IsWall(ex, ey) && Math.Sqrt((ex - px) * (ex - px) + (ey - py) * (ey - py)) > 2.5)
                    enemies.Add(new Enemy { X = ex, Y = ey, Hp = enemyHp, MaxHp = enemyHp, Type = lvl });
            }
        }

        private bool IsWall(double x, double y)
        {
            int mx = (int)x, my = (int)y;
            var map = maps[level - 1];
            return mx < 0 || my < 0 || my >= map.Length || mx >= map[0].Length || map[my][mx] == '#';
        }

        private bool HasLineOfSight(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1, dist = Math.Sqrt(dx * dx + dy * dy);
            int steps = (int)(dist / 0.08);
            for (int i = 1; i < steps; i++)
                if (IsWall(x1 + dx * (i / (double)steps), y1 + dy * (i / (double)steps))) return false;
            return true;
        }

        private void Shoot()
        {
            if (ammo <= 0 || shootCooldown > 0) return;
            ammo--; sessionShots++; shootCooldown = 5; muzzleTimer = 3; recoil = 14;
            Enemy hit = null; double bestDist = WeaponRange;
            foreach (var en in enemies.Where(e => e.Alive))
            {
                double dx = en.X - px, dy = en.Y - py, dist = Math.Sqrt(dx * dx + dy * dy);
                double angle = Math.Atan2(dy, dx) - pa;
                while (angle > Math.PI) angle -= 2 * Math.PI;
                while (angle < -Math.PI) angle += 2 * Math.PI;
                if (Math.Abs(angle) < 0.14 && dist < bestDist && HasLineOfSight(px, py, en.X, en.Y)) { bestDist = dist; hit = en; }
            }
            if (hit != null)
            {
                hit.Hp -= WeaponDamage; hit.HitFlash = 3;
                if (hit.Hp <= 0)
                {
                    hit.Alive = false; sessionKills++; user.Money += 25;
                    if (enemies.All(e => !e.Alive))
                    {
                        user.Money += 100;
                        if (level < 3)
                        {
                            level++; hp = MaxHp; ammo = MaxAmmo;
                            MessageBox.Show($"Bölüm {level - 1} Temizlendi! (+$100)\nCan ve şarjör yenilendi!", "AK47SLAYER");
                            LoadLevel(level);
                        }
                        else
                        {
                            SaveMatch();
                            MessageBox.Show("TEBRİKLER! 3 bölümü de temizledin! (+$100)", "ZAFER");
                            this.Close();
                        }
                    }
                }
            }
        }

        private void GameLoop(object sender, EventArgs e)
        {
            if (state != ScreenState.Playing) return;
            double ms = 0.08, rs = 0.07;
            if (keys[(int)Keys.A] || keys[(int)Keys.Left]) pa -= rs;
            if (keys[(int)Keys.D] || keys[(int)Keys.Right]) pa += rs;
            double nx = px, ny = py;
            if (keys[(int)Keys.W] || keys[(int)Keys.Up]) { nx += Math.Cos(pa) * ms; ny += Math.Sin(pa) * ms; }
            if (keys[(int)Keys.S] || keys[(int)Keys.Down]) { nx -= Math.Cos(pa) * ms; ny -= Math.Sin(pa) * ms; }
            if (!IsWall(nx, py)) px = nx;
            if (!IsWall(px, ny)) py = ny;
            if (keys[(int)Keys.Space]) Shoot();
            if (shootCooldown > 0) shootCooldown--;
            if (muzzleTimer > 0) muzzleTimer--;
            if (recoil > 0) recoil -= 3;
            if (damageFlash > 0) damageFlash--;

            foreach (var en in enemies.Where(x => x.Alive))
            {
                if (en.HitFlash > 0) en.HitFlash--;
                double dx = px - en.X, dy = py - en.Y, dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > 0.8)
                {
                    double ex = en.X + (dx / dist) * 0.018, ey = en.Y + (dy / dist) * 0.018;
                    if (!IsWall(ex, en.Y)) en.X = ex;
                    if (!IsWall(en.X, ey)) en.Y = ey;
                }
                else if (rnd.Next(15) == 0)
                {
                    hp = Math.Max(0, hp - 10); damageFlash = 5;
                    if (hp <= 0)
                    {
                        SaveMatch();
                        state = ScreenState.Dead;
                        btnRestart.Visible = btnDeadShop.Visible = btnDeadMenu.Visible = true;
                        this.Invalidate();
                        return;
                    }
                }
            }
            this.Invalidate();
        }

        private void DrawEnemyModel(Graphics g, int sx, int size, double dist, Enemy en, int w, int h, int step, double[] zBuffer)
        {
            int top = h / 2 - size / 2, left = sx - size / 2, right = sx + size / 2;
            int sc = Math.Max(0, left / step), ec = Math.Min(zBuffer.Length - 1, right / step);
            using (Region clip = new Region())
            {
                clip.MakeEmpty(); bool vis = false;
                for (int c = sc; c <= ec; c++) if (dist < zBuffer[c]) { clip.Union(new Rectangle(c * step, 0, step, h)); vis = true; }
                if (!vis) return;
                Region old = g.Clip; g.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Intersect);
                bool hit = en.HitFlash > 0;
                Color c1 = hit ? Color.White : en.Type == 1 ? Color.FromArgb(145, 32, 32) : en.Type == 2 ? Color.FromArgb(65, 130, 55) : Color.FromArgb(40, 35, 55);
                Color c2 = hit ? Color.LightGray : en.Type == 1 ? Color.FromArgb(55, 55, 65) : en.Type == 2 ? Color.FromArgb(65, 50, 40) : Color.FromArgb(140, 40, 190);
                using (var b1 = new SolidBrush(c1)) using (var b2 = new SolidBrush(c2))
                {
                    g.FillRectangle(b2, left + size * 0.22f, top + size * 0.70f, size * 0.18f, size * 0.30f);
                    g.FillRectangle(b2, left + size * 0.60f, top + size * 0.70f, size * 0.18f, size * 0.30f);
                    g.FillRectangle(b1, left + size * 0.20f, top + size * 0.32f, size * 0.60f, size * 0.40f);
                    g.FillEllipse(b1, left + size * 0.27f, top + size * 0.04f, size * 0.46f, size * 0.30f);
                    g.FillEllipse(en.Type == 2 ? Brushes.Chartreuse : en.Type == 3 ? Brushes.Red : Brushes.Yellow, left + size * 0.36f, top + size * 0.14f, size * 0.09f, size * 0.07f);
                    g.FillEllipse(en.Type == 2 ? Brushes.Chartreuse : en.Type == 3 ? Brushes.Red : Brushes.Yellow, left + size * 0.55f, top + size * 0.14f, size * 0.09f, size * 0.07f);
                }
                float bw = Math.Max(28, size * 0.6f);
                g.FillRectangle(Brushes.Black, sx - bw / 2f, top - 12, bw, 6);
                g.FillRectangle(Brushes.LimeGreen, sx - bw / 2f + 1, top - 11, (bw - 2) * Math.Max(0, en.Hp / (float)en.MaxHp), 4);
                g.Clip = old;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; int w = ClientSize.Width, h = ClientSize.Height;
            if (state == ScreenState.Dead)
            {
                g.FillRectangle(new SolidBrush(Color.FromArgb(45, 0, 0)), 0, 0, w, h);
                g.DrawString("ÖLDÜN!", new Font("Consolas", 52, FontStyle.Bold), Brushes.Red, 270, 130);
                g.DrawString($"BAKİYE: ${user.Money}", new Font("Consolas", 14, FontStyle.Bold), Brushes.LightGreen, 340, 210);
                return;
            }

            g.FillRectangle(new SolidBrush(Color.FromArgb(40, 40, 50)), 0, 0, w, h / 2);
            g.FillRectangle(new SolidBrush(Color.FromArgb(30, 25, 25)), 0, h / 2, w, h / 2);
            double fov = 0.9; int step = 4; int numCols = w / step + 1; double[] zBuffer = new double[numCols];
            for (int i = 0; i < numCols; i++)
            {
                int x = i * step; double rayAngle = (pa - fov / 2.0) + (x / (double)w) * fov, dist = 0; bool hit = false;
                while (!hit && dist < 12) { dist += 0.05; if (IsWall(px + Math.Cos(rayAngle) * dist, py + Math.Sin(rayAngle) * dist)) hit = true; }
                dist *= Math.Cos(rayAngle - pa); zBuffer[i] = dist;
                int wallH = (int)(h / Math.Max(0.2, dist));
                int shade = Math.Max(30, Math.Min(200, (int)(220 - dist * 20)));
                Color wc = level == 1 ? Color.FromArgb(shade, shade / 3, shade / 3) : level == 2 ? Color.FromArgb(shade / 3, shade, shade / 2) : Color.FromArgb(shade, shade / 2, shade / 4);
                using (var b = new SolidBrush(wc)) g.FillRectangle(b, x, (h - wallH) / 2, step, wallH);
            }

            foreach (var en in enemies.Where(x => x.Alive).OrderByDescending(e1 => Math.Pow(e1.X - px, 2) + Math.Pow(e1.Y - py, 2)))
            {
                double dx = en.X - px, dy = en.Y - py, dist = Math.Sqrt(dx * dx + dy * dy), angle = Math.Atan2(dy, dx) - pa;
                while (angle > Math.PI) angle -= 2 * Math.PI; while (angle < -Math.PI) angle += 2 * Math.PI;
                if (Math.Abs(angle) < fov / 2 + 0.15)
                    DrawEnemyModel(g, (int)((0.5 + angle / fov) * w), Math.Min(280, (int)(h / Math.Max(0.3, dist * Math.Cos(angle)) * 0.72)), dist * Math.Cos(angle), en, w, h, step, zBuffer);
            }

            if (damageFlash > 0) g.FillRectangle(new SolidBrush(Color.FromArgb(90, 220, 0, 0)), 0, 0, w, h);
            g.DrawLine(Pens.Lime, w / 2 - 8, h / 2, w / 2 + 8, h / 2); g.DrawLine(Pens.Lime, w / 2, h / 2 - 8, w / 2, h / 2 + 8);
            int gx = w / 2 + 20, gy = h - 140 + recoil;
            if (muzzleTimer > 0) g.FillEllipse(Brushes.Yellow, gx - 10, gy - 25, 45, 45);
            g.FillRectangle(Brushes.SaddleBrown, gx + 10, gy + 50, 38, 90);
            g.FillRectangle(Brushes.DimGray, gx + 4, gy, 24, 95);
            g.FillRectangle(Brushes.SaddleBrown, gx + 2, gy + 15, 28, 30);
            g.FillRectangle(Brushes.Black, gx + 12, gy - 35, 8, 40);

            int barX = 20, barY = 18, barW = 200, barH = 22;
            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 30, 30, 30)), barX, barY, barW, barH);
            g.FillRectangle(hp > MaxHp * 0.5 ? Brushes.LimeGreen : Brushes.OrangeRed, barX, barY, (int)(barW * (hp / (double)MaxHp)), barH);
            g.DrawRectangle(Pens.White, barX, barY, barW, barH);
            g.DrawString($"CAN: {hp}/{MaxHp}", new Font("Consolas", 11, FontStyle.Bold), Brushes.White, barX + 42, barY + 2);
            g.DrawString($"${user.Money}", new Font("Consolas", 16, FontStyle.Bold), Brushes.LightGreen, w - 110, 18);
            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 0, 0, 0)), 0, h - 40, w, 40);
            g.DrawString($"BÖLÜM: {level}/3   AK-47: {ammo}/{MaxAmmo}   LEŞ: {sessionKills}   [R: Doldur | U: Yükselt | ESC: Menü]", new Font("Consolas", 11.5f, FontStyle.Bold), Brushes.Gold, 16, h - 29);
        }
    }
}
