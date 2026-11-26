using System;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Forms;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Db.Init();   // creates the database, tables and default admin

            while (true)
            {
                Session.Clear();

                Application.Run(new LoginForm());
                if (!Session.IsLoggedIn) break;          // login window was closed

                Form main;
                if (Session.Role == Roles.Admin) main = new AdminMainForm();
                else main = new StudentMainForm();
                Application.Run(main);

                if (!Session.LoggedOut) break;           // closed with X -> exit the app
            }
        }
    }
}