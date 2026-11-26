using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class UsersPage : PageBase
    {
        private readonly DataGridView _grid = UI.MakeGrid();

        public UsersPage()
        {
            var top = new Panel { Height = 100 };
            top.Controls.Add(UI.MakeLabel("Users", 0, 0, UI.FontHeading));
            var del = UI.MakeButton("Delete selected student", UI.Danger, 0, 48, 210, 36);
            del.Click += (s, e) => DeleteSelected();
            top.Controls.Add(del);

            Compose(top, _grid);
            LoadData();
        }

        private void LoadData()
        {
            _grid.DataSource = Db.Query(
                "SELECT u.Id, u.FullName AS Name, u.Email, u.StudentId, u.Role, u.CreatedAt AS Joined, " +
                "(SELECT COUNT(*) FROM LostItems WHERE ReportedById = u.Id) AS Lost, " +
                "(SELECT COUNT(*) FROM FoundItems WHERE ReportedById = u.Id) AS Found, " +
                "(SELECT COUNT(*) FROM ClaimRequests WHERE ClaimantId = u.Id) AS Claims " +
                "FROM Users u ORDER BY u.Role, u.FullName");
        }

        private void DeleteSelected()
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a user first."); return; }

            var role = _grid.CurrentRow.Cells["Role"].Value.ToString();
            var name = _grid.CurrentRow.Cells["Name"].Value.ToString();
            if (role == Roles.Admin) { UI.Error("Admin accounts can't be deleted here."); return; }
            if (!UI.Confirm("Delete " + name + " and all of their reports and claims?")) return;

            int uid = id.Value;
            Db.Execute("DELETE FROM ItemMatches WHERE LostItemId IN (SELECT Id FROM LostItems WHERE ReportedById = @p0) " +
                       "OR FoundItemId IN (SELECT Id FROM FoundItems WHERE ReportedById = @p0)", uid);
            Db.Execute("DELETE FROM ClaimRequests WHERE ClaimantId = @p0 " +
                       "OR FoundItemId IN (SELECT Id FROM FoundItems WHERE ReportedById = @p0)", uid);
            Db.Execute("DELETE FROM LostItems WHERE ReportedById = @p0", uid);
            Db.Execute("DELETE FROM FoundItems WHERE ReportedById = @p0", uid);
            Db.Execute("DELETE FROM Notifications WHERE UserId = @p0", uid);
            Db.Execute("DELETE FROM Users WHERE Id = @p0", uid);

            // clean up statuses of items that were matched with the deleted student's items
            Db.Execute("UPDATE LostItems SET Status = @p0 WHERE Status = @p1 AND Id NOT IN (SELECT LostItemId FROM ItemMatches)",
                ItemStatus.Open, ItemStatus.Matched);
            Db.Execute("UPDATE FoundItems SET Status = @p0 WHERE Status = @p1 AND Id NOT IN (SELECT FoundItemId FROM ItemMatches)",
                ItemStatus.Unclaimed, ItemStatus.Matched);

            LoadData();
        }
    }
}