using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LostAndFound.Helpers
{
    public static class UI
    {
        // ----- Theme -----
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);
        public static readonly Color Dark = Color.FromArgb(30, 41, 59);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color Gray = Color.FromArgb(100, 116, 139);
        public static readonly Color Back = Color.FromArgb(243, 244, 246);

        public static readonly Font FontNormal = new Font("Segoe UI", 10F);
        public static readonly Font FontBold = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font FontHeading = new Font("Segoe UI", 18F, FontStyle.Bold);

        // ----- Controls -----
        public static Label MakeLabel(string text, int x, int y, Font font = null, Color? color = null)
        {
            return new Label
            {
                Text = text,
                Left = x,
                Top = y,
                AutoSize = true,
                Font = font ?? FontNormal,
                ForeColor = color ?? Color.FromArgb(31, 41, 55),
                BackColor = Color.Transparent
            };
        }

        public static TextBox MakeTextBox(int x, int y, int width, bool password = false)
        {
            return new TextBox { Left = x, Top = y, Width = width, Font = FontNormal, UseSystemPasswordChar = password };
        }

        public static ComboBox MakeCombo(int x, int y, int width, IEnumerable<string> items)
        {
            var c = new ComboBox { Left = x, Top = y, Width = width, Font = FontNormal, DropDownStyle = ComboBoxStyle.DropDownList };
            c.Items.AddRange(items.ToArray());
            if (c.Items.Count > 0) c.SelectedIndex = 0;
            return c;
        }

        public static Button MakeButton(string text, Color color, int x, int y, int width = 150, int height = 36)
        {
            var b = new Button
            {
                Text = text,
                Left = x,
                Top = y,
                Width = width,
                Height = height,
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = FontBold,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public static Panel MakeCard(string title, string value, Color color, int x, int y)
        {
            var p = new Panel { Left = x, Top = y, Width = 145, Height = 80, BackColor = Color.White };
            p.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = color });
            p.Controls.Add(MakeLabel(value, 15, 8, new Font("Segoe UI", 20F, FontStyle.Bold), color));
            p.Controls.Add(MakeLabel(title, 15, 52, FontNormal, Color.DimGray));
            return p;
        }

        public static DataGridView MakeGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = FontNormal
            };
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 36;
            g.ColumnHeadersDefaultCellStyle.BackColor = Dark;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = FontBold;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.RowTemplate.Height = 28;
            return g;
        }

        // ----- Helpers -----
        public static void HideColumn(DataGridView g, string name)
        {
            if (g.Columns[name] != null) g.Columns[name].Visible = false;
        }

        // Reads an integer column (default "Id") from the selected grid row
        public static int? SelectedInt(DataGridView g, string column = "Id")
        {
            if (g.CurrentRow == null) return null;
            var v = g.CurrentRow.Cells[column].Value;
            if (v == null || v == DBNull.Value) return null;
            return Convert.ToInt32(v);
        }

        public static void Info(string msg)
        {
            MessageBox.Show(msg, "Lost & Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Error(string msg)
        {
            MessageBox.Show(msg, "Lost & Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool Confirm(string msg)
        {
            return MessageBox.Show(msg, "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // Small text-entry dialog. Returns null if cancelled.
        public static string Prompt(string title, string label)
        {
            using (var f = new Form())
            {
                f.Text = title;
                f.ClientSize = new Size(420, 230);
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.Font = FontNormal;

                var tb = MakeTextBox(15, 45, 390);
                tb.Multiline = true;
                tb.Height = 110;
                var ok = MakeButton("OK", Primary, 215, 175, 90, 34);
                ok.DialogResult = DialogResult.OK;
                var cancel = MakeButton("Cancel", Gray, 315, 175, 90, 34);
                cancel.DialogResult = DialogResult.Cancel;

                f.Controls.Add(MakeLabel(label, 15, 15));
                f.Controls.Add(tb);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.CancelButton = cancel;

                return f.ShowDialog() == DialogResult.OK ? tb.Text.Trim() : null;
            }
        }
    }
}