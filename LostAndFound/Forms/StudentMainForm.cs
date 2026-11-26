using LostAndFound.Helpers;
using LostAndFound.Pages;

namespace LostAndFound.Forms
{
    public class StudentMainForm : MainFormBase
    {
        public StudentMainForm() : base("Student", UI.Primary,
            new PageDef("Home", () => new HomePage()),
            new PageDef("Report Lost Item", () => new ReportItemPage(true)),
            new PageDef("Report Found Item", () => new ReportItemPage(false)),
            new PageDef("Search Items", () => new SearchPage()),
            new PageDef("Notifications", () => new NotificationsPage()))
        {
        }
    }
}