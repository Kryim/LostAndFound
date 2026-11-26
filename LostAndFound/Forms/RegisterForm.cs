using System;
using System.Drawing;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Forms
{
    public class RegisterForm : Form
    {
        // Change this code! Anyone who knows it can create an admin account.
        private const string AdminAccessCode = "SCHOOL-ADMIN-2026";

        private readonly bool _admin;
        private readonly TextBox _name, _email, _pw, _confirm;
        private readonly TextBox _studentId, _code;   // only one of these exists, depending on the mode
        private int _y = 20;

        public string RegisteredEmail { get; private set; }

        public RegisterForm(bool admin)
        {
            _admin = admin;
            Text = admin ? "Admin Registration" : "Student Registration";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = UI.FontNormal;

            _name = AddField("Full name");
            if (!admin) _studentId = AddField("Student ID");
            _email = AddField("Email");
            _pw = AddField("Password (min 6 characters)", true);
            _confirm = AddField("Confirm password", true);
            if (admin) _code = AddField("Admin access code", true);

            var btn = UI.MakeButton("Create account", admin ? UI.Dark : UI.Primary, 30, _y + 5, 320, 42);
            btn.Click += (s, e) => DoRegister();
            Controls.Add(btn);
            AcceptButton = btn;

            ClientSize = new Size(380, _y + 70);
        }

        private TextBox AddField(string label, bool password = false)
        {
            Controls.Add(UI.MakeLabel(label, 30, _y));
            var tb = UI.MakeTextBox(30, _y + 22, 320, password);
            Controls.Add(tb);
            _y += 62;
            return tb;
        }

        private void DoRegister()
        {
            var name = _name.Text.Trim();
            var email = _email.Text.Trim().ToLower();

            if (name == "" || email == "" || _pw.Text == "") { UI.Error("Please fill in all fields."); return; }
            if (!_admin && string.IsNullOrWhiteSpace(_studentId.Text)) { UI.Error("Please enter your student ID."); return; }
            if (!email.Contains("@") || !email.Contains(".")) { UI.Error("Please enter a valid email."); return; }
            if (_pw.Text.Length < 6) { UI.Error("Password must be at least 6 characters."); return; }
            if (_pw.Text != _confirm.Text) { UI.Error("Passwords do not match."); return; }
            if (_admin && _code.Text != AdminAccessCode) { UI.Error("Invalid admin access code."); return; }

            if (Db.Count("SELECT COUNT(*) FROM Users WHERE Email = @p0", email) > 0)
            {
                UI.Error("That email is already registered.");
                return;
            }

            var role = _admin ? Roles.Admin : Roles.User;
            var studentId = _admin ? null : _studentId.Text.Trim();

            var newId = Db.Insert(
                "INSERT INTO Users (FullName, Email, StudentId, PasswordHash, Role, CreatedAt) VALUES (@p0, @p1, @p2, @p3, @p4, @p5)",
                name, email, studentId, PasswordHelper.Hash(_pw.Text), role, Db.Now());

            if (!_admin)
            {
                NotificationHelper.Notify((int)newId, "Welcome to the Lost & Found system! You can report lost or found items from the menu.");
                NotificationHelper.NotifyAdmins("New student registered: " + name);
            }

            UI.Info("Account created! You can now log in.");
            RegisteredEmail = email;
            Close();
        }
    }
}