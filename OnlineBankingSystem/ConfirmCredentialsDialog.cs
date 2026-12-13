using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem // عدّل الـ Namespace حسب مشروعك
{
    public class ConfirmCredentialsDialog : Form
    {
        private TextBox txtEmail;
        private TextBox txtPassword;
        private Button btnVerify;
        private Button btnCancel;
        private Label lblError;

        private readonly string _planTitle;
        private readonly decimal _amount;

        public bool IsVerified { get; private set; } = false;

        public ConfirmCredentialsDialog(string planTitle, decimal amount)
        {
            _planTitle = planTitle;
            _amount = amount;
            BuildUI();
        }

        private void BuildUI()
        {
            this.Text = "Security Confirmation";
            this.Size = new Size(430, 310);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = Color.FromArgb(255, 250, 232);
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            Label lblHeader = new Label
            {
                Text = "Confirm Identity to Authorize Payment",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(146, 64, 14),
                Location = new Point(24, 18),
                Size = new Size(375, 26)
            };
            this.Controls.Add(lblHeader);

            Label lblInfo = new Label
            {
                Text = $"Plan: {_planTitle}  |  Charge: {_amount:N2} EGP",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 83, 9),
                Location = new Point(24, 46),
                Size = new Size(375, 22)
            };
            this.Controls.Add(lblInfo);

            Label lblEmail = new Label
            {
                Text = "Email Address:",
                Location = new Point(24, 78),
                Size = new Size(360, 20),
                ForeColor = Color.FromArgb(41, 37, 36)
            };
            this.Controls.Add(lblEmail);

            txtEmail = new TextBox
            {
                Location = new Point(24, 100),
                Size = new Size(365, 28),
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(txtEmail);

            Label lblPass = new Label
            {
                Text = "Password:",
                Location = new Point(24, 136),
                Size = new Size(360, 20),
                ForeColor = Color.FromArgb(41, 37, 36)
            };
            this.Controls.Add(lblPass);

            txtPassword = new TextBox
            {
                Location = new Point(24, 158),
                Size = new Size(365, 28),
                UseSystemPasswordChar = true,
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(txtPassword);

            lblError = new Label
            {
                Text = "",
                Location = new Point(24, 190),
                Size = new Size(365, 20),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
            };
            this.Controls.Add(lblError);

            btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(195, 218),
                Size = new Size(92, 36),
                BackColor = Color.FromArgb(254, 240, 138),
                ForeColor = Color.FromArgb(41, 37, 36),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            btnVerify = new Button
            {
                Text = "Verify & Pay",
                Location = new Point(295, 218),
                Size = new Size(94, 36),
                BackColor = Color.FromArgb(217, 119, 6),
                ForeColor = Color.FromArgb(254, 240, 138),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnVerify.FlatAppearance.BorderSize = 0;
            btnVerify.Click += BtnVerify_Click;
            this.Controls.Add(btnVerify);
        }

        private void BtnVerify_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                lblError.Text = "Please enter both email and password.";
                return;
            }

            try
            {
                using (var db = new OnlineBankingDbContext())
                {
                    // يطابق المستخدم الحالي ويتحقق من الإيميل وكلمة المرور
                    var user = db.Users.FirstOrDefault(u =>
                        u.UserId == LoginForm.CurrentUserID &&
                        u.Email == email &&
                        u.PasswordHash == password);

                    if (user == null)
                    {
                        lblError.Text = "Invalid email or password for this account.";
                        return;
                    }

                    IsVerified = true;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                lblError.Text = "Verification error: " + ex.Message;
            }
        }
    }
}