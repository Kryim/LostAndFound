using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Helpers;
using LostAndFound.Models;

namespace LostAndFound.Forms
{
    public class LoginForm : Form
    {
        private bool _admin;
        private readonly Label _title;
        private readonly TextBox _email, _password;
        private readonly Button _loginBtn;
        private readonly LinkLabel _registerLink, _switchLink;

        public LoginForm()
        {
            Text = "Lost & Found";
            ClientSize = new Size(400, 470);          // taller to make room for the title
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.White;
            Font = UI.FontNormal;

            // System title (wraps onto several lines)
            var systemTitle = UI.MakeLabel(
                "Development of a Lost and Found Management system with automated item matching and claim verification for students.",
                40, 20, UI.FontBold, UI.Gray);
            systemTitle.MaximumSize = new Size(320, 0);

            _title = UI.MakeLabel("", 40, 125, UI.FontHeading);
            _email = UI.MakeTextBox(40, 220, 320);
            _password = UI.MakeTextBox(40, 290, 320, true);
            _loginBtn = UI.MakeButton("Login", UI.Primary, 40, 345, 320, 42);
            _registerLink = new LinkLabel { Left = 40, Top = 405, AutoSize = true };
            _switchLink = new LinkLabel { Left = 40, Top = 435, AutoSize = true };

            Controls.Add(systemTitle);
            Controls.Add(_title);
            Controls.Add(UI.MakeLabel("Email", 40, 195));
            Controls.Add(_email);
            Controls.Add(UI.MakeLabel("Password", 40, 265));
            Controls.Add(_password);
            Controls.Add(_loginBtn);
            Controls.Add(_registerLink);
            Controls.Add(_switchLink);

            _loginBtn.Click += (s, e) => DoLogin();
            _registerLink.LinkClicked += (s, e) => OpenRegister();
            _switchLink.LinkClicked += (s, e) => { _admin = !_admin; ApplyMode(); };
            AcceptButton = _loginBtn;

            ApplyMode();
        }

        private void ApplyMode()
        {
            _title.Text = _admin ? "Admin Login" : "Student Login";
            _loginBtn.BackColor = _admin ? UI.Dark : UI.Primary;
            _registerLink.Text = _admin ? "Need an admin account? Register" : "New student? Create an account";
            _switchLink.Text = _admin ? "Switch to Student login" : "Switch to Admin login";
            _email.Clear();
            _password.Clear();
            _email.Focus();
        }

        private void DoLogin()
        {
            var email = _email.Text.Trim().ToLower();
            var role = _admin ? Roles.Admin : Roles.User;

            var dt = Db.Query("SELECT * FROM Users WHERE Email = @p0 AND Role = @p1", email, role);
            if (dt.Rows.Count == 0 || !PasswordHelper.Verify(_password.Text, dt.Rows[0]["PasswordHash"].ToString()))
            {
                UI.Error("Invalid email or password.");
                return;
            }

            var row = dt.Rows[0];
            Session.UserId = Convert.ToInt32(row["Id"]);
            Session.FullName = row["FullName"].ToString();
            Session.Role = role;
            Close();
        }

        private void OpenRegister()
        {
            using (var f = new RegisterForm(_admin))
            {
                f.ShowDialog(this);
                if (f.RegisteredEmail != null)
                {
                    _email.Text = f.RegisteredEmail;
                    _password.Clear();
                    _password.Focus();
                }
            }
        }
    }
}