using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class SearchPage : PageBase
    {
        private readonly DataGridView _grid = UI.MakeGrid();
        private readonly ComboBox _location, _type, _show;

        public SearchPage()
        {
            var top = new Panel { Height = 135 };
            top.Controls.Add(UI.MakeLabel("Search Items", 0, 0, UI.FontHeading));

            top.Controls.Add(UI.MakeLabel("Location", 0, 42));
            _location = UI.MakeCombo(0, 64, 260, new[] { "All" }.Concat(Locations.All));
            top.Controls.Add(UI.MakeLabel("Item type", 270, 42));
            _type = UI.MakeCombo(270, 64, 170, new[] { "All" }.Concat(Categories.All));
            top.Controls.Add(UI.MakeLabel("Show", 450, 42));
            _show = UI.MakeCombo(450, 64, 110, new[] { "All", "Lost", "Found" });

            var searchBtn = UI.MakeButton("Search", UI.Primary, 575, 61, 100, 32);
            var claimBtn = UI.MakeButton("Claim selected item", UI.Success, 685, 61, 190, 32);
            searchBtn.Click += (s, e) => LoadData();
            claimBtn.Click += (s, e) => ClaimSelected();

            top.Controls.Add(_location);
            top.Controls.Add(_type);
            top.Controls.Add(_show);
            top.Controls.Add(searchBtn);
            top.Controls.Add(claimBtn);
            top.Controls.Add(UI.MakeLabel(
                "For security, only the item type, location and date are shown. Other details stay private and are verified when you claim an item.",
                0, 105, UI.FontNormal, UI.Gray));

            Compose(top, _grid);
            LoadData();
        }

        private void LoadData()
        {
            var location = _location.Text;
            var type = _type.Text;
            var show = _show.Text;

            var parts = new List<string>();
            if (show == "All" || show == "Lost")
                parts.Add("SELECT l.Id, 'Lost' AS Type, l.Category AS [Item Type], l.LocationLost AS Location, " +
                          "l.DateLost AS [Date], l.Status, l.CreatedAt " +
                          "FROM LostItems l WHERE (@p0 = 'All' OR l.LocationLost = @p0) AND (@p1 = 'All' OR l.Category = @p1)");
            if (show == "All" || show == "Found")
                parts.Add("SELECT f.Id, 'Found' AS Type, f.Category AS [Item Type], f.LocationFound AS Location, " +
                          "f.DateFound AS [Date], f.Status, f.CreatedAt " +
                          "FROM FoundItems f WHERE (@p0 = 'All' OR f.LocationFound = @p0) AND (@p1 = 'All' OR f.Category = @p1)");

            var sql = "SELECT * FROM (" + string.Join(" UNION ALL ", parts) + ") ORDER BY CreatedAt DESC";
            _grid.DataSource = Db.Query(sql, location, type);
            UI.HideColumn(_grid, "CreatedAt");
        }

        private void ClaimSelected()
        {
            if (_grid.CurrentRow == null) { UI.Error("Select a found item in the table first."); return; }
            if (_grid.CurrentRow.Cells["Type"].Value.ToString() != "Found")
            {
                UI.Error("You can only claim items from the Found list.");
                return;
            }

            ClaimService.Submit(UI.SelectedInt(_grid).Value);
        }
    }
}