using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;

namespace LostAndFound.Forms
{
    // One sidebar menu entry
    public class PageDef
    {
        public string Text;
        public Func<UserControl> Create;
        public Button Btn;

        public PageDef(string text, Func<UserControl> create)
        {
            Text = text;
            Create = create;
        }
    }

    public abstract class MainFormBase : Form
    {
        private readonly Panel _content = new Panel { Dock = DockStyle.Fill, BackColor = UI.Back };
        private readonly Dictionary<string, PageDef> _pages = new Dictionary<string, PageDef>();
        private readonly Color _color;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 5000 };

        protected MainFormBase(string title, Color color, params PageDef[] pages)
        {
            _color = color;
            Text = "Lost & Found - " + title;
            Size = new Size(1200, 720);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = UI.FontNormal;

            var side = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = color };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            var logout = UI.MakeButton("Logout", UI.Danger, 15, 12, 190, 36);
            logout.Click += (s, e) => { Session.LoggedOut = true; Close(); };
            bottom.Controls.Add(logout);
            side.Controls.Add(bottom);

            side.Controls.Add(UI.MakeLabel(Session.FullName, 15, 20, UI.FontBold, Color.White));
            side.Controls.Add(UI.MakeLabel(title, 15, 46, UI.FontNormal, Color.WhiteSmoke));

            int y = 90;
            foreach (var page in pages)
            {
                var btn = new Button
                {
                    Text = "  " + page.Text,
                    Left = 0,
                    Top = y,
                    Width = 220,
                    Height = 44,
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    BackColor = color,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = UI.FontNormal,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                var p = page;
                btn.Click += (s, e) => NavigateTo(p.Text);
                page.Btn = btn;
                _pages[page.Text] = page;
                side.Controls.Add(btn);
                y += 46;
            }

            // The Fill control is added first, then the docked-left sidebar
            Controls.Add(_content);
            Controls.Add(side);

            _timer.Tick += (s, e) => RefreshBadge();
            _timer.Start();
            FormClosed += (s, e) => _timer.Dispose();

            NavigateTo(pages[0].Text);
        }

        public void NavigateTo(string text)
        {
            PageDef page;
            if (!_pages.TryGetValue(text, out page)) return;

            foreach (var kv in _pages)
                kv.Value.Btn.BackColor = kv.Key == text ? ControlPaint.Dark(_color) : _color;

            var old = _content.Controls.Cast<Control>().ToList();
            _content.Controls.Clear();
            if (old.Count > 0)
                BeginInvoke((Action)(() => { foreach (var c in old) c.Dispose(); }));

            _content.Controls.Add(page.Create());   // a fresh page loads fresh data
            RefreshBadge();
        }

        // Updates "Notifications (3)" in the sidebar
        public void RefreshBadge()
        {
            if (!Session.IsLoggedIn) return;
            PageDef page;
            if (!_pages.TryGetValue("Notifications", out page)) return;

            int n = Db.Count("SELECT COUNT(*) FROM Notifications WHERE UserId = @p0 AND IsRead = 0", Session.UserId);
            page.Btn.Text = n > 0 ? "  Notifications (" + n + ")" : "  Notifications";
        }
    }
}