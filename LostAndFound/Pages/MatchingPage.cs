using System;
using System.Data;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class MatchingPage : PageBase
    {
        private readonly DataGridView _grid = UI.MakeGrid();
        private readonly ComboBox _lostCombo = new ComboBox { Left = 15, Top = 45, Width = 560, DropDownStyle = ComboBoxStyle.DropDownList, Font = UI.FontNormal };
        private readonly ComboBox _foundCombo = new ComboBox { Left = 15, Top = 115, Width = 560, DropDownStyle = ComboBoxStyle.DropDownList, Font = UI.FontNormal };

        public MatchingPage()
        {
            var top = new Panel { Height = 115 };
            top.Controls.Add(UI.MakeLabel("Item Matching", 0, 0, UI.FontHeading));
            top.Controls.Add(UI.MakeLabel(
                "Reports are compared automatically when submitted. Matches of " + MatchService.Threshold +
                "% or more are created and the owner is notified.", 0, 38, UI.FontNormal, UI.Gray));

            var runBtn = UI.MakeButton("Run matching now", UI.Primary, 0, 68, 170, 36);
            var detailsBtn = UI.MakeButton("View details", UI.Gray, 180, 68, 130, 36);
            var removeBtn = UI.MakeButton("Remove selected match", UI.Danger, 320, 68, 210, 36);
            runBtn.Click += (s, e) => RunNow();
            detailsBtn.Click += (s, e) => ShowDetails();
            removeBtn.Click += (s, e) => RemoveSelected();
            top.Controls.Add(runBtn);
            top.Controls.Add(detailsBtn);
            top.Controls.Add(removeBtn);

            // Tab 1: all possible matches with their percentage
            var t1 = new TabPage("Possible matches");
            t1.Controls.Add(_grid);

            // Tab 2: manual match
            var t2 = new TabPage("Manual match") { BackColor = System.Drawing.Color.White };
            var manualBtn = UI.MakeButton("Add match", UI.Success, 15, 170, 160, 38);
            manualBtn.Click += (s, e) => AddManual();
            t2.Controls.Add(UI.MakeLabel("Lost item", 15, 20));
            t2.Controls.Add(_lostCombo);
            t2.Controls.Add(UI.MakeLabel("Found item", 15, 90));
            t2.Controls.Add(_foundCombo);
            t2.Controls.Add(manualBtn);

            var tabs = new TabControl { Font = UI.FontNormal };
            tabs.TabPages.Add(t1);
            tabs.TabPages.Add(t2);

            Compose(top, tabs);
            LoadData();
        }

        private void LoadData()
        {
            _grid.DataSource = Db.Query(
                "SELECT m.Id, m.Percentage AS [Match], m.MatchedOn AS [Matched On], " +
                "l.Title AS [Lost Item], lu.FullName AS Owner, f.Title AS [Found Item], fu.FullName AS Finder, " +
                "l.Status AS [Lost Status], f.Status AS [Found Status], m.CreatedAt AS [Date] " +
                "FROM ItemMatches m " +
                "JOIN LostItems l ON l.Id = m.LostItemId JOIN FoundItems f ON f.Id = m.FoundItemId " +
                "JOIN Users lu ON lu.Id = l.ReportedById JOIN Users fu ON fu.Id = f.ReportedById " +
                "ORDER BY m.Percentage DESC, m.Id DESC");

            if (_grid.Columns["Match"] != null)
                _grid.Columns["Match"].DefaultCellStyle.Format = "0'%'";

            Bind(_lostCombo, Db.Query(
                "SELECT Id, '#' || Id || '  ' || Title || '  (' || Category || ', ' || Color || ')' AS Text " +
                "FROM LostItems WHERE Status <> @p0 ORDER BY Id DESC", ItemStatus.Returned));

            Bind(_foundCombo, Db.Query(
                "SELECT Id, '#' || Id || '  ' || Title || '  (' || Category || ', ' || Color || ')' AS Text " +
                "FROM FoundItems WHERE Status <> @p0 ORDER BY Id DESC", ItemStatus.Returned));
        }

        private static void Bind(ComboBox combo, DataTable data)
        {
            combo.DisplayMember = "Text";
            combo.ValueMember = "Id";
            combo.DataSource = data;
        }

        private void RunNow()
        {
            int n = MatchService.RunAll();
            UI.Info(n == 0
                ? "No new possible matches were found."
                : n + " new possible match(es) were created and the owners were notified.");
            LoadData();
        }

        private void ShowDetails()
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a match first."); return; }

            var dt = Db.Query("SELECT LostItemId, FoundItemId, Percentage, MatchedOn FROM ItemMatches WHERE Id = @p0", id.Value);
            if (dt.Rows.Count == 0) return;
            var r = dt.Rows[0];

            var text = "MATCH: " + r["Percentage"] + "%   (matched on: " + r["MatchedOn"] + ")\r\n\r\n" +
                       ItemInfo.Lost(Convert.ToInt32(r["LostItemId"])) + "\r\n" +
                       ItemInfo.Found(Convert.ToInt32(r["FoundItemId"]));
            MessageBox.Show(text, "Match details", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RemoveSelected()
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a match first."); return; }
            if (!UI.Confirm("Remove this possible match?")) return;

            MatchService.RemoveMatch(id.Value);
            LoadData();
        }

        private void AddManual()
        {
            if (_lostCombo.SelectedValue == null || _foundCombo.SelectedValue == null)
            {
                UI.Error("Select both a lost item and a found item.");
                return;
            }

            int pct;
            var error = MatchService.CreateManual(Convert.ToInt32(_lostCombo.SelectedValue),
                                                  Convert.ToInt32(_foundCombo.SelectedValue), out pct);
            if (error != null) { UI.Error(error); return; }

            UI.Info("Match added (" + pct + "%) and the owner was notified.");
            LoadData();
        }
    }
}