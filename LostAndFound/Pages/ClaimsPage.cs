using System;
using System.Data;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class ClaimsPage : PageBase
    {
        private readonly DataGridView _grid = UI.MakeGrid();

        public ClaimsPage()
        {
            var top = new Panel { Height = 100 };
            top.Controls.Add(UI.MakeLabel("Claim Requests", 0, 0, UI.FontHeading));
            var details = UI.MakeButton("View details", UI.Primary, 0, 48, 140, 36);
            var approve = UI.MakeButton("Approve", UI.Success, 150, 48, 120, 36);
            var reject = UI.MakeButton("Reject", UI.Danger, 280, 48, 120, 36);
            details.Click += (s, e) => ShowDetails();
            approve.Click += (s, e) => Process(true);
            reject.Click += (s, e) => Process(false);
            top.Controls.Add(details);
            top.Controls.Add(approve);
            top.Controls.Add(reject);

            Compose(top, _grid);
            LoadData();
        }

        private void LoadData()
        {
            _grid.DataSource = Db.Query(
                "SELECT c.Id, c.CreatedAt AS [Date], f.Title AS Item, u.FullName AS Claimant, u.StudentId, " +
                "(SELECT MAX(m.Percentage) || '%' FROM ItemMatches m JOIN LostItems l ON l.Id = m.LostItemId " +
                "  WHERE m.FoundItemId = c.FoundItemId AND l.ReportedById = c.ClaimantId) AS [Match], " +
                "c.Proof, c.Status, c.AdminResponse AS Response " +
                "FROM ClaimRequests c JOIN FoundItems f ON f.Id = c.FoundItemId JOIN Users u ON u.Id = c.ClaimantId " +
                "ORDER BY CASE c.Status WHEN 'Pending' THEN 0 ELSE 1 END, c.CreatedAt DESC, c.Id DESC");
        }

        // Shows the full (hidden) details of the found item next to the claimant's proof
        private void ShowDetails()
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a claim first."); return; }

            var dt = Db.Query(
                "SELECT c.FoundItemId, c.ClaimantId, c.Proof, u.FullName, u.StudentId " +
                "FROM ClaimRequests c JOIN Users u ON u.Id = c.ClaimantId WHERE c.Id = @p0", id.Value);
            if (dt.Rows.Count == 0) return;
            var r = dt.Rows[0];

            int foundId = Convert.ToInt32(r["FoundItemId"]);
            var best = Db.Query(
                "SELECT m.Percentage, m.MatchedOn FROM ItemMatches m JOIN LostItems l ON l.Id = m.LostItemId " +
                "WHERE m.FoundItemId = @p0 AND l.ReportedById = @p1 ORDER BY m.Percentage DESC LIMIT 1",
                foundId, r["ClaimantId"]);

            string systemMatch = best.Rows.Count == 0
                ? "The claimant has no matching lost report."
                : "System match with the claimant's lost report: " + best.Rows[0]["Percentage"] + "% (" + best.Rows[0]["MatchedOn"] + ")";

            var text = ItemInfo.Found(foundId) +
                       "\r\nCLAIMANT\r\nName: " + r["FullName"] + "\r\nStudent ID: " + r["StudentId"] +
                       "\r\n" + systemMatch +
                       "\r\n\r\nPROOF GIVEN BY CLAIMANT\r\n" + r["Proof"];
            MessageBox.Show(text, "Claim details", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Process(bool approve)
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a claim first."); return; }

            var dt = Db.Query(
                "SELECT c.*, f.Title AS ItemTitle FROM ClaimRequests c JOIN FoundItems f ON f.Id = c.FoundItemId WHERE c.Id = @p0",
                id.Value);
            if (dt.Rows.Count == 0 || dt.Rows[0]["Status"].ToString() != ClaimStatus.Pending)
            {
                UI.Error("Only pending claims can be processed.");
                return;
            }

            var claim = dt.Rows[0];
            int foundId = Convert.ToInt32(claim["FoundItemId"]);
            int claimantId = Convert.ToInt32(claim["ClaimantId"]);
            string title = claim["ItemTitle"].ToString();
            string note = null;

            if (approve)
            {
                if (!UI.Confirm("Approve this claim and mark the item as returned?\n\n(Tip: use View details to compare the claimant's proof first.)")) return;
            }
            else
            {
                note = UI.Prompt("Reject claim", "Reason for rejection (optional):");
                if (note == null) return;   // cancelled
            }

            if (approve)
            {
                Db.Execute("UPDATE ClaimRequests SET Status = @p0 WHERE Id = @p1", ClaimStatus.Approved, id.Value);
                Db.Execute("UPDATE FoundItems SET Status = @p0 WHERE Id = @p1", ItemStatus.Returned, foundId);

                // the claimant's own lost reports matched to this item are resolved
                Db.Execute("UPDATE LostItems SET Status = @p0 WHERE ReportedById = @p1 AND Id IN (SELECT LostItemId FROM ItemMatches WHERE FoundItemId = @p2)",
                    ItemStatus.Returned, claimantId, foundId);

                NotificationHelper.Notify(claimantId,
                    "Your claim for \"" + title + "\" was APPROVED. Please visit the lost & found office to collect it.");

                // other owners who had a possible match with this item are told it is gone
                var others = Db.Query(
                    "SELECT l.ReportedById, l.Title FROM ItemMatches m JOIN LostItems l ON l.Id = m.LostItemId " +
                    "WHERE m.FoundItemId = @p0 AND l.Status <> @p1", foundId, ItemStatus.Returned);
                foreach (DataRow o in others.Rows)
                    NotificationHelper.Notify(Convert.ToInt32(o["ReportedById"]),
                        "The possible match for your lost item \"" + o["Title"] + "\" is no longer available because the found item was returned to its owner.");

                Db.Execute("DELETE FROM ItemMatches WHERE FoundItemId = @p0 AND LostItemId IN (SELECT Id FROM LostItems WHERE Status <> @p1)",
                    foundId, ItemStatus.Returned);
                MatchService.ResetStatuses();

                // reject any other pending claims for the same item
                var pending = Db.Query("SELECT Id, ClaimantId FROM ClaimRequests WHERE FoundItemId = @p0 AND Id <> @p1 AND Status = @p2",
                    foundId, id.Value, ClaimStatus.Pending);
                foreach (DataRow o in pending.Rows)
                {
                    Db.Execute("UPDATE ClaimRequests SET Status = @p0, AdminResponse = @p1 WHERE Id = @p2",
                        ClaimStatus.Rejected, "This item was returned to another claimant.", Convert.ToInt32(o["Id"]));
                    NotificationHelper.Notify(Convert.ToInt32(o["ClaimantId"]),
                        "Your claim for a found item was rejected because the item was returned to another claimant.");
                }
            }
            else
            {
                string response = string.IsNullOrWhiteSpace(note) ? null : note;
                Db.Execute("UPDATE ClaimRequests SET Status = @p0, AdminResponse = @p1 WHERE Id = @p2",
                    ClaimStatus.Rejected, response, id.Value);
                NotificationHelper.Notify(claimantId,
                    "Your claim for a found item was REJECTED." + (response == null ? "" : " Reason: " + response));
            }

            UI.Info(approve ? "Claim approved." : "Claim rejected.");
            LoadData();
        }
    }
}