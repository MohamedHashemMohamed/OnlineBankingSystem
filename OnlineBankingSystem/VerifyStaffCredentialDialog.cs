using Microsoft.EntityFrameworkCore;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public sealed class VerifyStaffCredentialsDialog : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(11, 17, 32);
        private static readonly Color BgPanel = Color.FromArgb(20, 30, 48);
        private static readonly Color BgField = Color.FromArgb(13, 20, 36);
        private static readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private static readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);
        private static readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private static readonly Color EmeraldLive = Color.FromArgb(52, 211, 153);
        private static readonly Color RoseAlert = Color.FromArgb(251, 113, 133);
        private static readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private static readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private readonly TextBox txtUsername;
        private readonly TextBox txtPassword;
        private readonly Label lblError;

        public bool IsVerified { get; private set; }
        public string VerifiedUsername { get; private set; } = string.Empty;

        public VerifyStaffCredentialsDialog(string operationTitle, string defaultUsername = "")
        {
            this.Text = "Staff Authorization Required";
            this.Size = new Size(440, 295);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;

            var card = new Panel
            {
                Location = new Point(16, 16),
                Size = new Size(392, 224),
                BackColor = BgPanel
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var bar = new SolidBrush(CyanAccent);
                e.Graphics.FillRectangle(bar, 0, 0, card.Width, 3);
            };
            this.Controls.Add(card);

            var lblHeader = new Label
            {
                Text = "Verify Staff Credentials",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = CyanAccent,
                Location = new Point(18, 14),
                Size = new Size(350, 26)
            };
            card.Controls.Add(lblHeader);

            var lblOp = new Label
            {
                Text = $"Operation: {operationTitle}",
                Font = new Font("Segoe UI", 8.8F),
                ForeColor = InkSecondary,
                Location = new Point(18, 40),
                Size = new Size(355, 20)
            };
            card.Controls.Add(lblOp);

            txtUsername = new TextBox
            {
                Location = new Point(18, 68),
                Size = new Size(354, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.8F),
                PlaceholderText = "Staff Username",
                Text = defaultUsername ?? string.Empty
            };
            card.Controls.Add(txtUsername);

            txtPassword = new TextBox
            {
                Location = new Point(18, 110),
                Size = new Size(354, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.8F),
                PlaceholderText = "Staff Password",
                UseSystemPasswordChar = true
            };
            card.Controls.Add(txtPassword);

            lblError = new Label
            {
                Location = new Point(18, 146),
                Size = new Size(354, 22),
                ForeColor = RoseAlert,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
            };
            card.Controls.Add(lblError);

            var btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(162, 174),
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

            var btnConfirm = new Button
            {
                Text = "Authorize",
                Location = new Point(270, 174),
                Size = new Size(102, 34),
                BackColor = EmeraldLive,
                ForeColor = Color.FromArgb(10, 20, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            btnConfirm.Click += BtnConfirm_Click;
            card.Controls.Add(btnConfirm);

            this.AcceptButton = btnConfirm;
        }

        private void BtnConfirm_Click(object? sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            string userInput = txtUsername.Text.Trim();
            string passInput = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(userInput) || string.IsNullOrEmpty(passInput))
            {
                lblError.Text = "Enter both username and password.";
                return;
            }

            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(8);

                // عدّل أسماء الخصائص (Username / Password / Role) إذا كانت مختلفة قليلاً في كلاس User عندك
                var staffUser = db.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.FullName == userInput && u.PasswordHash == passInput);

                if (staffUser == null)
                {
                    lblError.Text = "Invalid staff username or password.";
                    return;
                }

                string role = (staffUser.UserRole?? string.Empty).Trim();
                bool allowedRole = role.Equals("Staff", StringComparison.OrdinalIgnoreCase)
                                   || role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

                if (!allowedRole)
                {
                    lblError.Text = "This account does not have Staff privileges.";
                    return;
                }

                IsVerified = true;
                VerifiedUsername = staffUser.FullName;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                lblError.Text = "Verification error: " + ex.Message;
            }
        }
    }
}