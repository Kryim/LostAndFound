using System.Data;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Forms;
using LostAndFound.Helpers;

namespace LostAndFound.Pages
{
    public class NotificationsPage : PageBase
    {
        private readonly DataGridView _grid = UI.MakeGrid();

        public NotificationsPage()
        {
            var top = new Panel { Height = 100 };
            top.Controls.Add(UI.MakeLabel("Notifications", 0, 0, UI.FontHeading));
            var btn = UI.MakeButton("Mark all as read", UI.Gray, 0, 48, 170, 36);
            btn.Click += (s, e) => MarkAllRead();
            top.Controls.Add(btn);

            Compose(top, _grid);
            LoadData();
        }

        private void LoadData()
        {
            var dt = Db.Query(
                "SELECT Message, CreatedAt AS [Date], CASE IsRead WHEN 1 THEN 'Read' ELSE 'New' END AS Status, IsRead " +
                "FROM Notifications WHERE UserId = @p0 ORDER BY Id DESC", Session.UserId);

            _grid.DataSource = dt;
            UI.HideColumn(_grid, "IsRead");

            _grid.Columns["Message"].FillWeight = 300;
            _grid.Columns["Date"].FillWeight = 80;
            _grid.Columns["Status"].FillWeight = 30;

            // unread rows in bold
            for (int i = 0; i < dt.Rows.Count; i++)
                _grid.Rows[i].DefaultCellStyle.Font =
                    System.Convert.ToInt32(dt.Rows[i]["IsRead"]) == 1 ? UI.FontNormal : UI.FontBold;
        }

        private void MarkAllRead()
        {
            Db.Execute("UPDATE Notifications SET IsRead = 1 WHERE UserId = @p0 AND IsRead = 0", Session.UserId);
            LoadData();

            var main = FindForm() as MainFormBase;
            if (main != null) main.RefreshBadge();
        }
    }
}