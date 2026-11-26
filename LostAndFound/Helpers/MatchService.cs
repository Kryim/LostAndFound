using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound.Helpers
{
    public static class MatchService
    {
        // Attribute weights (total = 100%)
        public const int WeightType = 15;
        public const int WeightColor = 20;
        public const int WeightBrand = 20;
        public const int WeightLocation = 15;
        public const int WeightContent = 30;

        // Minimum percentage for the system to create a possible match automatically
        public const int Threshold = 50;

        private static readonly HashSet<string> StopWords = new HashSet<string>
        {
            "and", "the", "with", "for", "inside", "has", "have", "some", "one", "two",
            "from", "that", "this", "its", "are", "was", "not", "none"
        };

        private static readonly HashSet<string> NoBrand = new HashSet<string>
        {
            "", "none", "n/a", "na", "no brand", "unknown", "unbranded", "-"
        };

        // ---------- The percentage ----------
        // Adds up the weight of every attribute that matches between a lost and a found report.
        // Both rows must come from "SELECT * FROM LostItems / FoundItems".
        public static int Compare(DataRow lost, DataRow found, out string matchedOn)
        {
            int pct = 0;
            var matched = new List<string>();

            // Item type (15%)
            if (Clean(lost["Category"]) != "" && Clean(lost["Category"]) == Clean(found["Category"]))
            {
                pct += WeightType;
                matched.Add("Item Type");
            }

            // Color (20%)
            var color = Clean(lost["Color"]);
            if (color != "" && color != "other" && color == Clean(found["Color"]))
            {
                pct += WeightColor;
                matched.Add("Color");
            }

            // Brand (20%)
            if (BrandMatch(Clean(lost["Brand"]), Clean(found["Brand"])))
            {
                pct += WeightBrand;
                matched.Add("Brand");
            }

            // Location (15%)
            if (LocationMatch(Clean(lost["LocationLost"]), Clean(found["LocationFound"])))
            {
                pct += WeightLocation;
                matched.Add("Location");
            }

            // Content (30%): at least one shared keyword
            if (Words(lost["Content"]).Intersect(Words(found["Content"])).Any())
            {
                pct += WeightContent;
                matched.Add("Content");
            }

            matchedOn = matched.Count == 0 ? "None" : string.Join(", ", matched);
            return pct;
        }

        // ---------- Automatic matching ----------

        // Call right after a LOST report is saved. Returns how many possible matches were created.
        public static int RunForLost(int lostId)
        {
            var lost = Db.Query("SELECT * FROM LostItems WHERE Id = @p0", lostId);
            if (lost.Rows.Count == 0) return 0;

            var found = Db.Query("SELECT * FROM FoundItems WHERE Status <> @p0", ItemStatus.Returned);
            return Scan(lost.Rows.Cast<DataRow>(), found.Rows.Cast<DataRow>());
        }

        // Call right after a FOUND report is saved. Returns how many possible matches were created.
        public static int RunForFound(int foundId)
        {
            var found = Db.Query("SELECT * FROM FoundItems WHERE Id = @p0", foundId);
            if (found.Rows.Count == 0) return 0;

            var lost = Db.Query("SELECT * FROM LostItems WHERE Status <> @p0", ItemStatus.Returned);
            return Scan(lost.Rows.Cast<DataRow>(), found.Rows.Cast<DataRow>());
        }

        // Compares every active lost report with every active found report
        public static int RunAll()
        {
            var lost = Db.Query("SELECT * FROM LostItems WHERE Status <> @p0", ItemStatus.Returned);
            var found = Db.Query("SELECT * FROM FoundItems WHERE Status <> @p0", ItemStatus.Returned);
            return Scan(lost.Rows.Cast<DataRow>(), found.Rows.Cast<DataRow>());
        }

        private static int Scan(IEnumerable<DataRow> losts, IEnumerable<DataRow> founds)
        {
            var foundList = founds.ToList();
            int created = 0;

            foreach (var l in losts)
                foreach (var f in foundList)
                {
                    // a student can't be matched with their own report
                    if (Convert.ToInt32(l["ReportedById"]) == Convert.ToInt32(f["ReportedById"])) continue;

                    string matchedOn;
                    int pct = Compare(l, f, out matchedOn);
                    if (pct < Threshold) continue;
                    if (Exists(Convert.ToInt32(l["Id"]), Convert.ToInt32(f["Id"]))) continue;

                    AddMatch(l, f, pct, matchedOn);
                    created++;
                }
            return created;
        }

        // ---------- Manual matching / removing (admin) ----------

        // Returns an error message, or null if the match was added.
        public static string CreateManual(int lostId, int foundId, out int percentage)
        {
            percentage = 0;
            var lost = Db.Query("SELECT * FROM LostItems WHERE Id = @p0", lostId);
            var found = Db.Query("SELECT * FROM FoundItems WHERE Id = @p0", foundId);

            if (lost.Rows.Count == 0 || found.Rows.Count == 0) return "Item not found.";
            if (lost.Rows[0]["Status"].ToString() == ItemStatus.Returned) return "That lost item was already returned.";
            if (found.Rows[0]["Status"].ToString() == ItemStatus.Returned) return "That found item was already returned.";
            if (Exists(lostId, foundId)) return "These two items are already matched.";

            string matchedOn;
            percentage = Compare(lost.Rows[0], found.Rows[0], out matchedOn);
            AddMatch(lost.Rows[0], found.Rows[0], percentage, matchedOn);
            return null;
        }

        public static void RemoveMatch(int matchId)
        {
            Db.Execute("DELETE FROM ItemMatches WHERE Id = @p0", matchId);
            ResetStatuses();
        }

        // Items that no longer have any possible match go back to Open / Unclaimed
        public static void ResetStatuses()
        {
            Db.Execute("UPDATE LostItems SET Status = @p0 WHERE Status = @p1 AND Id NOT IN (SELECT LostItemId FROM ItemMatches)",
                ItemStatus.Open, ItemStatus.Matched);
            Db.Execute("UPDATE FoundItems SET Status = @p0 WHERE Status = @p1 AND Id NOT IN (SELECT FoundItemId FROM ItemMatches)",
                ItemStatus.Unclaimed, ItemStatus.Matched);
        }

        // ---------- Internals ----------

        private static bool Exists(int lostId, int foundId)
        {
            return Db.Count("SELECT COUNT(*) FROM ItemMatches WHERE LostItemId = @p0 AND FoundItemId = @p1", lostId, foundId) > 0;
        }

        // Saves the match, marks both items as Matched and notifies the owner of the lost item
        private static void AddMatch(DataRow lost, DataRow found, int pct, string matchedOn)
        {
            int lostId = Convert.ToInt32(lost["Id"]);
            int foundId = Convert.ToInt32(found["Id"]);

            Db.Execute("INSERT INTO ItemMatches (LostItemId, FoundItemId, Percentage, MatchedOn, CreatedAt) VALUES (@p0, @p1, @p2, @p3, @p4)",
                lostId, foundId, pct, matchedOn, Db.Now());
            Db.Execute("UPDATE LostItems SET Status = @p0 WHERE Id = @p1 AND Status = @p2", ItemStatus.Matched, lostId, ItemStatus.Open);
            Db.Execute("UPDATE FoundItems SET Status = @p0 WHERE Id = @p1 AND Status = @p2", ItemStatus.Matched, foundId, ItemStatus.Unclaimed);

            NotificationHelper.Notify(Convert.ToInt32(lost["ReportedById"]),
                "Possible match (" + pct + "%) found for your lost item \"" + lost["Title"] +
                "\". Go to Home > My Matches to view the details and submit a claim.");
        }

        private static string Clean(object o)
        {
            return (Convert.ToString(o) ?? "").Trim().ToLower();
        }

        private static bool BrandMatch(string a, string b)
        {
            if (NoBrand.Contains(a) || NoBrand.Contains(b)) return false;
            return a == b || (a.Length >= 3 && b.Contains(a)) || (b.Length >= 3 && a.Contains(b));
        }

        // Locations come from a fixed dropdown, so they must be exactly the same.
        // "Other" never counts as a match.
        private static bool LocationMatch(string a, string b)
        {
            return a != "" && a != "other" && a == b;
        }

        private static HashSet<string> Words(object text)
        {
            var parts = Clean(text).Split(new[] { ' ', ',', '.', ';', '-', '/', '\n', '\r', '(', ')', ':' },
                StringSplitOptions.RemoveEmptyEntries);
            return new HashSet<string>(parts.Where(w => w.Length > 2 && !StopWords.Contains(w)));
        }
    }
}