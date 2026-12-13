using Microsoft.EntityFrameworkCore;
using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class AdminDashboardForm : Form
    {
        // لوحة الألوان الملكية للأدمن (Deep Navy + Imperial Gold + Cyan + Emerald)
        private static readonly Color BgCanvas = Color.FromArgb(10, 15, 28);
        private static readonly Color BgSidebar = Color.FromArgb(14, 21, 38);
        private static readonly Color BgPanel = Color.FromArgb(19, 29, 48);
        private static readonly Color BgField = Color.FromArgb(12, 19, 34);
        private static readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private static readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);

        private static readonly Color GoldPrimary = Color.FromArgb(245, 185, 66);
        private static readonly Color GoldHighlight = Color.FromArgb(254, 240, 138);
        private static readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private static readonly Color EmeraldLive = Color.FromArgb(52, 211, 153);
        private static readonly Color RoseAlert = Color.FromArgb(251, 113, 133);

        private static readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private static readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private enum AdminTabMode
        {
            UsersManagement,
            AccountsManagement,
            TransactionsAudit,
            BillsManagement
        }

        private Panel topBarPanel;
        private Panel sidebarPanel;
        private Panel contentPanel;
        private Panel commandDeckPanel;
        private Panel switcherBar;

        private bool isSidebarOpen = false;
        private const int SidebarWidth = 245;

        private Label lblAdminTitle;
        private Label lblAdminSub;
        private TextBox txtSearch;
        private Button btnRefresh;

        private Panel cardTotalUsers;
        private Label lblTotalUsersVal;

        private Panel cardTotalAccounts;
        private Label lblTotalAccountsVal;

        private Panel cardTotalLiquidity;
        private Label lblTotalLiquidityVal;

        private Panel cardTotalTx;
        private Label lblTotalTxVal;

        private Button btnTabUsers;
        private Button btnTabAccounts;
        private Button btnTabTransactions;
        private Button btnTabBills;
        private AdminTabMode activeTab = AdminTabMode.UsersManagement;

        // أدوات غرفة التحكم التنفيذية للأدمن
        private ComboBox cmbAdminCommand;
        private TextBox txtParamOne;
        private TextBox txtParamTwo;
        private TextBox txtParamThree;
        private Button btnRunCommand;
        private Label lblCommandGuide;

        private DataGridView dgvAdminGrid;

        public AdminDashboardForm()
        {
            InitializeComponent();
            BuildAdminDashboard();
        }

        private void BuildAdminDashboard()
        {
            this.SuspendLayout();

            this.Text = "Nexus Executive Command — System Administrator Console";
            this.MinimumSize = new Size(1120, 740);
            this.Size = new Size(1360, 840);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;

            this.Load += (s, e) =>
            {
                WindowStateManager.Restore(this, "AdminDashboard");
                LayoutAdminDashboard();
                LoadAdminData();
            };

            this.Resize += (s, e) => LayoutAdminDashboard();

            this.FormClosing += (s, e) =>
            {
                WindowStateManager.Save(this, "AdminDashboard");
            };

            BuildTopBar();
            BuildSidebar();
            BuildContentArea();

            ConfigureCommandFieldsForTab();
            LayoutAdminDashboard();
            this.ResumeLayout(true);
        }

        private void BuildTopBar()
        {
            topBarPanel = new Panel
            {
                Height = 76,
                Dock = DockStyle.Top,
                BackColor = BgSidebar
            };
            topBarPanel.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, topBarPanel.Height - 1, topBarPanel.Width, topBarPanel.Height - 1);
                using var goldLine = new Pen(GoldPrimary, 2f);
                e.Graphics.DrawLine(goldLine, 0, 0, topBarPanel.Width, 0);
            };
            this.Controls.Add(topBarPanel);

            var pnlBrand = new Panel
            {
                Location = new Point(20, 12),
                Size = new Size(360, 52),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlBrand.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using var grad = new LinearGradientBrush(
                    new Rectangle(2, 8, 36, 36), GoldPrimary, GoldHighlight, 45f);
                g.FillEllipse(grad, 2, 8, 36, 36);

                using var iconFont = new Font("Segoe UI", 13F, FontStyle.Bold);
                using var darkBrush = new SolidBrush(Color.FromArgb(15, 20, 30));
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("A", iconFont, darkBrush, new RectangleF(2, 8, 36, 36), sf);

                using var titleFont = new Font("Segoe UI", 13F, FontStyle.Bold);
                using var titleBrush = new SolidBrush(GoldHighlight);
                g.DrawString("NEXUS ADMIN COMMAND", titleFont, titleBrush, 46, 5);

                using var subFont = new Font("Segoe UI", 8F, FontStyle.Bold);
                using var subBrush = new SolidBrush(isSidebarOpen ? EmeraldLive : GoldPrimary);
                string stateText = isSidebarOpen ? "ROOT DRAWER • OPEN" : "ROOT DRAWER • CLICK";
                g.DrawString(stateText, subFont, subBrush, 47, 30);
            };
            pnlBrand.Click += (s, e) =>
            {
                isSidebarOpen = !isSidebarOpen;
                pnlBrand.Invalidate();
                LayoutAdminDashboard();
            };
            topBarPanel.Controls.Add(pnlBrand);

            var btnSignOut = new Button
            {
                Text = "Sign Out",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = RoseAlert,
                BackColor = BgPanel,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(105, 36),
                Cursor = Cursors.Hand
            };
            btnSignOut.FlatAppearance.BorderColor = Color.FromArgb(120, 251, 113, 133);
            btnSignOut.FlatAppearance.BorderSize = 1;
            btnSignOut.Click += (s, e) =>
            {
                SessionManager.ClearSession();
                LoginForm.CurrentUserID = 0;
                LoginForm.CurrentUserName = string.Empty;

                var login = Application.OpenForms.OfType<LoginForm>().FirstOrDefault() ?? new LoginForm();
                login.StartPosition = FormStartPosition.CenterScreen;
                login.Show();
                login.BringToFront();
                this.Close();
            };
            topBarPanel.Controls.Add(btnSignOut);

            topBarPanel.Resize += (s, e) =>
            {
                btnSignOut.Location = new Point(topBarPanel.ClientSize.Width - btnSignOut.Width - 24, 20);
            };
            btnSignOut.Location = new Point(topBarPanel.ClientSize.Width - btnSignOut.Width - 24, 20);
        }

        private void BuildSidebar()
        {
            sidebarPanel = new Panel
            {
                Width = 0,
                Visible = false,
                BackColor = BgSidebar
            };
            sidebarPanel.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, sidebarPanel.Width - 1, 0, sidebarPanel.Width - 1, sidebarPanel.Height);
            };
            this.Controls.Add(sidebarPanel);

            var btnNavUsers = MakeSidebarButton("    Users & Roles", 24, active: true);
            btnNavUsers.Click += (s, e) => SelectTab(AdminTabMode.UsersManagement);
            sidebarPanel.Controls.Add(btnNavUsers);

            var btnNavAccounts = MakeSidebarButton("    Bank Accounts", 76, active: false);
            btnNavAccounts.Click += (s, e) => SelectTab(AdminTabMode.AccountsManagement);
            sidebarPanel.Controls.Add(btnNavAccounts);

            var btnNavTx = MakeSidebarButton("    Transactions Audit", 128, active: false);
            btnNavTx.Click += (s, e) => SelectTab(AdminTabMode.TransactionsAudit);
            sidebarPanel.Controls.Add(btnNavTx);

            var btnNavBills = MakeSidebarButton("    Bills Registry", 180, active: false);
            btnNavBills.Click += (s, e) => SelectTab(AdminTabMode.BillsManagement);
            sidebarPanel.Controls.Add(btnNavBills);
        }

        private void SelectTab(AdminTabMode mode)
        {
            activeTab = mode;
            isSidebarOpen = false;
            UpdateTabStyles();
            ConfigureCommandFieldsForTab();
            LoadAdminData();
            LayoutAdminDashboard();
        }

        private Button MakeSidebarButton(string text, int top, bool active)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(18, top),
                Size = new Size(209, 42),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, active ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = active ? InkPrimary : InkSecondary,
                BackColor = active ? BgSurface : Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 245, 185, 66);
            return btn;
        }

        private void BuildContentArea()
        {
            contentPanel = new Panel
            {
                BackColor = BgCanvas
            };
            this.Controls.Add(contentPanel);

            string adminName = string.IsNullOrWhiteSpace(LoginForm.CurrentUserName)
                ? "System Admin"
                : LoginForm.CurrentUserName;

            lblAdminTitle = new Label
            {
                Text = $"Executive Control — {adminName}",
                Font = new Font("Segoe UI", 17.5F, FontStyle.Bold),
                ForeColor = InkPrimary,
                Location = new Point(28, 14),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblAdminTitle);

            lblAdminSub = new Label
            {
                Text = "Full system governance: users, roles, bank accounts, balances, transactions & bills",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = InkSecondary,
                Location = new Point(30, 52),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblAdminSub);

            txtSearch = new TextBox
            {
                Size = new Size(245, 34),
                BackColor = BgPanel,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F),
                PlaceholderText = "Search ID, user, role, type..."
            };
            txtSearch.TextChanged += (s, e) => LoadAdminData();
            contentPanel.Controls.Add(txtSearch);

            btnRefresh = new Button
            {
                Text = "↻  Sync DB",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = GoldHighlight,
                BackColor = BgPanel,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(115, 34),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = GoldPrimary;
            btnRefresh.Click += (s, e) => LoadAdminData();
            contentPanel.Controls.Add(btnRefresh);

            cardTotalUsers = CreateStatCard(GoldPrimary, "TOTAL USERS", out lblTotalUsersVal, "0");
            cardTotalAccounts = CreateStatCard(CyanAccent, "BANK ACCOUNTS", out lblTotalAccountsVal, "0");
            cardTotalLiquidity = CreateStatCard(EmeraldLive, "BANK LIQUIDITY", out lblTotalLiquidityVal, "0.00 EGP");
            cardTotalTx = CreateStatCard(GoldHighlight, "TRANSACTIONS", out lblTotalTxVal, "0");

            contentPanel.Controls.Add(cardTotalUsers);
            contentPanel.Controls.Add(cardTotalAccounts);
            contentPanel.Controls.Add(cardTotalLiquidity);
            contentPanel.Controls.Add(cardTotalTx);

            BuildCommandDeck();

            switcherBar = new Panel
            {
                Size = new Size(620, 38),
                BackColor = BgPanel
            };
            switcherBar.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, switcherBar.Width - 1, switcherBar.Height - 1);
            };
            contentPanel.Controls.Add(switcherBar);

            btnTabUsers = MakeTabButton("Users & Roles", 4, 150);
            btnTabUsers.Click += (s, e) => SelectTab(AdminTabMode.UsersManagement);
            switcherBar.Controls.Add(btnTabUsers);

            btnTabAccounts = MakeTabButton("Accounts", 158, 150);
            btnTabAccounts.Click += (s, e) => SelectTab(AdminTabMode.AccountsManagement);
            switcherBar.Controls.Add(btnTabAccounts);

            btnTabTransactions = MakeTabButton("Transactions", 312, 152);
            btnTabTransactions.Click += (s, e) => SelectTab(AdminTabMode.TransactionsAudit);
            switcherBar.Controls.Add(btnTabTransactions);

            btnTabBills = MakeTabButton("Bills", 468, 148);
            btnTabBills.Click += (s, e) => SelectTab(AdminTabMode.BillsManagement);
            switcherBar.Controls.Add(btnTabBills);

            dgvAdminGrid = new DataGridView
            {
                BackgroundColor = BgPanel,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(34, 51, 84),
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false
            };

            dgvAdminGrid.ColumnHeadersDefaultCellStyle.BackColor = BgSurface;
            dgvAdminGrid.ColumnHeadersDefaultCellStyle.ForeColor = GoldHighlight;
            dgvAdminGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvAdminGrid.ColumnHeadersHeight = 40;

            dgvAdminGrid.DefaultCellStyle.BackColor = BgPanel;
            dgvAdminGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 38, 66)
            };
            dgvAdminGrid.DefaultCellStyle.ForeColor = InkPrimary;
            dgvAdminGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(40, 66, 115);
            dgvAdminGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvAdminGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgvAdminGrid.RowTemplate.Height = 36;

            dgvAdminGrid.SelectionChanged += DgvAdminGrid_SelectionChanged;
            contentPanel.Controls.Add(dgvAdminGrid);
            UpdateTabStyles();
        }

        private void BuildCommandDeck()
        {
            commandDeckPanel = new Panel
            {
                Height = 86,
                BackColor = BgPanel
            };
            commandDeckPanel.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(BorderSubtle, 1f);
                g.DrawRectangle(pen, 0, 0, commandDeckPanel.Width - 1, commandDeckPanel.Height - 1);
                using var bar = new SolidBrush(GoldPrimary);
                g.FillRectangle(bar, 0, 0, 4, commandDeckPanel.Height);
            };
            contentPanel.Controls.Add(commandDeckPanel);

            cmbAdminCommand = new ComboBox
            {
                Location = new Point(16, 14),
                Size = new Size(235, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = GoldHighlight,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            cmbAdminCommand.SelectedIndexChanged += (s, e) => ApplyCommandPlaceholders();
            commandDeckPanel.Controls.Add(cmbAdminCommand);

            txtParamOne = MakeCommandBox(261, 14, 155, "Param 1");
            txtParamTwo = MakeCommandBox(426, 14, 180, "Param 2");
            txtParamThree = MakeCommandBox(616, 14, 180, "Param 3");

            commandDeckPanel.Controls.Add(txtParamOne);
            commandDeckPanel.Controls.Add(txtParamTwo);
            commandDeckPanel.Controls.Add(txtParamThree);

            btnRunCommand = new Button
            {
                Text = "Execute Admin Action",
                Location = new Point(806, 14),
                Size = new Size(185, 32),
                BackColor = GoldPrimary,
                ForeColor = Color.FromArgb(15, 20, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRunCommand.FlatAppearance.BorderSize = 0;
            btnRunCommand.Click += BtnRunCommand_Click;
            commandDeckPanel.Controls.Add(btnRunCommand);

            lblCommandGuide = new Label
            {
                Location = new Point(16, 54),
                Size = new Size(980, 22),
                ForeColor = InkSecondary,
                Font = new Font("Segoe UI", 8.8F),
                BackColor = Color.Transparent
            };
            commandDeckPanel.Controls.Add(lblCommandGuide);
        }

        private TextBox MakeCommandBox(int x, int y, int width, string placeholder)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F),
                PlaceholderText = placeholder
            };
        }

        private void ConfigureCommandFieldsForTab()
        {
            if (cmbAdminCommand == null) return;

            cmbAdminCommand.Items.Clear();

            switch (activeTab)
            {
                case AdminTabMode.UsersManagement:
                    cmbAdminCommand.Items.AddRange(new object[]
                    {
                        "Update User Role",
                        "Toggle User Premium",
                        "Delete User"
                    });
                    break;

                case AdminTabMode.AccountsManagement:
                    cmbAdminCommand.Items.AddRange(new object[]
                    {
                        "Open New Account",
                        "Set Account Balance",
                        "Delete Account"
                    });
                    break;

                case AdminTabMode.TransactionsAudit:
                    cmbAdminCommand.Items.AddRange(new object[]
                    {
                        "Delete Transaction Record"
                    });
                    break;

                case AdminTabMode.BillsManagement:
                    cmbAdminCommand.Items.AddRange(new object[]
                    {
                        "Create Bill for User",
                        "Delete Bill"
                    });
                    break;
            }

            cmbAdminCommand.SelectedIndex = 0;
            ApplyCommandPlaceholders();
        }

        private void ApplyCommandPlaceholders()
        {
            if (cmbAdminCommand == null || cmbAdminCommand.SelectedItem == null) return;

            string cmd = cmbAdminCommand.SelectedItem.ToString() ?? string.Empty;
            txtParamOne.Clear();
            txtParamTwo.Clear();
            txtParamThree.Clear();

            txtParamOne.Visible = true;
            txtParamTwo.Visible = false;
            txtParamThree.Visible = false;

            if (cmd == "Update User Role")
            {
                txtParamOne.PlaceholderText = "User ID";
                txtParamTwo.Visible = true;
                txtParamTwo.PlaceholderText = "Role (Customer / Staff / Admin)";
                lblCommandGuide.Text = "Update Role: Enter User ID and new Role (Customer, Staff, or Admin).";
            }
            else if (cmd == "Toggle User Premium")
            {
                txtParamOne.PlaceholderText = "User ID";
                txtParamTwo.Visible = true;
                txtParamTwo.PlaceholderText = "Days (e.g. 30 or 0 to disable)";
                lblCommandGuide.Text = "Premium Status: Enter User ID and active days (0 disables Premium).";
            }
            else if (cmd == "Delete User")
            {
                txtParamOne.PlaceholderText = "User ID";
                lblCommandGuide.Text = "Delete User: Select a user row or enter User ID to remove user account.";
            }
            else if (cmd == "Open New Account")
            {
                txtParamOne.PlaceholderText = "User ID";
                txtParamTwo.Visible = true;
                txtParamTwo.PlaceholderText = "Account Type (Current / Saving)";
                txtParamThree.Visible = true;
                txtParamThree.PlaceholderText = "Initial Balance (EGP)";
                lblCommandGuide.Text = "Open Account: Enter User ID, Account Type, and Initial Balance.";
            }
            else if (cmd == "Set Account Balance")
            {
                txtParamOne.PlaceholderText = "Account ID";
                txtParamTwo.Visible = true;
                txtParamTwo.PlaceholderText = "New Balance (EGP)";
                txtParamThree.Visible = true;
                txtParamThree.PlaceholderText = "Audit Reason (Optional)";
                lblCommandGuide.Text = "Set Balance: Updates account balance inside BeginTransaction and logs an audit Transaction.";
            }
            else if (cmd == "Delete Account")
            {
                txtParamOne.PlaceholderText = "Account ID";
                lblCommandGuide.Text = "Delete Account: Select an account row or enter Account ID to remove it.";
            }
            else if (cmd == "Delete Transaction Record")
            {
                txtParamOne.PlaceholderText = "Transaction ID";
                lblCommandGuide.Text = "Delete Transaction: Select a transaction row or enter Transaction ID.";
            }
            else if (cmd == "Create Bill for User")
            {
                txtParamOne.PlaceholderText = "User ID";
                txtParamTwo.Visible = true;
                txtParamTwo.PlaceholderText = "Biller & SubNo (e.g. Electricity|12345)";
                txtParamThree.Visible = true;
                txtParamThree.PlaceholderText = "Amount (EGP)";
                lblCommandGuide.Text = "Create Bill: Enter User ID, 'Biller|SubscriberNo', and Amount.";
            }
            else if (cmd == "Delete Bill")
            {
                txtParamOne.PlaceholderText = "Bill ID";
                lblCommandGuide.Text = "Delete Bill: Select a bill row or enter Bill ID to delete.";
            }
        }

        private static object? TryGetCellValue(DataGridViewRow? row, string columnName)
        {
            if (row == null || row.DataGridView == null || string.IsNullOrWhiteSpace(columnName))
                return null;
            if (!row.DataGridView.Columns.Contains(columnName))
                return null;
            return row.Cells[columnName]?.Value;
        }

        private void DgvAdminGrid_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvAdminGrid.CurrentRow == null || txtParamOne == null) return;

            try
            {
                string? idVal = activeTab switch
                {
                    AdminTabMode.UsersManagement => TryGetCellValue(dgvAdminGrid.CurrentRow, "UserID")?.ToString(),
                    AdminTabMode.AccountsManagement => TryGetCellValue(dgvAdminGrid.CurrentRow, "AccountID")?.ToString(),
                    AdminTabMode.TransactionsAudit => TryGetCellValue(dgvAdminGrid.CurrentRow, "TxID")?.ToString(),
                    AdminTabMode.BillsManagement => TryGetCellValue(dgvAdminGrid.CurrentRow, "BillID")?.ToString(),
                    _ => null
                };

                if (!string.IsNullOrWhiteSpace(idVal))
                {
                    txtParamOne.Text = idVal;
                }
            }
            catch { }
        }

        private void BtnRunCommand_Click(object? sender, EventArgs e)
        {
            string cmd = cmbAdminCommand.SelectedItem?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(cmd)) return;

            using (var auth = new VerifyAdminCredentialsDialog(cmd, LoginForm.CurrentUserName))
            {
                if (auth.ShowDialog(this) != DialogResult.OK || !auth.IsAuthorized)
                    return;
            }

            using var db = new OnlineBankingDbContext();
            db.Database.SetCommandTimeout(10);

            try
            {
                if (cmd == "Update User Role")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int userId) || userId <= 0)
                    {
                        MessageBox.Show("Enter a valid User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    string newRole = txtParamTwo.Text.Trim();
                    if (string.IsNullOrWhiteSpace(newRole))
                    {
                        MessageBox.Show("Enter a valid Role (Customer, Staff, Admin).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var user = db.Users.FirstOrDefault(u => u.UserId == userId);
                    if (user == null)
                    {
                        MessageBox.Show($"User #{userId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    user.UserRole = newRole;
                    db.SaveChanges();
                    MessageBox.Show($"User #{userId} role updated to '{newRole}'.", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Toggle User Premium")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int userId) || userId <= 0)
                    {
                        MessageBox.Show("Enter a valid User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!int.TryParse(txtParamTwo.Text.Trim(), out int days))
                    {
                        MessageBox.Show("Enter valid days (e.g. 30 or 0).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var user = db.Users.FirstOrDefault(u => u.UserId == userId);
                    if (user == null)
                    {
                        MessageBox.Show($"User #{userId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (days > 0)
                    {
                        user.IsPremium = true;
                        user.PremiumExpiryDate = DateTime.Now.AddDays(days);
                    }
                    else
                    {
                        user.IsPremium = false;
                        user.PremiumExpiryDate = null;
                    }

                    db.SaveChanges();
                    MessageBox.Show($"User #{userId} Premium status updated.", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Delete User")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int userId) || userId <= 0)
                    {
                        MessageBox.Show("Enter a valid User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var user = db.Users.FirstOrDefault(u => u.UserId == userId);
                    if (user == null)
                    {
                        MessageBox.Show($"User #{userId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var confirm = MessageBox.Show($"Delete User #{userId} ({user.FullName}) permanently?",
                        "Confirm Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (confirm != DialogResult.Yes) return;

                    db.Users.Remove(user);
                    db.SaveChanges();
                    MessageBox.Show($"User #{userId} deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Open New Account")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int userId) || userId <= 0)
                    {
                        MessageBox.Show("Enter a valid User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!db.Users.Any(u => u.UserId == userId))
                    {
                        MessageBox.Show($"User #{userId} does not exist.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    string accType = string.IsNullOrWhiteSpace(txtParamTwo.Text) ? "Current" : txtParamTwo.Text.Trim();
                    if (!decimal.TryParse(txtParamThree.Text.Trim(), out decimal initBal) || initBal < 0)
                    {
                        MessageBox.Show("Enter a valid non-negative initial balance.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    using var tx = db.Database.BeginTransaction();
                    var newAcc = new Account
                    {
                        UserId = userId,
                        AccountType = accType,
                        Balance = initBal
                    };
                    db.Accounts.Add(newAcc);
                    db.SaveChanges();

                    if (initBal > 0)
                    {
                        db.Transactions.Add(new Transaction
                        {
                            SourceAccountId = newAcc.AccountId,
                            DestinationAccountId = null,
                            Amount = initBal,
                            TransactionsType = "Admin Opening Balance",
                            TransactionsTime = DateTime.Now
                        });
                        db.SaveChanges();
                    }

                    tx.Commit();
                    MessageBox.Show($"Account #{newAcc.AccountId} opened for User #{userId}.", "Account Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Set Account Balance")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int accId) || accId <= 0)
                    {
                        MessageBox.Show("Enter a valid Account ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!decimal.TryParse(txtParamTwo.Text.Trim(), out decimal newBalance) || newBalance < 0)
                    {
                        MessageBox.Show("Enter a valid non-negative balance.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    using var tx = db.Database.BeginTransaction();
                    var acc = db.Accounts.FirstOrDefault(a => a.AccountId == accId);
                    if (acc == null)
                    {
                        tx.Rollback();
                        MessageBox.Show($"Account #{accId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    decimal oldBal = Convert.ToDecimal(acc.Balance);
                    decimal diff = Math.Abs(newBalance - oldBal);
                    acc.Balance = newBalance;

                    string reason = string.IsNullOrWhiteSpace(txtParamThree.Text) ? "Admin Adjustment" : txtParamThree.Text.Trim();
                    string txLabel = $"Admin Balance Set #{acc.AccountId}: {reason}";
                    if (txLabel.Length > 100) txLabel = txLabel[..100];

                    db.Transactions.Add(new Transaction
                    {
                        SourceAccountId = acc.AccountId,
                        DestinationAccountId = null,
                        Amount = diff,
                        TransactionsType = txLabel,
                        TransactionsTime = DateTime.Now
                    });

                    db.SaveChanges();
                    tx.Commit();
                    MessageBox.Show($"Account #{accId} balance updated to {newBalance:N2} EGP.", "Balance Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Delete Account")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int accId) || accId <= 0)
                    {
                        MessageBox.Show("Enter a valid Account ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var acc = db.Accounts.FirstOrDefault(a => a.AccountId == accId);
                    if (acc == null)
                    {
                        MessageBox.Show($"Account #{accId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Accounts.Remove(acc);
                    db.SaveChanges();
                    MessageBox.Show($"Account #{accId} deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Delete Transaction Record")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int txId) || txId <= 0)
                    {
                        MessageBox.Show("Enter a valid Transaction ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var txRow = db.Transactions.FirstOrDefault(t => t.TransactionsId == txId);
                    if (txRow == null)
                    {
                        MessageBox.Show($"Transaction #{txId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Transactions.Remove(txRow);
                    db.SaveChanges();
                    MessageBox.Show($"Transaction #{txId} removed.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Create Bill for User")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int userId) || userId <= 0)
                    {
                        MessageBox.Show("Enter a valid User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!db.Users.Any(u => u.UserId == userId))
                    {
                        MessageBox.Show($"User #{userId} does not exist.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string rawBiller = txtParamTwo.Text.Trim();
                    string billerName = "Utility Bill";
                    string subNo = "0000";

                    if (!string.IsNullOrWhiteSpace(rawBiller))
                    {
                        var parts = rawBiller.Split('|', StringSplitOptions.TrimEntries);
                        billerName = parts[0];
                        subNo = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1] : "REF-AUTO";
                    }

                    if (!decimal.TryParse(txtParamThree.Text.Trim(), out decimal amount) || amount <= 0)
                    {
                        MessageBox.Show("Enter a valid positive bill amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Bills.Add(new Bill
                    {
                        UserId = userId,
                        BillerName = billerName,
                        SubscriberNumber = subNo,
                        Amount = amount,
                        PaymentStatus = "Unpaid",
                        PaymentDate = null
                    });
                    db.SaveChanges();
                    MessageBox.Show($"Bill ({amount:N2} EGP) created for User #{userId}.", "Bill Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (cmd == "Delete Bill")
                {
                    if (!int.TryParse(txtParamOne.Text.Trim(), out int billId) || billId <= 0)
                    {
                        MessageBox.Show("Enter a valid Bill ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var bill = db.Bills.FirstOrDefault(b => b.BillId == billId);
                    if (bill == null)
                    {
                        MessageBox.Show($"Bill #{billId} not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Bills.Remove(bill);
                    db.SaveChanges();
                    MessageBox.Show($"Bill #{billId} deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                ApplyCommandPlaceholders();
                LoadAdminData();
            }
            catch (Exception ex)
            {
                string err = ex.InnerException?.InnerException?.Message
                             ?? ex.InnerException?.Message
                             ?? ex.Message;
                MessageBox.Show("Admin operation failed:\n" + err,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Button MakeTabButton(string text, int x, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 4),
                Size = new Size(width, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void UpdateTabStyles()
        {
            SetTabActive(btnTabUsers, activeTab == AdminTabMode.UsersManagement);
            SetTabActive(btnTabAccounts, activeTab == AdminTabMode.AccountsManagement);
            SetTabActive(btnTabTransactions, activeTab == AdminTabMode.TransactionsAudit);
            SetTabActive(btnTabBills, activeTab == AdminTabMode.BillsManagement);
        }

        private void SetTabActive(Button btn, bool active)
        {
            if (btn == null) return;
            btn.BackColor = active ? GoldPrimary : Color.Transparent;
            btn.ForeColor = active ? BgCanvas : InkSecondary;
        }

        private Panel CreateStatCard(Color accent, string title, out Label valLabel, string initVal)
        {
            var card = new Panel
            {
                BackColor = BgPanel
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.2F, FontStyle.Bold),
                ForeColor = InkSecondary,
                Location = new Point(16, 14),
                AutoSize = true
            };
            card.Controls.Add(lblTitle);

            valLabel = new Label
            {
                Text = initVal,
                Font = new Font("Segoe UI", 15.5F, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(16, 42),
                AutoSize = true
            };
            card.Controls.Add(valLabel);

            card.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var barBrush = new SolidBrush(accent);
                g.FillRectangle(barBrush, 0, 0, card.Width, 3);
                using var borderPen = new Pen(BorderSubtle, 1f);
                g.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            };

            return card;
        }

        private void LayoutAdminDashboard()
        {
            if (topBarPanel == null || sidebarPanel == null || contentPanel == null || dgvAdminGrid == null)
                return;

            this.SuspendLayout();
            contentPanel.SuspendLayout();

            int topOffset = topBarPanel.Height;
            int bodyHeight = Math.Max(480, this.ClientSize.Height - topOffset);
            int leftWidth = isSidebarOpen ? SidebarWidth : 0;

            sidebarPanel.Visible = isSidebarOpen;
            if (isSidebarOpen)
            {
                sidebarPanel.SetBounds(0, topOffset, leftWidth, bodyHeight);
            }

            contentPanel.SetBounds(leftWidth, topOffset, Math.Max(580, this.ClientSize.Width - leftWidth), bodyHeight);

            int marginX = 28;
            int gap = 16;
            int usableWidth = Math.Max(580, contentPanel.ClientSize.Width - (marginX * 2));
            int rightEdge = marginX + usableWidth;

            if (btnRefresh != null)
            {
                btnRefresh.Location = new Point(rightEdge - btnRefresh.Width, 18);
            }
            if (txtSearch != null && btnRefresh != null)
            {
                txtSearch.Location = new Point(btnRefresh.Left - txtSearch.Width - 10, 18);
            }

            int cardCount = 4;
            int cardWidth = Math.Max(155, (usableWidth - (gap * (cardCount - 1))) / cardCount);
            int cardsTop = 88;
            int cardHeight = 92;

            cardTotalUsers.SetBounds(marginX, cardsTop, cardWidth, cardHeight);
            cardTotalAccounts.SetBounds(marginX + (cardWidth + gap), cardsTop, cardWidth, cardHeight);
            cardTotalLiquidity.SetBounds(marginX + ((cardWidth + gap) * 2), cardsTop, cardWidth, cardHeight);
            cardTotalTx.SetBounds(marginX + ((cardWidth + gap) * 3), cardsTop, cardWidth, cardHeight);

            int deckTop = cardsTop + cardHeight + 14;
            if (commandDeckPanel != null)
            {
                commandDeckPanel.SetBounds(marginX, deckTop, usableWidth, 86);
                if (btnRunCommand != null)
                {
                    btnRunCommand.Location = new Point(Math.Max(806, usableWidth - btnRunCommand.Width - 16), 14);
                }
            }

            int barTop = deckTop + 100;
            if (switcherBar != null)
            {
                switcherBar.Location = new Point(marginX, barTop);
            }

            int gridTop = barTop + 48;
            int gridHeight = Math.Max(180, contentPanel.ClientSize.Height - gridTop - 20);
            dgvAdminGrid.SetBounds(marginX, gridTop, usableWidth, gridHeight);

            contentPanel.ResumeLayout(true);
            this.ResumeLayout(true);
        }

        private void LoadAdminData()
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                var users = db.Users.AsNoTracking().OrderBy(u => u.UserId).ToList();
                var accounts = db.Accounts.AsNoTracking().OrderBy(a => a.AccountId).ToList();
                var transactions = db.Transactions.AsNoTracking().OrderByDescending(t => t.TransactionsTime).ToList();
                var bills = db.Bills.AsNoTracking().OrderByDescending(b => b.BillId).ToList();

                decimal totalLiquidity = accounts.Sum(a => Convert.ToDecimal(a.Balance));

                lblTotalUsersVal.Text = users.Count.ToString();
                lblTotalAccountsVal.Text = accounts.Count.ToString();
                lblTotalLiquidityVal.Text = $"{totalLiquidity:N2} EGP";
                lblTotalTxVal.Text = transactions.Count.ToString();

                string query = txtSearch != null ? txtSearch.Text.Trim().ToLower() : string.Empty;

                dgvAdminGrid.DataSource = null;

                if (activeTab == AdminTabMode.UsersManagement)
                {
                    dgvAdminGrid.DataSource = users
                        .Where(u => string.IsNullOrEmpty(query) ||
                                    u.UserId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(u.FullName) && u.FullName.ToLower().Contains(query)) ||
                                    (!string.IsNullOrEmpty(u.UserRole) && u.UserRole.ToLower().Contains(query)))
                        .Select(u => new
                        {
                            UserID = u.UserId,
                            Username = u.FullName,
                            Role = string.IsNullOrWhiteSpace(u.UserRole) ? "Customer" : u.UserRole,
                            Premium = u.IsPremium == true ? "Active" : "Standard",
                            Expiry = u.PremiumExpiryDate.HasValue
                                ? u.PremiumExpiryDate.Value.ToString("dd/MM/yyyy")
                                : "—"
                        })
                        .ToList();
                }
                else if (activeTab == AdminTabMode.AccountsManagement)
                {
                    dgvAdminGrid.DataSource = accounts
                        .Where(a => string.IsNullOrEmpty(query) ||
                                    a.AccountId.ToString().Contains(query) ||
                                    a.UserId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(a.AccountType) && a.AccountType.ToLower().Contains(query)))
                        .Select(a => new
                        {
                            AccountID = a.AccountId,
                            UserID = a.UserId,
                            Type = string.IsNullOrWhiteSpace(a.AccountType) ? "Account" : a.AccountType,
                            Balance = $"{Convert.ToDecimal(a.Balance):N2} EGP"
                        })
                        .ToList();
                }
                else if (activeTab == AdminTabMode.TransactionsAudit)
                {
                    dgvAdminGrid.DataSource = transactions
                        .Where(t => string.IsNullOrEmpty(query) ||
                                    t.TransactionsId.ToString().Contains(query) ||
                                    t.SourceAccountId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(t.TransactionsType) && t.TransactionsType.ToLower().Contains(query)))
                        .Take(250)
                        .Select(t => new
                        {
                            TxID = t.TransactionsId,
                            FromAcc = $"#{t.SourceAccountId}",
                            ToAcc = t.DestinationAccountId.HasValue ? $"#{t.DestinationAccountId.Value}" : "—",
                            Amount = $"{t.Amount:N2} EGP",
                            Type = t.TransactionsType,
                            Date = t.TransactionsTime.HasValue
                                ? t.TransactionsTime.Value.ToString("dd/MM/yyyy hh:mm tt")
                                : "—"
                        })
                        .ToList();
                }
                else
                {
                    dgvAdminGrid.DataSource = bills
                        .Where(b => string.IsNullOrEmpty(query) ||
                                    b.BillId.ToString().Contains(query) ||
                                    b.UserId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(b.BillerName) && b.BillerName.ToLower().Contains(query)) ||
                                    (!string.IsNullOrEmpty(b.SubscriberNumber) && b.SubscriberNumber.ToLower().Contains(query)))
                        .Select(b => new
                        {
                            BillID = b.BillId,
                            UserID = b.UserId,
                            Biller = b.BillerName,
                            Subscriber = b.SubscriberNumber,
                            Amount = $"{b.Amount:N2} EGP",
                            Status = string.IsNullOrWhiteSpace(b.PaymentStatus) ? "Unpaid" : b.PaymentStatus
                        })
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load admin data:\n" + ex.Message,
                    "Database Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}