using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
// لو الـ DbContext والـ Entities في Namespace تاني، ضيف الـ using الخاص بيهم هنا
// مثلاً: using OnlineBankingSystem.Models;

namespace OnlineBankingSystem
{
    public partial class LoginForm : Form
    {
        private Panel cardPanel;
        private TextBox txtEmail;
        private TextBox txtPassword;
        private Button btnLogin;
        private CheckBox chkShowPassword;
        private Label lblError;

        // بيانات الجلسة الحالية لاستخدامها في باقي الشاشات
        public static int CurrentUserID { get; set; }
        public static string? CurrentUserName { get;  set; }
        public static string? CurrentUserRole { get;  set; }

     

        public LoginForm()
        {
            InitializeComponent();

            // 1. استرجاع الأبعاد والمكان عند فتح الشاشة
            this.Load += (sender, e) =>
            {
                WindowStateManager.Restore(this, "LoginForm");
                CenterCard();
            };

            this.Resize += (sender, e) => CenterCard();

            // 2. حفظ الأبعاد والمكان عند إغلاق الشاشة
            this.FormClosing += (sender, e) =>
            {
                WindowStateManager.Save(this, "LoginForm");
                CenterCard();
            };

            SetupResponsiveUI();
        }

        private void SetupResponsiveUI()
        {
            this.Text = "Nexus Online Banking - Secure Login";
            this.MinimumSize = new Size(820, 560);
            this.Size = new Size(1000, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(13, 21, 38);
            this.DoubleBuffered = true;

            this.Load += (s, e) =>
            {
                WindowStateManager.Restore(this, "LoginForm");
                CenterCard();
            };
            this.Resize += (s, e) => CenterCard();
            this.FormClosing += (s, e) => WindowStateManager.Save(this, "LoginForm");

            cardPanel = new Panel
            {
                Size = new Size(420, 470),
                BackColor = Color.FromArgb(22, 34, 58)
            };
            cardPanel.Paint += CardPanel_Paint;
            this.Controls.Add(cardPanel);

            Label lblBrand = new Label
            {
                Text = "NEXUS BANK",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                AutoSize = false,
                Size = new Size(360, 38),
                Location = new Point(30, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };
            cardPanel.Controls.Add(lblBrand);

            Label lblSubtitle = new Label
            {
                Text = "Sign in to access your financial portal",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = false,
                Size = new Size(360, 24),
                Location = new Point(30, 68),
                TextAlign = ContentAlignment.MiddleCenter
            };
            cardPanel.Controls.Add(lblSubtitle);

            Label lblEmail = new Label
            {
                Text = "Email Address",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(35, 118),
                AutoSize = true
            };
            cardPanel.Controls.Add(lblEmail);

            Panel emailBoxWrapper = CreateStyledInputWrapper(new Point(35, 142), 350);
            txtEmail = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f),
                Location = new Point(12, 9),
                Width = 326
            };
            emailBoxWrapper.Controls.Add(txtEmail);
            cardPanel.Controls.Add(emailBoxWrapper);

            Label lblPass = new Label
            {
                Text = "Password",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(35, 200),
                AutoSize = true
            };
            cardPanel.Controls.Add(lblPass);

            Panel passBoxWrapper = CreateStyledInputWrapper(new Point(35, 224), 350);
            txtPassword = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f),
                Location = new Point(12, 9),
                Width = 326,
                UseSystemPasswordChar = true
            };
            txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnLogin.PerformClick();
                }
            };
            passBoxWrapper.Controls.Add(txtPassword);
            cardPanel.Controls.Add(passBoxWrapper);

            chkShowPassword = new CheckBox
            {
                Text = "Show password",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(35, 272),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            chkShowPassword.CheckedChanged += (s, e) =>
            {
                txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
            };
            cardPanel.Controls.Add(chkShowPassword);

            lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(248, 113, 113),
                Location = new Point(35, 302),
                Size = new Size(350, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            cardPanel.Controls.Add(lblError);

            btnLogin = new Button
            {
                Text = "SIGN IN",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(14, 165, 233),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(350, 44),
                Location = new Point(35, 338),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.FlatAppearance.MouseOverBackColor = Color.FromArgb(2, 132, 199);
            btnLogin.Click += BtnLogin_Click;
            cardPanel.Controls.Add(btnLogin);

            Label lblSecurityNote = new Label
            {
                Text = "256-bit Encrypted Session • Alpha Team Banking Core",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(30, 410),
                Size = new Size(360, 24),
                TextAlign = ContentAlignment.MiddleCenter
            };
            cardPanel.Controls.Add(lblSecurityNote);

            CenterCard();
        }

        private Panel CreateStyledInputWrapper(Point location, int width)
        {
            Panel wrapper = new Panel
            {
                Location = location,
                Size = new Size(width, 38),
                BackColor = Color.FromArgb(15, 23, 42)
            };
            wrapper.Paint += (s, e) =>
            {
                using (Pen borderPen = new Pen(Color.FromArgb(51, 65, 85), 1.5f))
                {
                    e.Graphics.DrawRectangle(borderPen, 0, 0, wrapper.Width - 1, wrapper.Height - 1);
                }
            };
            return wrapper;
        }

        private void CardPanel_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen borderPen = new Pen(Color.FromArgb(56, 189, 248, 90), 1.5f))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, cardPanel.Width - 1, cardPanel.Height - 1);
            }
        }

        private void CenterCard()
        {
            if (cardPanel != null)
            {
                cardPanel.Location = new Point(
                    Math.Max(0, (this.ClientSize.Width - cardPanel.Width) / 2),
                    Math.Max(0, (this.ClientSize.Height - cardPanel.Height) / 2)
                );
            }
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visible = true;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            lblError.Visible = false;
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter both email and password.");
                return;
            }

            try
            {
                btnLogin.Enabled = false;
                btnLogin.Text = "AUTHENTICATING...";

                // استخدام الـ DbContext (EXTDBCONT) والـ LINQ
                // عدّل اسم الـ DbSet (مثلاً Users) وأسماء الأعمدة حسب الكلاس المتولّد عندك
                using (var db = new OnlineBankingDbContext())
                {
                    var user = db.Users
                        .FirstOrDefault(u => u.Email == email && u.PasswordHash == password);

                    if (user != null)
                    {
                        CurrentUserID = user.UserId;
                        CurrentUserName = user.FullName;
                        CurrentUserRole = user.UserRole.ToString();

                       bool isPremiumActive = Convert.ToBoolean(user.IsPremium)
                       && user.PremiumExpiryDate.HasValue
                       && user.PremiumExpiryDate.Value > DateTime.Now;

                        if (isPremiumActive)
                        {
                            SessionManager.SaveSession(user.UserId, user.FullName, true, user.PremiumExpiryDate);
                            // افتح PremiumDashboardForm
                        }
                        else
                        {
                            SessionManager.SaveSession(user.UserId, user.FullName, false, null);
                            // افتح CustomerDashboard
                        }


                        if (CurrentUserRole == "Customer")
                        {
                            if (CurrentUserRole == "Customer")
                            {
                                Form dash = isPremiumActive
                                    ? (Form)new PremiumDashboardForm()
                                    : new CustomerDashboard();

                                dash.FormClosed += (s, args) => Application.Exit();
                                dash.Show();
                                this.Hide();
                            }

                        }
                        else if (CurrentUserRole == "Staff")
                        {
                            StaffDashboardForm staffDash = new StaffDashboardForm();
                            staffDash.Show();
                            this.Hide();


                        }
                        else if (CurrentUserRole == "Admin")
                        {
                            AdminDashboardForm adminDash = new AdminDashboardForm();
                            adminDash.Show();
                            this.Hide();
                        }
                    }
                    else
                    {
                        ShowError("Invalid email or password. Please try again.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("ORM / Database Error:\n" + ex.Message, "System Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "SIGN IN";
            }
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {

        }
    }
}