using System.Data;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class DashboardPage : PageBase
    {
        public DashboardPage()
        {
            int students = Db.Count("SELECT COUNT(*) FROM Users WHERE Role = @p0", Roles.User);
            int activeLost = Db.Count("SELECT COUNT(*) FROM LostItems WHERE Status <> @p0", ItemStatus.Returned);
            int activeFound = Db.Count("SELECT COUNT(*) FROM FoundItems WHERE Status <> @p0", ItemStatus.Returned);
            int pending = Db.Count("SELECT COUNT(*) FROM ClaimRequests WHERE Status = @p0", ClaimStatus.Pending);
            int matches = Db.Count("SELECT COUNT(*) FROM ItemMatches");
            int returned = Db.Count("SELECT COUNT(*) FROM FoundItems WHERE Status = @p0", ItemStatus.Returned);

            var top = new Panel { Height = 150 };
            top.Controls.Add(UI.MakeLabel("Dashboard", 0, 0, UI.FontHeading));
            top.Controls.Add(UI.MakeCard("Students", students.ToString(), UI.Primary, 0, 50));
            top.Controls.Add(UI.MakeCard("Active lost", activeLost.ToString(), UI.Danger, 155, 50));
            top.Controls.Add(UI.MakeCard("Active found", activeFound.ToString(), UI.Warning, 310, 50));
            top.Controls.Add(UI.MakeCard("Pending claims", pending.ToString(), UI.Primary, 465, 50));
            top.Controls.Add(UI.MakeCard("Possible matches", matches.ToString(), UI.Gray, 620, 50));
            top.Controls.Add(UI.MakeCard("Returned", returned.ToString(), UI.Success, 775, 50));

            var gLost = UI.MakeGrid();
            gLost.DataSource = Db.Query(
                "SELECT l.Title AS Item, u.FullName AS Student, l.Status FROM LostItems l " +
                "JOIN Users u ON u.Id = l.ReportedById ORDER BY l.CreatedAt DESC, l.Id DESC LIMIT 10");

            var gFound = UI.MakeGrid();
            gFound.DataSource = Db.Query(
                "SELECT f.Title AS Item, u.FullName AS Student, f.Status FROM FoundItems f " +
                "JOIN Users u ON u.Id = f.ReportedById ORDER BY f.CreatedAt DESC, f.Id DESC LIMIT 10");

            var table = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            table.Controls.Add(Group("Latest lost reports", gLost), 0, 0);
            table.Controls.Add(Group("Latest found reports", gFound), 1, 0);

            Compose(top, table);
        }

        private static GroupBox Group(string title, DataGridView grid)
        {
            var g = new GroupBox { Text = title, Dock = DockStyle.Fill, Font = UI.FontBold };
            grid.Dock = DockStyle.Fill;
            g.Controls.Add(grid);
            return g;
        }
    }
}