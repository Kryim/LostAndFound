using LostAndFound.Helpers;
using LostAndFound.Pages;

namespace LostAndFound.Forms
{
    public class AdminMainForm : MainFormBase
    {
        public AdminMainForm() : base("Administrator", UI.Dark,
            new PageDef("Dashboard", () => new DashboardPage()),
            new PageDef("Lost Item Reports", () => new ReportsPage(true)),
            new PageDef("Found Item Reports", () => new ReportsPage(false)),
            new PageDef("Item Matching", () => new MatchingPage()),
            new PageDef("Claim Requests", () => new ClaimsPage()),
            new PageDef("Notifications", () => new NotificationsPage()),
            new PageDef("Users", () => new UsersPage()))
        {
        }
    }
}