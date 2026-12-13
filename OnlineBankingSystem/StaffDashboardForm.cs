using Microsoft.EntityFrameworkCore;
using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class StaffDashboardForm : Form
    {
        // لوحة الألوان المتناسقة مع النظام (Dark Navy / Cyan / Emerald / Gold)
        private static readonly Color BgCanvas = Color.FromArgb(11, 17, 32);
        private static readonly Color BgSidebar = Color.FromArgb(15, 23, 42);
        private static readonly Color BgPanel = Color.FromArgb(20, 30, 48);
        private static readonly Color BgField = Color.FromArgb(13, 20, 36);
        private static readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private static readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);

        private static readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private static readonly Color EmeraldLive = Color.FromArgb(52, 211, 153);
        private static readonly Color GoldPrimary = Color.FromArgb(245, 185, 66);
        private static readonly Color RoseAlert = Color.FromArgb(251, 113, 133);

        private static readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private static readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private enum StaffTabMode
        {
            AccountsOverview,
            RecentTransactions,
            PendingBillsQueue
        }

        private Panel topBarPanel;
        private Panel sidebarPanel;
        private Panel contentPanel;
        private Panel actionStripPanel;

        private bool isSidebarOpen = false;
        private const int SidebarWidth = 240;

        private Label lblStaffTitle;
        private Label lblStaffSub;
        private Button btnRefresh;
        private TextBox txtSearch;

        private Panel cardTotalAccounts;
        private Label lblTotalAccountsVal;

        private Panel cardTotalLiquidity;
        private Label lblTotalLiquidityVal;

        private Panel cardRecentTx;
        private Label lblRecentTxVal;

        private Panel cardOpenBills;
        private Label lblOpenBillsVal;

        // شريط العمليات السريعة للموظف (Deposit / Withdraw + Add Bill + Delete Bill)
        private ComboBox cmbActionType;
        private TextBox txtTargetId;
        private TextBox txtSecondaryField;
        private TextBox txtAmountOrSub;
        private Button btnExecuteAction;
        private Label lblActionHint;

        private Panel switcherBar;
        private Button btnTabAccounts;
        private Button btnTabTransactions;
        private Button btnTabBills;
        private StaffTabMode activeTab = StaffTabMode.AccountsOverview;

        private DataGridView dgvStaffGrid;

        public StaffDashboardForm()
        {
            InitializeComponent();
            BuildStaffDashboard();
        }

        private void BuildStaffDashboard()
        {
            this.SuspendLayout();

            this.Text = "Nexus Institutional Banking — Staff Operations Console";
            this.MinimumSize = new Size(1100, 720);
            this.Size = new Size(1320, 820);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;

            this.Load += (s, e) =>
            {
                WindowStateManager.Restore(this, "StaffDashboard");
                LayoutStaffDashboard();
                LoadStaffData();
            };

            this.Resize += (s, e) => LayoutStaffDashboard();

            this.FormClosing += (s, e) =>
            {
                WindowStateManager.Save(this, "StaffDashboard");
            };

            BuildTopBar();
            BuildSidebar();
            BuildContentArea();

            ConfigureActionFieldsForMode();
            LayoutStaffDashboard();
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
            };
            this.Controls.Add(topBarPanel);

            var pnlBrand = new Panel
            {
                Location = new Point(20, 12),
                Size = new Size(340, 52),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlBrand.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using var grad = new LinearGradientBrush(
                    new Rectangle(2, 8, 36, 36), CyanAccent, EmeraldLive, 45f);
                g.FillEllipse(grad, 2, 8, 36, 36);

                using var iconFont = new Font("Segoe UI", 13F, FontStyle.Bold);
                using var whiteBrush = new SolidBrush(Color.White);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("S", iconFont, whiteBrush, new RectangleF(2, 8, 36, 36), sf);

                using var titleFont = new Font("Segoe UI", 13F, FontStyle.Bold);
                using var titleBrush = new SolidBrush(InkPrimary);
                g.DrawString("NEXUS STAFF DESK", titleFont, titleBrush, 46, 5);

                using var subFont = new Font("Segoe UI", 8F, FontStyle.Bold);
                using var subBrush = new SolidBrush(isSidebarOpen ? EmeraldLive : CyanAccent);
                string stateText = isSidebarOpen ? "OPERATIONS MENU • OPEN" : "OPERATIONS MENU • CLICK";
                g.DrawString(stateText, subFont, subBrush, 47, 30);
            };
            pnlBrand.Click += (s, e) =>
            {
                isSidebarOpen = !isSidebarOpen;
                pnlBrand.Invalidate();
                LayoutStaffDashboard();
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

                var login = new LoginForm();
                login.Show();
                this.Hide();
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

            var btnAccountsNav = MakeSidebarButton("    Accounts Desk", 24, active: true);
            btnAccountsNav.Click += (s, e) =>
            {
                activeTab = StaffTabMode.AccountsOverview;
                UpdateTabStyles();
                LoadStaffData();
                isSidebarOpen = false;
                LayoutStaffDashboard();
            };
            sidebarPanel.Controls.Add(btnAccountsNav);

            var btnTxNav = MakeSidebarButton("    Transactions Log", 76, active: false);
            btnTxNav.Click += (s, e) =>
            {
                activeTab = StaffTabMode.RecentTransactions;
                UpdateTabStyles();
                LoadStaffData();
                isSidebarOpen = false;
                LayoutStaffDashboard();
            };
            sidebarPanel.Controls.Add(btnTxNav);

            var btnBillsNav = MakeSidebarButton("    Pending Bills", 128, active: false);
            btnBillsNav.Click += (s, e) =>
            {
                activeTab = StaffTabMode.PendingBillsQueue;
                UpdateTabStyles();
                LoadStaffData();
                isSidebarOpen = false;
                LayoutStaffDashboard();
            };
            sidebarPanel.Controls.Add(btnBillsNav);
        }

        private Button MakeSidebarButton(string text, int top, bool active)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(18, top),
                Size = new Size(204, 42),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, active ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = active ? InkPrimary : InkSecondary,
                BackColor = active ? BgSurface : Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 56, 189, 248);
            return btn;
        }

        private void BuildContentArea()
        {
            contentPanel = new Panel
            {
                BackColor = BgCanvas
            };
            this.Controls.Add(contentPanel);

            string staffName = string.IsNullOrWhiteSpace(LoginForm.CurrentUserName)
                ? "Staff Member"
                : LoginForm.CurrentUserName;

            lblStaffTitle = new Label
            {
                Text = $"Staff Operations — {staffName}",
                Font = new Font("Segoe UI", 17.5F, FontStyle.Bold),
                ForeColor = InkPrimary,
                Location = new Point(28, 14),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblStaffTitle);

            lblStaffSub = new Label
            {
                Text = "Execute deposits/withdrawals, issue customer bills, and monitor accounts & transactions",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = InkSecondary,
                Location = new Point(30, 52),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblStaffSub);

            txtSearch = new TextBox
            {
                Size = new Size(235, 34),
                BackColor = BgPanel,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5F),
                PlaceholderText = "Filter by ID, type, or biller..."
            };
            txtSearch.TextChanged += (s, e) => LoadStaffData();
            contentPanel.Controls.Add(txtSearch);

            btnRefresh = new Button
            {
                Text = "↻  Refresh",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = CyanAccent,
                BackColor = BgPanel,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(115, 34),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = CyanAccent;
            btnRefresh.Click += (s, e) => LoadStaffData();
            contentPanel.Controls.Add(btnRefresh);

            cardTotalAccounts = CreateStatCard(CyanAccent, "TOTAL ACCOUNTS", out lblTotalAccountsVal, "0");
            cardTotalLiquidity = CreateStatCard(EmeraldLive, "TOTAL LIQUIDITY", out lblTotalLiquidityVal, "0.00 EGP");
            cardRecentTx = CreateStatCard(GoldPrimary, "TRANSACTIONS", out lblRecentTxVal, "0");
            cardOpenBills = CreateStatCard(RoseAlert, "UNPAID BILLS", out lblOpenBillsVal, "0");

            contentPanel.Controls.Add(cardTotalAccounts);
            contentPanel.Controls.Add(cardTotalLiquidity);
            contentPanel.Controls.Add(cardRecentTx);
            contentPanel.Controls.Add(cardOpenBills);

            BuildActionStrip();

            switcherBar = new Panel
            {
                Size = new Size(460, 38),
                BackColor = BgPanel
            };
            switcherBar.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, switcherBar.Width - 1, switcherBar.Height - 1);
            };
            contentPanel.Controls.Add(switcherBar);

            btnTabAccounts = MakeTabButton("Accounts", 4, 148);
            btnTabAccounts.Click += (s, e) => { activeTab = StaffTabMode.AccountsOverview; UpdateTabStyles(); LoadStaffData(); };
            switcherBar.Controls.Add(btnTabAccounts);

            btnTabTransactions = MakeTabButton("Transactions", 156, 152);
            btnTabTransactions.Click += (s, e) => { activeTab = StaffTabMode.RecentTransactions; UpdateTabStyles(); LoadStaffData(); };
            switcherBar.Controls.Add(btnTabTransactions);

            btnTabBills = MakeTabButton("Unpaid Bills", 312, 144);
            btnTabBills.Click += (s, e) => { activeTab = StaffTabMode.PendingBillsQueue; UpdateTabStyles(); LoadStaffData(); };
            switcherBar.Controls.Add(btnTabBills);

            dgvStaffGrid = new DataGridView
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

            dgvStaffGrid.ColumnHeadersDefaultCellStyle.BackColor = BgSurface;
            dgvStaffGrid.ColumnHeadersDefaultCellStyle.ForeColor = CyanAccent;
            dgvStaffGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvStaffGrid.ColumnHeadersHeight = 40;

            dgvStaffGrid.DefaultCellStyle.BackColor = BgPanel;
            dgvStaffGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 38, 66)
            };
            dgvStaffGrid.DefaultCellStyle.ForeColor = InkPrimary;
            dgvStaffGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 64, 110);
            dgvStaffGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvStaffGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgvStaffGrid.RowTemplate.Height = 36;

            dgvStaffGrid.SelectionChanged += DgvStaffGrid_SelectionChanged;
            contentPanel.Controls.Add(dgvStaffGrid);
            UpdateTabStyles();
        }

        private void BuildActionStrip()
        {
            actionStripPanel = new Panel
            {
                Height = 84,
                BackColor = BgPanel
            };
            actionStripPanel.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(BorderSubtle, 1f);
                g.DrawRectangle(pen, 0, 0, actionStripPanel.Width - 1, actionStripPanel.Height - 1);
                using var bar = new SolidBrush(GoldPrimary);
                g.FillRectangle(bar, 0, 0, 4, actionStripPanel.Height);
            };
            contentPanel.Controls.Add(actionStripPanel);

            cmbActionType = new ComboBox
            {
                Location = new Point(16, 14),
                Size = new Size(210, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = GoldPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            cmbActionType.Items.AddRange(new object[]
            {
                "Deposit to Account",
                "Withdraw from Account",
                "Add Bill for User",
                "Delete Unpaid Bill"
            });
            cmbActionType.SelectedIndex = 0;
            cmbActionType.SelectedIndexChanged += (s, e) => ConfigureActionFieldsForMode();
            actionStripPanel.Controls.Add(cmbActionType);

            txtTargetId = MakeActionBox(236, 14, 130, "Account ID");
            actionStripPanel.Controls.Add(txtTargetId);

            txtSecondaryField = MakeActionBox(376, 14, 180, "Amount (EGP)");
            actionStripPanel.Controls.Add(txtSecondaryField);

            txtAmountOrSub = MakeActionBox(566, 14, 210, "Note / Reason");
            actionStripPanel.Controls.Add(txtAmountOrSub);

            btnExecuteAction = new Button
            {
                Text = "Execute Operation",
                Location = new Point(786, 14),
                Size = new Size(165, 32),
                BackColor = EmeraldLive,
                ForeColor = Color.FromArgb(10, 20, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnExecuteAction.FlatAppearance.BorderSize = 0;
            btnExecuteAction.Click += BtnExecuteAction_Click;
            actionStripPanel.Controls.Add(btnExecuteAction);

            lblActionHint = new Label
            {
                Location = new Point(16, 52),
                Size = new Size(940, 22),
                ForeColor = InkSecondary,
                Font = new Font("Segoe UI", 8.8F),
                BackColor = Color.Transparent
            };
            actionStripPanel.Controls.Add(lblActionHint);
        }

        private TextBox MakeActionBox(int x, int y, int width, string placeholder)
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

        private void ConfigureActionFieldsForMode()
        {
            if (cmbActionType == null) return;

            int idx = cmbActionType.SelectedIndex;
            txtTargetId.Clear();
            txtSecondaryField.Clear();
            txtAmountOrSub.Clear();

            if (idx == 0 || idx == 1) // Deposit / Withdraw
            {
                txtTargetId.Visible = true;
                txtSecondaryField.Visible = true;
                txtAmountOrSub.Visible = true;

                txtTargetId.PlaceholderText = "Account ID";
                txtSecondaryField.PlaceholderText = "Amount (EGP)";
                txtAmountOrSub.PlaceholderText = "Note (Optional)";
                lblActionHint.Text = idx == 0
                    ? "Deposit: Enter Account ID and Amount to credit balance and log transaction."
                    : "Withdraw: Enter Account ID and Amount to debit balance (checks available funds).";
            }
            else if (idx == 2) // Add Bill for User
            {
                txtTargetId.Visible = true;
                txtSecondaryField.Visible = true;
                txtAmountOrSub.Visible = true;

                txtTargetId.PlaceholderText = "User ID";
                txtSecondaryField.PlaceholderText = "Biller Name";
                txtAmountOrSub.PlaceholderText = "Subscriber No.";
                lblActionHint.Text = "Add Bill: Enter User ID, Biller Name, Subscriber No., and type Amount in Note box (e.g. 250).";
            }
            else // Delete Unpaid Bill
            {
                txtTargetId.Visible = true;
                txtSecondaryField.Visible = false;
                txtAmountOrSub.Visible = false;

                txtTargetId.PlaceholderText = "Bill ID";
                lblActionHint.Text = "Delete Unpaid Bill: Select a bill row or enter Bill ID to remove it from Bills.";
            }
        }
        private static object? TryGetCellValue(DataGridViewRow? row, string columnName)
        {
            if (row == null || string.IsNullOrWhiteSpace(columnName))
                return null;

            if (!row.DataGridView.Columns.Contains(columnName))
                return null;

            return row.Cells[columnName]?.Value;
        }

        private void DgvStaffGrid_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvStaffGrid.CurrentRow == null || cmbActionType == null || txtTargetId == null)
                return;

            int idx = cmbActionType.SelectedIndex;

            if (activeTab == StaffTabMode.AccountsOverview && (idx == 0 || idx == 1))
            {
                var val = TryGetCellValue(dgvStaffGrid.CurrentRow, "AccountID");
                if (val != null)
                    txtTargetId.Text = val.ToString();
            }
            else if (activeTab == StaffTabMode.PendingBillsQueue && idx == 3)
            {
                var val = TryGetCellValue(dgvStaffGrid.CurrentRow, "BillID");
                if (val != null)
                    txtTargetId.Text = val.ToString();
            }
        }

        private void BtnExecuteAction_Click(object sender, EventArgs e)
        {
            string opName = cmbActionType.SelectedItem?.ToString() ?? "Staff Operation";
            using (var authDialog = new VerifyStaffCredentialsDialog(opName, LoginForm.CurrentUserName))
            {
                if (authDialog.ShowDialog(this) != DialogResult.OK || !authDialog.IsVerified)
                {
                    return;
                }
            }

            int idx = cmbActionType.SelectedIndex;

            if (idx == 0 || idx == 1) // Deposit / Withdraw
            {
                bool isDeposit = (idx == 0);
                if (!int.TryParse(txtTargetId.Text.Trim(), out int accId) || accId <= 0)
                {
                    MessageBox.Show("Please enter a valid numeric Account ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!decimal.TryParse(txtSecondaryField.Text.Trim(), out decimal amount) || amount <= 0)
                {
                    MessageBox.Show("Please enter a valid positive amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);
                using var tx = db.Database.BeginTransaction();
                try
                {
                    var acc = db.Accounts.FirstOrDefault(a => a.AccountId == accId);
                    if (acc == null)
                    {
                        tx.Rollback();
                        MessageBox.Show($"Account #{accId} was not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (!isDeposit && acc.Balance < amount)
                    {
                        tx.Rollback();
                        MessageBox.Show($"Insufficient balance in Account #{accId} ({acc.Balance:N2} EGP).", "Insufficient Funds", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    acc.Balance = isDeposit ? acc.Balance + amount : acc.Balance - amount;

                    string note = string.IsNullOrWhiteSpace(txtAmountOrSub.Text) ? "" : $" - {txtAmountOrSub.Text.Trim()}";
                    string txType = isDeposit
                        ? $"Staff Deposit #{acc.AccountId}{note}"
                        : $"Staff Withdraw #{acc.AccountId}{note}";
                    if (txType.Length > 100) txType = txType[..100];

                    db.Transactions.Add(new Transaction
                    {
                        SourceAccountId = acc.AccountId,
                        DestinationAccountId = null,
                        Amount = amount,
                        TransactionsType = txType,
                        TransactionsTime = DateTime.Now
                    });

                    db.SaveChanges();
                    tx.Commit();

                    MessageBox.Show(
                        $"{(isDeposit ? "Deposit" : "Withdrawal")} of {amount:N2} EGP completed on Account #{acc.AccountId}.",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ConfigureActionFieldsForMode();
                    LoadStaffData();
                }
                catch (Exception ex)
                {
                    try { tx.Rollback(); } catch { }
                    MessageBox.Show("Operation failed:\n" + (ex.InnerException?.Message ?? ex.Message), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else if (idx == 2) // Add Bill for User
            {
                if (!int.TryParse(txtTargetId.Text.Trim(), out int userId) || userId <= 0)
                {
                    MessageBox.Show("Please enter a valid numeric User ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                string biller = txtSecondaryField.Text.Trim();
                string subNo = txtAmountOrSub.Text.Trim();

                if (string.IsNullOrWhiteSpace(biller) || string.IsNullOrWhiteSpace(subNo))
                {
                    MessageBox.Show("Please enter both Biller Name and Subscriber No.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string amtInput = Microsoft.VisualBasic.Interaction.InputBox(
                    "Enter Bill Amount (EGP):", "New Bill Amount", "150");

                if (!decimal.TryParse(amtInput.Trim(), out decimal billAmount) || billAmount <= 0)
                {
                    MessageBox.Show("Please enter a valid positive bill amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);
                try
                {
                    bool userExists = db.Users.Any(u => u.UserId == userId);
                    if (!userExists)
                    {
                        MessageBox.Show($"User #{userId} does not exist.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Bills.Add(new Bill
                    {
                        UserId = userId,
                        BillerName = biller,
                        SubscriberNumber = subNo,
                        Amount = billAmount,
                        PaymentStatus = "Unpaid",
                        PaymentDate = null
                    });

                    db.SaveChanges();
                    MessageBox.Show($"Unpaid bill ({billAmount:N2} EGP) added for User #{userId}.", "Bill Added", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ConfigureActionFieldsForMode();
                    LoadStaffData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to add bill:\n" + (ex.InnerException?.Message ?? ex.Message), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else if (idx == 3) // Delete Unpaid Bill
            {
                if (!int.TryParse(txtTargetId.Text.Trim(), out int billId) || billId <= 0)
                {
                    MessageBox.Show("Please select or enter a valid Bill ID.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);
                try
                {
                    var bill = db.Bills.FirstOrDefault(b => b.BillId == billId);
                    if (bill == null)
                    {
                        MessageBox.Show($"Bill #{billId} was not found.", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    db.Bills.Remove(bill);
                    db.SaveChanges();

                    MessageBox.Show($"Bill #{billId} removed.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ConfigureActionFieldsForMode();
                    LoadStaffData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to delete bill:\n" + (ex.InnerException?.Message ?? ex.Message), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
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
            SetTabActive(btnTabAccounts, activeTab == StaffTabMode.AccountsOverview);
            SetTabActive(btnTabTransactions, activeTab == StaffTabMode.RecentTransactions);
            SetTabActive(btnTabBills, activeTab == StaffTabMode.PendingBillsQueue);
        }

        private void SetTabActive(Button btn, bool active)
        {
            if (btn == null) return;
            btn.BackColor = active ? CyanAccent : Color.Transparent;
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

        private void LayoutStaffDashboard()
        {
            if (topBarPanel == null || sidebarPanel == null || contentPanel == null || dgvStaffGrid == null)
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

            contentPanel.SetBounds(leftWidth, topOffset, Math.Max(560, this.ClientSize.Width - leftWidth), bodyHeight);

            int marginX = 28;
            int gap = 16;
            int usableWidth = Math.Max(560, contentPanel.ClientSize.Width - (marginX * 2));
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
            int cardWidth = Math.Max(150, (usableWidth - (gap * (cardCount - 1))) / cardCount);
            int cardsTop = 88;
            int cardHeight = 92;

            cardTotalAccounts.SetBounds(marginX, cardsTop, cardWidth, cardHeight);
            cardTotalLiquidity.SetBounds(marginX + (cardWidth + gap), cardsTop, cardWidth, cardHeight);
            cardRecentTx.SetBounds(marginX + ((cardWidth + gap) * 2), cardsTop, cardWidth, cardHeight);
            cardOpenBills.SetBounds(marginX + ((cardWidth + gap) * 3), cardsTop, cardWidth, cardHeight);

            int actionTop = cardsTop + cardHeight + 14;
            if (actionStripPanel != null)
            {
                actionStripPanel.SetBounds(marginX, actionTop, usableWidth, 84);
                if (btnExecuteAction != null)
                {
                    btnExecuteAction.Location = new Point(Math.Max(786, usableWidth - btnExecuteAction.Width - 16), 14);
                }
            }

            int barTop = actionTop + 98;
            if (switcherBar != null)
            {
                switcherBar.Location = new Point(marginX, barTop);
            }

            int gridTop = barTop + 48;
            int gridHeight = Math.Max(180, contentPanel.ClientSize.Height - gridTop - 20);
            dgvStaffGrid.SetBounds(marginX, gridTop, usableWidth, gridHeight);

            contentPanel.ResumeLayout(true);
            this.ResumeLayout(true);
        }

        private void LoadStaffData()
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                var accounts = db.Accounts.AsNoTracking().ToList();
                var transactions = db.Transactions.AsNoTracking().OrderByDescending(t => t.TransactionsTime).ToList();
                var unpaidBills = db.Bills.AsNoTracking()
                    .Where(b => b.PaymentStatus == null || b.PaymentStatus.Trim().ToLower() != "paid")
                    .OrderBy(b => b.BillId)
                    .ToList();

                decimal totalLiquidity = accounts.Sum(a => Convert.ToDecimal(a.Balance));

                lblTotalAccountsVal.Text = accounts.Count.ToString();
                lblTotalLiquidityVal.Text = $"{totalLiquidity:N2} EGP";
                lblRecentTxVal.Text = transactions.Count.ToString();
                lblOpenBillsVal.Text = unpaidBills.Count.ToString();

                string query = txtSearch != null ? txtSearch.Text.Trim().ToLower() : string.Empty;

                if (activeTab == StaffTabMode.AccountsOverview)
                {
                    var rows = accounts
                        .Where(a => string.IsNullOrEmpty(query) ||
                                    a.AccountId.ToString().Contains(query) ||
                                    a.UserId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(a.AccountType) && a.AccountType.ToLower().Contains(query)))
                        .OrderBy(a => a.AccountId)
                        .Select(a => new
                        {
                            AccountID = a.AccountId,
                            UserID = a.UserId,
                            Type = string.IsNullOrWhiteSpace(a.AccountType) ? "Account" : a.AccountType,
                            Balance = $"{Convert.ToDecimal(a.Balance):N2} EGP"
                        })
                        .ToList();

                    dgvStaffGrid.DataSource = rows;
                }
                else if (activeTab == StaffTabMode.RecentTransactions)
                {
                    var rows = transactions
                        .Where(t => string.IsNullOrEmpty(query) ||
                                    t.TransactionsId.ToString().Contains(query) ||
                                    t.SourceAccountId.ToString().Contains(query) ||
                                    (!string.IsNullOrEmpty(t.TransactionsType) && t.TransactionsType.ToLower().Contains(query)))
                        .Take(200)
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

                    dgvStaffGrid.DataSource = null;
                    dgvStaffGrid.DataSource = rows;
                }
                else
                {
                    var rows = unpaidBills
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

                    dgvStaffGrid.DataSource = rows;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load staff operations data:\n" + ex.Message,
                    "System Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}