using System.Windows.Forms;
using LostAndFound.Forms;
using LostAndFound.Helpers;

namespace LostAndFound.Pages
{
    public abstract class PageBase : UserControl
    {
        protected PageBase()
        {
            Dock = DockStyle.Fill;
            BackColor = UI.Back;
            Padding = new Padding(25, 20, 25, 20);
            Font = UI.FontNormal;
        }

        // Header goes on top, content fills the rest. (The Fill control must be added first.)
        protected void Compose(Control top, Control fill)
        {
            top.Dock = DockStyle.Top;
            fill.Dock = DockStyle.Fill;
            Controls.Add(fill);
            Controls.Add(top);
        }

        protected void GoTo(string pageName)
        {
            var main = FindForm() as MainFormBase;
            if (main != null) main.NavigateTo(pageName);
        }
    }
}