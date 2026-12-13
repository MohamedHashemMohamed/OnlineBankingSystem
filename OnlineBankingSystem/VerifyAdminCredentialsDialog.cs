using Microsoft.EntityFrameworkCore;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public sealed class VerifyAdminCredentialsDialog : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(11, 17, 32);
        private static readonly Color BgPanel = Color.FromArgb(20, 30, 48);
        private static readonly Color BgField = Color.FromArgb(13, 20, 36);
        private static readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private static readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);
        private static readonly Color GoldPrimary = Color.FromArgb(245, 185, 66);
        private static readonly Color GoldHighlight = Color.FromArgb(254, 240, 138);
        private static readonly Color RoseAlert = Color.FromArgb(251, 113, 133);
        private static readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private static readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private readonly TextBox txtUsername;
        private readonly TextBox txtPassword;
        private readonly Label lblError;

        public bool IsAuthorized { get; private set; }
        public string AuthorizedAdminName { get; private set; } = string.Empty;

        public VerifyAdminCredentialsDialog(string privilegedAction, string defaultUsername = "")
        {
            this.Text = "Executive Admin Authorization";
            this.Size = new Size(450, 305);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;

            var card = new Panel
            {
                Location = new Point(16, 16),
                Size = new Size(402, 234),
                BackColor = BgPanel
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(GoldPrimary, 1.1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var bar = new SolidBrush(GoldPrimary);
                e.Graphics.FillRectangle(bar, 0, 0, card.Width, 3);
            };
            this.Controls.Add(card);

            var lblHeader = new Label
            {
                Text = "✦  ADMIN CLEARANCE REQUIRED",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = GoldHighlight,
                Location = new Point(18, 14),
                Size = new Size(365, 26)
            };
            card.Controls.Add(lblHeader);

            var lblAction = new Label
            {
                Text = $"Action: {privilegedAction}",
                Font = new Font("Segoe UI", 8.8F),
                ForeColor = InkSecondary,
                Location = new Point(18, 42),
                Size = new Size(365, 22)
            };
            card.Controls.Add(lblAction);

            txtUsername = new TextBox
            {
                Location = new Point(18, 72),
                Size = new Size(364, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.8F),
                PlaceholderText = "Admin Username",
                Text = defaultUsername ?? string.Empty
            };
            card.Controls.Add(txtUsername);

            txtPassword = new TextBox
            {
                Location = new Point(18, 114),
                Size = new Size(364, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.8F),
                PlaceholderText = "Admin Password",
                UseSystemPasswordChar = true
            };
            card.Controls.Add(txtPassword);

            lblError = new Label
            {
                Location = new Point(18, 152),
                Size = new Size(364, 24),
                ForeColor = RoseAlert,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
            };
            card.Controls.Add(lblError);

            var btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(170, 184),
                Size = new Size(98, 34),
                BackColor = BgSurface,
                ForeColor = InkPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = BorderSubtle;
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            card.Controls.Add(btnCancel);

            var btnAuthorize = new Button
            {
                Text = "Confirm Admin",
                Location = new Point(276, 184),
                Size = new Size(106, 34),
                BackColor = GoldPrimary,
                ForeColor = Color.FromArgb(15, 20, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAuthorize.FlatAppearance.BorderSize = 0;
            btnAuthorize.Click += BtnAuthorize_Click;
            card.Controls.Add(btnAuthorize);

            this.AcceptButton = btnAuthorize;
        }

        private void BtnAuthorize_Click(object? sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            string userInput = txtUsername.Text.Trim();
            string passInput = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(userInput) || string.IsNullOrEmpty(passInput))
            {
                lblError.Text = "Please enter both Admin username and password.";
                return;
            }

            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(8);

                var adminUser = db.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.FullName == userInput && u.PasswordHash == passInput);

                if (adminUser == null)
                {
                    lblError.Text = "Invalid Admin username or password.";
                    return;
                }

                string role = (adminUser.UserRole ?? string.Empty).Trim();
                if (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    lblError.Text = "Access denied: Admin privileges are required.";
                    return;
                }

                IsAuthorized = true;
                AuthorizedAdminName = adminUser.FullName;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                lblError.Text = "Authorization error: " + ex.Message;
            }
        }
    }
}