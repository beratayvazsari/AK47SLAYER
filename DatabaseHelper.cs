using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace AK47SLAYER
{
    public class UserSession
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public int Money { get; set; }
        public int DmgLvl { get; set; }
        public int RngLvl { get; set; }
        public int MagLvl { get; set; }
        public int HpLvl { get; set; }
    }

    public class MatchRecord
    {
        public int Id { get; set; }
        public int LevelReached { get; set; }
        public int Kills { get; set; }
        public int Shots { get; set; }
        public int Score { get; set; }
        public string PlayedAt { get; set; }
    }

    public static class DatabaseHelper
    {
        private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ak47slayer.db");
        private static readonly string ConnStr = $"Data Source={DbPath}";

        public static void Initialize()
        {
            using (var conn = new SqliteConnection(ConnStr))
            {
                conn.Open();
                string sql = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    Money INTEGER DEFAULT 0,
                    DmgLvl INTEGER DEFAULT 0,
                    RngLvl INTEGER DEFAULT 0,
                    MagLvl INTEGER DEFAULT 0,
                    HpLvl INTEGER DEFAULT 0
                );
                CREATE TABLE IF NOT EXISTS MatchHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    LevelReached INTEGER NOT NULL,
                    Kills INTEGER NOT NULL,
                    Shots INTEGER NOT NULL,
                    Score INTEGER NOT NULL,
                    PlayedAt TEXT NOT NULL,
                    FOREIGN KEY(UserId) REFERENCES Users(Id)
                );";
                using (var cmd = new SqliteCommand(sql, conn))
                    cmd.ExecuteNonQuery();
            }
        }

        private static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                var sb = new StringBuilder();
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool Register(string username, string password, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(username) || password.Length < 4)
            {
                error = "Kullanıcı adı boş olamaz ve şifre en az 4 karakter olmalıdır.";
                return false;
            }
            try
            {
                using (var conn = new SqliteConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new SqliteCommand("INSERT INTO Users (Username, PasswordHash) VALUES (@u, @p)", conn);
                    cmd.Parameters.AddWithValue("@u", username.Trim());
                    cmd.Parameters.AddWithValue("@p", HashPassword(password));
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SqliteException)
            {
                error = "Bu kullanıcı adı zaten alınmış.";
                return false;
            }
        }

        public static UserSession Login(string username, string password)
        {
            using (var conn = new SqliteConnection(ConnStr))
            {
                conn.Open();
                var cmd = new SqliteCommand("SELECT Id, Username, Money, DmgLvl, RngLvl, MagLvl, HpLvl FROM Users WHERE Username=@u AND PasswordHash=@p", conn);
                cmd.Parameters.AddWithValue("@u", username.Trim());
                cmd.Parameters.AddWithValue("@p", HashPassword(password));
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        return new UserSession
                        {
                            Id = r.GetInt32(0),
                            Username = r.GetString(1),
                            Money = r.GetInt32(2),
                            DmgLvl = r.GetInt32(3),
                            RngLvl = r.GetInt32(4),
                            MagLvl = r.GetInt32(5),
                            HpLvl = r.GetInt32(6)
                        };
                    }
                }
            }
            return null;
        }

        public static void SaveUserProgress(UserSession u)
        {
            using (var conn = new SqliteConnection(ConnStr))
            {
                conn.Open();
                var cmd = new SqliteCommand("UPDATE Users SET Money=@m, DmgLvl=@d, RngLvl=@r, MagLvl=@mag, HpLvl=@hp WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@m", u.Money);
                cmd.Parameters.AddWithValue("@d", u.DmgLvl);
                cmd.Parameters.AddWithValue("@r", u.RngLvl);
                cmd.Parameters.AddWithValue("@mag", u.MagLvl);
                cmd.Parameters.AddWithValue("@hp", u.HpLvl);
                cmd.Parameters.AddWithValue("@id", u.Id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void AddMatchRecord(int userId, int levelReached, int kills, int shots, int score)
        {
            using (var conn = new SqliteConnection(ConnStr))
            {
                conn.Open();
                var cmd = new SqliteCommand("INSERT INTO MatchHistory (UserId, LevelReached, Kills, Shots, Score, PlayedAt) VALUES (@u, @l, @k, @s, @sc, @dt)", conn);
                cmd.Parameters.AddWithValue("@u", userId);
                cmd.Parameters.AddWithValue("@l", levelReached);
                cmd.Parameters.AddWithValue("@k", kills);
                cmd.Parameters.AddWithValue("@s", shots);
                cmd.Parameters.AddWithValue("@sc", score);
                cmd.Parameters.AddWithValue("@dt", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                cmd.ExecuteNonQuery();
            }
        }

        public static List<MatchRecord> GetMatchHistory(int userId)
        {
            var list = new List<MatchRecord>();
            using (var conn = new SqliteConnection(ConnStr))
            {
                conn.Open();
                var cmd = new SqliteCommand("SELECT Id, LevelReached, Kills, Shots, Score, PlayedAt FROM MatchHistory WHERE UserId=@u ORDER BY Id DESC LIMIT 10", conn);
                cmd.Parameters.AddWithValue("@u", userId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new MatchRecord
                        {
                            Id = r.GetInt32(0),
                            LevelReached = r.GetInt32(1),
                            Kills = r.GetInt32(2),
                            Shots = r.GetInt32(3),
                            Score = r.GetInt32(4),
                            PlayedAt = r.GetString(5)
                        });
                    }
                }
            }
            return list;
        }
    }
}
