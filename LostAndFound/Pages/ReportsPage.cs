using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;

namespace LostAndFound.Pages
{
    public class ReportsPage : PageBase
    {
        private readonly bool _lost;
        private readonly DataGridView _grid = UI.MakeGrid();

        public ReportsPage(bool lost)
        {
            _lost = lost;

            var top = new Panel { Height = 100 };
            top.Controls.Add(UI.MakeLabel(lost ? "Lost Item Reports" : "Found Item Reports", 0, 0, UI.FontHeading));
            var delBtn = UI.MakeButton("Delete selected", UI.Danger, 0, 48, 160, 36);
            var refBtn = UI.MakeButton("Refresh", UI.Gray, 170, 48, 110, 36);
            delBtn.Click += (s, e) => DeleteSelected();
            refBtn.Click += (s, e) => LoadData();
            top.Controls.Add(delBtn);
            top.Controls.Add(refBtn);

            Compose(top, _grid);
            LoadData();
        }

        private void LoadData()
        {
            if (_lost)
                _grid.DataSource = Db.Query(
                    "SELECT l.Id, l.Title AS Item, l.Category AS [Item Type], l.Color, l.Brand, l.Content, l.Description, " +
                    "l.LocationLost AS Location, l.DateLost AS [Date], u.FullName AS Student, u.StudentId, l.Status " +
                    "FROM LostItems l JOIN Users u ON u.Id = l.ReportedById ORDER BY l.CreatedAt DESC, l.Id DESC");
            else
                _grid.DataSource = Db.Query(
                    "SELECT f.Id, f.Title AS Item, f.Category AS [Item Type], f.Color, f.Brand, f.Content, f.Description, " +
                    "f.LocationFound AS Location, f.DateFound AS [Date], u.FullName AS Student, u.StudentId, f.Status " +
                    "FROM FoundItems f JOIN Users u ON u.Id = f.ReportedById ORDER BY f.CreatedAt DESC, f.Id DESC");
        }

        private void DeleteSelected()
        {
            var id = UI.SelectedInt(_grid);
            if (id == null) { UI.Error("Select a report first."); return; }
            if (!UI.Confirm("Delete this report permanently?")) return;

            if (_lost)
            {
                Db.Execute("DELETE FROM ItemMatches WHERE LostItemId = @p0", id.Value);
                Db.Execute("DELETE FROM LostItems WHERE Id = @p0", id.Value);
            }
            else
            {
                Db.Execute("DELETE FROM ItemMatches WHERE FoundItemId = @p0", id.Value);
                Db.Execute("DELETE FROM ClaimRequests WHERE FoundItemId = @p0", id.Value);
                Db.Execute("DELETE FROM FoundItems WHERE Id = @p0", id.Value);
            }

            MatchService.ResetStatuses();   // items left without a match go back to Open / Unclaimed
            LoadData();
        }
    }
}