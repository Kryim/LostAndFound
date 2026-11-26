using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Pages
{
    public class ReportItemPage : PageBase
    {
        private const string LocationPrompt = "-- Select location --";

        private readonly bool _lost;
        private readonly TextBox _title, _brand, _content, _desc;
        private readonly ComboBox _type, _color, _location;
        private readonly DateTimePicker _date;

        public ReportItemPage(bool lost)
        {
            _lost = lost;

            var top = new Panel { Height = 60 };
            top.Controls.Add(UI.MakeLabel(lost ? "Report a Lost Item" : "Report a Found Item", 0, 0, UI.FontHeading));

            var host = new Panel();
            var card = new Panel { Left = 0, Top = 0, Width = 860, Height = 470, BackColor = Color.White };

            // Row 1
            card.Controls.Add(UI.MakeLabel("Item name", 25, 20));
            _title = UI.MakeTextBox(25, 44, 390);
            card.Controls.Add(_title);

            card.Controls.Add(UI.MakeLabel("Item type", 445, 20));
            _type = UI.MakeCombo(445, 44, 390, Categories.All);
            card.Controls.Add(_type);

            // Row 2
            card.Controls.Add(UI.MakeLabel("Color", 25, 85));
            _color = UI.MakeCombo(25, 109, 390, ItemColors.All);
            card.Controls.Add(_color);

            card.Controls.Add(UI.MakeLabel("Brand (leave blank if none)", 445, 85));
            _brand = UI.MakeTextBox(445, 109, 390);
            card.Controls.Add(_brand);

            // Row 3
            card.Controls.Add(UI.MakeLabel("Content / what is inside (e.g. ID card, cash, keys) - leave blank if none", 25, 150));
            _content = UI.MakeTextBox(25, 174, 810);
            card.Controls.Add(_content);

            // Row 4
            card.Controls.Add(UI.MakeLabel("Other details (exact spot, marks, stickers, condition...) - optional", 25, 215));
            _desc = UI.MakeTextBox(25, 239, 810);
            _desc.Multiline = true;
            _desc.Height = 70;
            card.Controls.Add(_desc);

            // Row 5
            card.Controls.Add(UI.MakeLabel(lost ? "Where did you lose it?" : "Where did you find it?", 25, 325));
            _location = UI.MakeCombo(25, 349, 390, new[] { LocationPrompt }.Concat(Locations.All));
            card.Controls.Add(_location);

            card.Controls.Add(UI.MakeLabel(lost ? "Date lost" : "Date found", 445, 325));
            _date = new DateTimePicker
            {
                Left = 445,
                Top = 349,
                Width = 250,
                Font = UI.FontNormal,
                Format = DateTimePickerFormat.Short
            };
            card.Controls.Add(_date);

            var btn = UI.MakeButton("Submit report", lost ? UI.Danger : UI.Success, 25, 400, 200, 42);
            btn.Click += (s, e) => Submit();
            card.Controls.Add(btn);

            var hint = UI.MakeLabel(
                lost
                    ? "The more accurate the color, brand and contents, the better the automatic matching."
                    : "These details stay hidden from other students. They are only used by the admin to verify ownership.",
                245, 403, UI.FontNormal, UI.Gray);
            hint.MaximumSize = new Size(590, 0);
            card.Controls.Add(hint);

            host.Controls.Add(card);
            Compose(top, host);
        }

        private void Submit()
        {
            var title = _title.Text.Trim();
            var brand = _brand.Text.Trim();
            var content = _content.Text.Trim();
            var desc = _desc.Text.Trim();

            if (title == "")
            {
                UI.Error("Please enter the item name.");
                return;
            }
            if (_location.SelectedIndex <= 0)
            {
                UI.Error("Please select the location.");
                return;
            }
            if (_date.Value.Date > DateTime.Today)
            {
                UI.Error("The date can't be in the future.");
                return;
            }

            var location = _location.Text;
            var date = _date.Value.ToString("yyyy-MM-dd");

            if (_lost)
            {
                long id = Db.Insert(
                    "INSERT INTO LostItems (Title, Description, Category, Color, Brand, Content, LocationLost, DateLost, Status, ReportedById, CreatedAt) " +
                    "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)",
                    title, desc, _type.Text, _color.Text, brand, content, location, date,
                    ItemStatus.Open, Session.UserId, Db.Now());
                NotificationHelper.NotifyAdmins(Session.FullName + " reported a lost item: " + title);

                // automatic matching against all found reports
                int matches = MatchService.RunForLost((int)id);
                if (matches > 0)
                    UI.Info("Your lost item report was submitted.\n\nGood news: " + matches +
                            " possible match(es) were found! Go to Home > My Matches to view them.");
                else
                    UI.Info("Your lost item report was submitted. You will be notified if a possible match is found.");
            }
            else
            {
                long id = Db.Insert(
                    "INSERT INTO FoundItems (Title, Description, Category, Color, Brand, Content, LocationFound, DateFound, Status, ReportedById, CreatedAt) " +
                    "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10)",
                    title, desc, _type.Text, _color.Text, brand, content, location, date,
                    ItemStatus.Unclaimed, Session.UserId, Db.Now());
                NotificationHelper.NotifyAdmins(Session.FullName + " reported a found item: " + title);

                // automatic matching against all lost reports
                int matches = MatchService.RunForFound((int)id);
                if (matches > 0)
                    UI.Info("Thank you! Your found item report was submitted.\n\nThe system found " + matches +
                            " possible owner(s) and notified them.");
                else
                    UI.Info("Thank you! Your found item report was submitted.");
            }

            GoTo("Home");
        }
    }
}