using System.Data;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;

namespace LostAndFound.Pages
{
    public class HomePage : PageBase
    {
        public HomePage()
        {
            var uid = Session.UserId;

            var myLost = Db.Query(
                "SELECT Id, Title AS Item, Category AS [Item Type], Color, Brand, Content, LocationLost AS Location, " +
                "DateLost AS [Date], Status FROM LostItems WHERE ReportedById = @p0 ORDER BY CreatedAt DESC, Id DESC", uid);

            var myFound = Db.Query(
                "SELECT Id, Title AS Item, Category AS [Item Type], Color, Brand, Content, LocationFound AS Location, " +
                "DateFound AS [Date], Status FROM FoundItems WHERE ReportedById = @p0 ORDER BY CreatedAt DESC, Id DESC", uid);

            // possible matches for MY lost items (found-item details stay hidden)
            var myMatches = Db.Query(
                "SELECT m.Percentage AS [Match], l.Title AS [Your Lost Item], f.Category AS [Found Item Type], " +
                "f.LocationFound AS [Found At], f.DateFound AS [Date Found], f.Status AS Status, f.Id AS FoundId " +
                "FROM ItemMatches m JOIN LostItems l ON l.Id = m.LostItemId JOIN FoundItems f ON f.Id = m.FoundItemId " +
                "WHERE l.ReportedById = @p0 ORDER BY m.Percentage DESC, m.Id DESC", uid);

            var myClaims = Db.Query(
                "SELECT c.Id, f.Category AS [Item Type], c.CreatedAt AS Submitted, c.Status, c.AdminResponse AS Response " +
                "FROM ClaimRequests c JOIN FoundItems f ON f.Id = c.FoundItemId " +
                "WHERE c.ClaimantId = @p0 ORDER BY c.CreatedAt DESC, c.Id DESC", uid);

            // public view only: no names, colors, brands or contents
            var recent = Db.Query(
                "SELECT * FROM (" +
                "  SELECT 'Lost' AS Type, l.Category AS [Item Type], l.LocationLost AS Location, l.Status, l.CreatedAt AS Reported FROM LostItems l " +
                "  UNION ALL " +
                "  SELECT 'Found', f.Category, f.LocationFound, f.Status, f.CreatedAt FROM FoundItems f" +
                ") ORDER BY Reported DESC LIMIT 20");

            // ----- header with stat cards -----
            var top = new Panel { Height = 150 };
            top.Controls.Add(UI.MakeLabel("Welcome, " + Session.FullName, 0, 0, UI.FontHeading));
            top.Controls.Add(UI.MakeCard("My lost reports", myLost.Rows.Count.ToString(), UI.Danger, 0, 50));
            top.Controls.Add(UI.MakeCard("My found reports", myFound.Rows.Count.ToString(), UI.Success, 155, 50));
            top.Controls.Add(UI.MakeCard("Possible matches", myMatches.Rows.Count.ToString(), UI.Warning, 310, 50));
            top.Controls.Add(UI.MakeCard("My claims", myClaims.Rows.Count.ToString(), UI.Primary, 465, 50));

            // ----- tabs -----
            var tabs = new TabControl { Font = UI.FontNormal };
            tabs.TabPages.Add(Tab("My Lost Reports", myLost));
            tabs.TabPages.Add(Tab("My Found Reports", myFound));
            tabs.TabPages.Add(MatchesTab(myMatches));
            tabs.TabPages.Add(Tab("My Claims", myClaims));
            tabs.TabPages.Add(Tab("Recently Reported (everyone)", recent));

            if (myMatches.Rows.Count > 0) tabs.SelectedIndex = 2;   // open on My Matches

            Compose(top, tabs);
        }

        private static TabPage Tab(string title, DataTable data)
        {
            var grid = UI.MakeGrid();
            grid.DataSource = data;
            var page = new TabPage(title);
            page.Controls.Add(grid);
            return page;
        }

        private TabPage MatchesTab(DataTable data)
        {
            var grid = UI.MakeGrid();
            grid.DataSource = data;
            UI.HideColumn(grid, "FoundId");
            if (grid.Columns["Match"] != null)
                grid.Columns["Match"].DefaultCellStyle.Format = "0'%'";

            var bar = new Panel { Dock = DockStyle.Top, Height = 50 };
            var btn = UI.MakeButton("Claim selected item", UI.Success, 5, 8, 190, 34);
            btn.Click += (s, e) =>
            {
                var foundId = UI.SelectedInt(grid, "FoundId");
                if (foundId == null) { UI.Error("Select a match first."); return; }
                if (ClaimService.Submit(foundId.Value)) GoTo("Home");
            };
            bar.Controls.Add(btn);
            bar.Controls.Add(UI.MakeLabel(
                "Details of found items are hidden. Claim an item and describe it so the admin can verify it is yours.",
                205, 16, UI.FontNormal, UI.Gray));

            var page = new TabPage("My Matches (" + data.Rows.Count + ")");
            page.Controls.Add(grid);   // fill control first
            page.Controls.Add(bar);
            return page;
        }
    }
}