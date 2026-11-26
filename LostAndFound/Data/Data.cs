using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Data
{
    public static class Db
    {
        private static readonly string ConnString =
            "Data Source=" + Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lostandfound.db") + ";Version=3;";

        public static string Now()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        // Parameters are written in the SQL as @p0, @p1, @p2... in the order they are passed.
        private static SQLiteCommand Build(SQLiteConnection con, string sql, object[] args)
        {
            var cmd = new SQLiteCommand(sql, con);
            for (int i = 0; i < args.Length; i++)
                cmd.Parameters.AddWithValue("@p" + i, args[i] ?? DBNull.Value);
            return cmd;
        }

        public static DataTable Query(string sql, params object[] args)
        {
            using (var con = new SQLiteConnection(ConnString))
            {
                con.Open();
                using (var cmd = Build(con, sql, args))
                using (var adapter = new SQLiteDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        public static object Scalar(string sql, params object[] args)
        {
            using (var con = new SQLiteConnection(ConnString))
            {
                con.Open();
                using (var cmd = Build(con, sql, args))
                    return cmd.ExecuteScalar();
            }
        }

        public static int Count(string sql, params object[] args)
        {
            var v = Scalar(sql, args);
            return (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
        }

        public static int Execute(string sql, params object[] args)
        {
            using (var con = new SQLiteConnection(ConnString))
            {
                con.Open();
                using (var cmd = Build(con, sql, args))
                    return cmd.ExecuteNonQuery();
            }
        }

        // Runs an INSERT and returns the new row's Id
        public static long Insert(string sql, params object[] args)
        {
            using (var con = new SQLiteConnection(ConnString))
            {
                con.Open();
                using (var cmd = Build(con, sql, args))
                {
                    cmd.ExecuteNonQuery();
                    return con.LastInsertRowId;
                }
            }
        }

        // Adds a column to an existing table if it is missing (upgrades older databases)
        private static void EnsureColumn(string table, string column, string definition)
        {
            var cols = Query("PRAGMA table_info(" + table + ")");
            foreach (DataRow r in cols.Rows)
                if (string.Equals(r["name"].ToString(), column, StringComparison.OrdinalIgnoreCase))
                    return;
            Execute("ALTER TABLE " + table + " ADD COLUMN " + column + " " + definition);
        }

        // Creates the tables and a default admin account
        public static void Init()
        {
            Execute(@"CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                StudentId TEXT,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL,
                CreatedAt TEXT NOT NULL)");

            Execute(@"CREATE TABLE IF NOT EXISTS LostItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Description TEXT NOT NULL,
                Category TEXT NOT NULL,
                Color TEXT NOT NULL DEFAULT '',
                Brand TEXT NOT NULL DEFAULT '',
                Content TEXT NOT NULL DEFAULT '',
                LocationLost TEXT NOT NULL,
                DateLost TEXT NOT NULL,
                Status TEXT NOT NULL,
                ReportedById INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL)");

            Execute(@"CREATE TABLE IF NOT EXISTS FoundItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Description TEXT NOT NULL,
                Category TEXT NOT NULL,
                Color TEXT NOT NULL DEFAULT '',
                Brand TEXT NOT NULL DEFAULT '',
                Content TEXT NOT NULL DEFAULT '',
                LocationFound TEXT NOT NULL,
                DateFound TEXT NOT NULL,
                Status TEXT NOT NULL,
                ReportedById INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL)");

            Execute(@"CREATE TABLE IF NOT EXISTS ItemMatches (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                LostItemId INTEGER NOT NULL,
                FoundItemId INTEGER NOT NULL,
                Percentage INTEGER NOT NULL DEFAULT 0,
                MatchedOn TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL)");

            Execute(@"CREATE TABLE IF NOT EXISTS ClaimRequests (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FoundItemId INTEGER NOT NULL,
                ClaimantId INTEGER NOT NULL,
                Proof TEXT NOT NULL,
                Status TEXT NOT NULL,
                AdminResponse TEXT,
                CreatedAt TEXT NOT NULL)");

            Execute(@"CREATE TABLE IF NOT EXISTS Notifications (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Message TEXT NOT NULL,
                IsRead INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL)");

            // Upgrade databases created by an older version of the app
            EnsureColumn("LostItems", "Color", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("LostItems", "Brand", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("LostItems", "Content", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("FoundItems", "Color", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("FoundItems", "Brand", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("FoundItems", "Content", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn("ItemMatches", "Percentage", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn("ItemMatches", "MatchedOn", "TEXT NOT NULL DEFAULT ''");

            if (Count("SELECT COUNT(*) FROM Users WHERE Role = @p0", Roles.Admin) == 0)
            {
                Insert("INSERT INTO Users (FullName, Email, PasswordHash, Role, CreatedAt) VALUES (@p0, @p1, @p2, @p3, @p4)",
                    "System Admin", "admin@school.com", PasswordHelper.Hash("Admin123!"), Roles.Admin, Now());
            }
        }
    }
}