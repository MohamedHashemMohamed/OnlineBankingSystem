using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
// لو الـ DbContext والـ Entities في Namespace تاني، ضيفه هنا
// مثلاً: using OnlineBankingSystem.Models;

namespace OnlineBankingSystem
{
    public partial class CustomerDashboard : Form
    {
        // ألوان نظام التصميم (Fintech Institutional Palette)
        private readonly Color BgPrimary = Color.FromArgb(11, 18, 32);
        private readonly Color BgSidebar = Color.FromArgb(15, 25, 45);
        private readonly Color BgCard = Color.FromArgb(20, 32, 56);
        private readonly Color BgCardElevated = Color.FromArgb(26, 42, 72);
        private readonly Color AccentCyan = Color.FromArgb(56, 189, 248);
        private readonly Color AccentEmerald = Color.FromArgb(16, 185, 129);
        private readonly Color TextPrimary = Color.FromArgb(248, 250, 252);
        private readonly Color TextSecondary = Color.FromArgb(148, 163, 184);
        private readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);

        // عناصر التخطيط الرئيسية
        private Panel sidebarPanel;
        private Panel contentPanel;
        private Panel activeNavIndicator;

        // كروت الإحصائيات (3 كروت متجاوبة)
        private Panel balanceCard;
        private Panel accountCard;
        private Panel txCountCard;

        private Label lblWelcomeTitle;
        private Label lblWelcomeSub;
        private Label lblBalanceValue;
        private Label lblAccountNumber;
        private Label lblAccountStatus;
        private Label lblTxCountValue;
        private Label lblTxTitle;
        private Label lblTxSub;
        private Button btnRefresh;
        private DataGridView dgvTransactions;

        private Panel accountSelectorCard;
        private ComboBox cmbAccounts;
        private bool isSelectorHovered = false;
        private System.Collections.Generic.LinkedList<dynamic> userAccountList= new System.Collections.Generic.LinkedList<dynamic>();

        // أنيميشن الظهور والعدّاد الرقمي للرصيد
        private System.Windows.Forms.Timer fadeTimer;
        private System.Windows.Forms.Timer counterTimer;
        private decimal targetBalance = 0m;
        private decimal currentAnimatedBalance = 0m;

        public CustomerDashboard()
        {
            InitializeComponent();
            BuildExecutiveDashboard();
            SetupAnimations();
        }
        private Panel topBarPanel;

        private System.Windows.Forms.Timer slideTimer;
      
        private const int SidebarTargetWidth = 240;

        // أضف دول داخل BuildExecutiveDashboard() في CustomerDashboard.cs:
        private bool isSidebarOpen = false;
        private const int SidebarExpandedWidth = 235;

        private void BuildExecutiveDashboard()
        {
            this.Text = "Nexus Institutional Banking — Customer Portal";
            this.MinimumSize = new Size(1020, 660);
            this.Size = new Size(1240, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgPrimary;
            this.DoubleBuffered = true;
            this.Opacity = 0;

            this.Load += (s, e) =>
            {
                WindowStateManager.Restore(this, "CustomerDashboard");
                LayoutDashboard();
                LoadCustomerData();
                fadeTimer?.Start();
            };

            this.Resize += (s, e) => LayoutDashboard();

            this.FormClosing += (s, e) =>
            {
                WindowStateManager.Save(this, "CustomerDashboard");
            };

            // 1. الشريط العلوي
            topBarPanel = new Panel
            {
                Height = 76,
                Dock = DockStyle.Top,
                BackColor = BgSidebar
            };
            topBarPanel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawLine(p, 0, topBarPanel.Height - 1, topBarPanel.Width, topBarPanel.Height - 1);
            };
            this.Controls.Add(topBarPanel);

            // زرار اللوجو التفاعلي (فتح/قفل الـ Left Panel فورياً بدون تقطيع)
            Panel logoTrigger = new Panel
            {
                Location = new Point(20, 10),
                Size = new Size(255, 56),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            logoTrigger.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (LinearGradientBrush lgb = new LinearGradientBrush(
                    new Rectangle(4, 10, 36, 36), AccentCyan, AccentEmerald, 45f))
                {
                    e.Graphics.FillEllipse(lgb, 4, 10, 36, 36);
                }
                using (Font f = new Font("Segoe UI", 14, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    e.Graphics.DrawString("N", f, b, new RectangleF(4, 10, 36, 36), sf);
                }

                using (Font titleF = new Font("Segoe UI", 13.5f, FontStyle.Bold))
                using (SolidBrush titleB = new SolidBrush(TextPrimary))
                {
                    e.Graphics.DrawString("NEXUS BANK", titleF, titleB, 48, 6);
                }
                using (Font subF = new Font("Segoe UI", 8f, FontStyle.Bold))
                using (SolidBrush subB = new SolidBrush(isSidebarOpen ? AccentEmerald : AccentCyan))
                {
                    string statusText = isSidebarOpen ? " MENU OPENED " : "TRUSTED DIGITAL CORE • MENU";
                    e.Graphics.DrawString(statusText, subF, subB, 49, 30);
                }
            };
            logoTrigger.Click += (s, e) =>
            {
                isSidebarOpen = !isSidebarOpen;
                logoTrigger.Invalidate();
                LayoutDashboard();
            };
            topBarPanel.Controls.Add(logoTrigger);

            Button btnSignOutTop = new Button
            {
                Text = "Sign Out",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(248, 113, 113),
                BackColor = BgCard,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(105, 36),
                Cursor = Cursors.Hand
            };
            btnSignOutTop.FlatAppearance.BorderColor = Color.FromArgb(120, 248, 113, 113);
            btnSignOutTop.FlatAppearance.BorderSize = 1;
      

            btnSignOutTop.Click += (s, e) =>
            {
                SessionManager.ClearSession();
                LoginForm.CurrentUserID = 0;
                LoginForm.CurrentUserName = string.Empty;

                LoginForm login = new LoginForm();
                login.Show();
                this.Hide();
            };

            topBarPanel.Controls.Add(btnSignOutTop);

            topBarPanel.Resize += (s, e) =>
            {
                btnSignOutTop.Location = new Point(topBarPanel.ClientSize.Width - btnSignOutTop.Width - 28, 20);
            };
            btnSignOutTop.Location = new Point(topBarPanel.ClientSize.Width - btnSignOutTop.Width - 28, 20);

            // 2. الـ Left Panel (يظهر ويختفي بنظافة تامة دون تمدد متقطع)
            sidebarPanel = new Panel
            {
                Width = 0,
                Visible = false,
                BackColor = BgSidebar
            };
            sidebarPanel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(BorderSubtle, 1f))
                    e.Graphics.DrawLine(p, sidebarPanel.Width - 1, 0, sidebarPanel.Width - 1, sidebarPanel.Height);
            };
            this.Controls.Add(sidebarPanel);

            Color AccentGold = Color.FromArgb(245, 185, 66);
            Color AccentGoldSoft = Color.FromArgb(253, 224, 130);
            Color BgGoldHover = Color.FromArgb(35, 245, 185, 66);

            string[] navItems = { "Dashboard Overview", "Transfer Money", "Pay Bills", "Report", "Premium Dashboard",};
            int navY = 24;

            foreach (string item in navItems)
            {
                bool isActive = item == "Dashboard Overview";
                bool isPremiumTab = item == "Premium Dashboard";
                bool isReportTab = item == "Report";

                if (isPremiumTab)
                {
                    // خط فاصل أنيق فوق خانة Premium في أسفل القائمة
                    Panel divider = new Panel
                    {
                        Size = new Size(199, 1),
                        Location = new Point(18, navY - 8),
                        BackColor = Color.FromArgb(70, 245, 185, 66)
                    };
                    sidebarPanel.Controls.Add(divider);
                    navY += 8;
                }

                Button navBtn = new Button
                {
                    Text = isPremiumTab || isReportTab ? "    ★  " + item : "    " + item,
                    Font = new Font("Segoe UI", 10f, (isActive || isPremiumTab) ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = isPremiumTab ? AccentGold : (isActive ? TextPrimary : TextSecondary),
                    BackColor = isActive ? BgCardElevated : Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(199, 42),
                    Location = new Point(18, navY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand
                };
                navBtn.FlatAppearance.BorderSize = isPremiumTab ? 1 : 0;
                navBtn.FlatAppearance.BorderColor = isPremiumTab ? Color.FromArgb(110, 245, 185, 66) : BgSidebar;
                navBtn.FlatAppearance.MouseOverBackColor = isPremiumTab ? BgGoldHover : Color.FromArgb(30, 56, 189, 248);

                if (isPremiumTab)
                {
                    navBtn.MouseEnter += (s, e) => navBtn.ForeColor = AccentGoldSoft;
                    navBtn.MouseLeave += (s, e) => navBtn.ForeColor = AccentGold;
                }

                if (item == "Dashboard Overview")
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = !isSidebarOpen;
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        

                    };
                }
                else if (item == "Transfer Money")
                {
                    navBtn.Click += (s, e) =>
                    {


                        isSidebarOpen = !isSidebarOpen;
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        using (var transferForm = new TransferMoneyForm(LoginForm.CurrentUserID))
                        {
                            transferForm.ShowDialog(this);
                        }

                        LoadCustomerData();
                    };
                }
                else if (item == "Pay Bills")
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = !isSidebarOpen;
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        using (var payBillsForm = new PayBillsForm(LoginForm.CurrentUserID))
                        {
                            payBillsForm.ShowDialog(this);
                        }

                        LoadCustomerData();
                    };
                }
                else if (isPremiumTab)
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = !isSidebarOpen;
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();
                        btnUpgradePremium_Click(s, e);
                    };
                }
                else if (isReportTab)
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = !isSidebarOpen;
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();
                        btnUpgradePremium_Click(s, e);
                    };
                }
                else
                {
                    string moduleName = item;
                    navBtn.Click += (s, e) =>
                    {
                        MessageBox.Show($"{moduleName} screen will be connected in the next step.",
                            "Module Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    };
                }

                sidebarPanel.Controls.Add(navBtn);
                navY += 52;
            }

            // 3. منطقة المحتوى الرئيسية
            contentPanel = new Panel
            {
                BackColor = BgPrimary
            };
            this.Controls.Add(contentPanel);

         

            string userName = string.IsNullOrWhiteSpace(LoginForm.CurrentUserName)
                ? "Valued Client"
                : LoginForm.CurrentUserName;

            lblWelcomeTitle = new Label
            {
                Text = $"Welcome back, {userName}",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(28, 20),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblWelcomeTitle);

            lblWelcomeSub = new Label
            {
                Text = "Real-time portfolio overview, account standing, and verified transaction ledger",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = TextSecondary,
                Location = new Point(30, 56),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblWelcomeSub);

            btnRefresh = new Button
            {
                Text = "↻  Refresh Data",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentCyan,
                BackColor = BgCard,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(135, 36),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = AccentCyan;
            btnRefresh.FlatAppearance.BorderSize = 1;
            btnRefresh.Click += (s, e) => LoadCustomerData();
            accountSelectorCard = CreateStyledAccountSelector();
            contentPanel.Controls.Add(accountSelectorCard);    
            contentPanel.Controls.Add(btnRefresh);

            balanceCard = CreateMetricCard(AccentEmerald, "AVAILABLE BALANCE", out lblBalanceValue, "0.00 EGP",
                out lblAccountStatus, "Active & Verified");
            lblBalanceValue.ForeColor = AccentEmerald;
            contentPanel.Controls.Add(balanceCard);

            accountCard = CreateMetricCard(AccentCyan, "PRIMARY ACCOUNT NUMBER", out lblAccountNumber, "Loading...",
                out _, "Standard Current Account");
            lblAccountNumber.ForeColor = AccentCyan;
            contentPanel.Controls.Add(accountCard);

            txCountCard = CreateMetricCard(Color.FromArgb(168, 85, 247), "COMPLETED TRANSACTIONS", out lblTxCountValue, "0",
                out _, "Recorded in Ledger");
            lblTxCountValue.ForeColor = TextPrimary;
            contentPanel.Controls.Add(txCountCard);

            lblTxTitle = new Label
            {
                Text = "Transaction History",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true
            };
            contentPanel.Controls.Add(lblTxTitle);

            lblTxSub = new Label
            {
                Text = "Latest financial movements linked to your primary account",
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextSecondary,
                AutoSize = true
            };
            contentPanel.Controls.Add(lblTxSub);

            dgvTransactions = new DataGridView
            {
                BackgroundColor = BgCard,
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

            dgvTransactions.ColumnHeadersDefaultCellStyle.BackColor = BgCardElevated;
            dgvTransactions.ColumnHeadersDefaultCellStyle.ForeColor = AccentCyan;
            dgvTransactions.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            dgvTransactions.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            dgvTransactions.ColumnHeadersHeight = 42;

            dgvTransactions.DefaultCellStyle.BackColor = BgCard;
            dgvTransactions.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 38, 66)
            };
            dgvTransactions.DefaultCellStyle.ForeColor = TextPrimary;
            dgvTransactions.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 64, 110);
            dgvTransactions.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvTransactions.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
            dgvTransactions.DefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            dgvTransactions.RowTemplate.Height = 36;

            contentPanel.Controls.Add(dgvTransactions);

            dgvTransactions.CellFormatting += DgvTransactions_CellFormatting;
            contentPanel.Controls.Add(dgvTransactions);

            LayoutDashboard();
        }
        private void PopulateTransactionsLedger(OnlineBankingDbContext db, int userId)
        {
            // 1) كل حسابات العميل الحالي (Current / Saving / إلخ)
            var myAccountIds = db.Accounts
                .Where(a => a.UserId == userId)
                .Select(a => a.AccountId)
                .ToList();

            if (myAccountIds.Count == 0)
            {
                dgvTransactions.DataSource = null;
                if (lblTxCountValue != null)
                    lblTxCountValue.Text = "0";
                return;
            }

            // 2) هات كل الحركات الصادرة أو الواردة على أي حساب يخص العميل
            var rawTransactions = db.Transactions
                .Where(t => myAccountIds.Contains(t.SourceAccountId) ||
                            (t.DestinationAccountId.HasValue && myAccountIds.Contains(t.DestinationAccountId.Value)))
                .OrderByDescending(t => t.TransactionsTime)
                .ToList();

            if (lblTxCountValue != null)
                lblTxCountValue.Text = rawTransactions.Count.ToString();

            // 3) تشكيل الأعمدة مع الاتجاه والحركة والمبلغ بإشارة (+ / -)
            var rows = rawTransactions.Select(t =>
            {
                bool isSourceMine = myAccountIds.Contains(t.SourceAccountId);
                bool isDestMine = t.DestinationAccountId.HasValue && myAccountIds.Contains(t.DestinationAccountId.Value);

                string movement;
                string signedAmount;

                if (isDestMine && !isSourceMine)
                {
                    movement = "▲ IN  | Incoming";
                    signedAmount = $"+{t.Amount:N2} EGP";
                }
                else if (isSourceMine && !isDestMine)
                {
                    movement = "▼ OUT | Outgoing";
                    signedAmount = $"-{t.Amount:N2} EGP";
                }
                else
                {
                    movement = "⇄ OWN | Internal";
                    signedAmount = $"{t.Amount:N2} EGP";
                }

                string toDisplay = t.DestinationAccountId.HasValue
                    ? $"#{t.DestinationAccountId.Value}"
                    : "—";

                return new
                {
                    ID = t.TransactionsId,
                    Movement = movement,
                    From = $"#{t.SourceAccountId}",
                    To = toDisplay,
                    Amount = signedAmount,
                    Details = t.TransactionsType,
                    Date = t.TransactionsTime.HasValue
                                ? t.TransactionsTime.Value.ToString("dd/MM/yyyy hh:mm tt")
                                : "—"
                };
            }).ToList();

            dgvTransactions.DataSource = rows;
        }



        private void DgvTransactions_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value == null) return;

            var row = dgvTransactions.Rows[e.RowIndex];
            string cellText = e.Value.ToString();

            bool isIncoming = cellText.StartsWith("+") || cellText.Contains("IN") || cellText.Contains("Incoming");
            bool isOutgoing = cellText.StartsWith("-") || cellText.Contains("OUT") || cellText.Contains("Outgoing");

            // تلوين خلفي هادي للصف بالكامل حسب اتجاه الحركة
            if (isIncoming)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(15, 43, 37); // أخضر غامق للوارد
            }
            else if (isOutgoing)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(45, 20, 30); // أحمر غامق للصادر
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(22, 36, 62); // أزرق داكن للتحويلات الداخلية
            }

            // تلوين النص حسب نوع الخلية أو المبلغ
            if (cellText.StartsWith("+") || cellText.Contains("IN"))
            {
                e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                e.CellStyle.ForeColor = AccentEmerald; // أخضر واضح للوارد
            }
            else if (cellText.StartsWith("-") || cellText.Contains("OUT"))
            {
                e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                e.CellStyle.ForeColor = Color.FromArgb(251, 113, 133); // أحمر واضح للصادر
            }
        }


        private void HandlePremiumNavigation()
        {
            using (var db = new OnlineBankingDbContext())
            {
                var user = db.Users.FirstOrDefault(u => u.UserId == LoginForm.CurrentUserID);
                if (user == null) return;

                bool isAlreadyPremium = Convert.ToBoolean(user.IsPremium)
                                        && user.PremiumExpiryDate.HasValue
                                        && user.PremiumExpiryDate.Value > DateTime.Now;

                if (!isAlreadyPremium)
                {
                    var confirm = MessageBox.Show(
                        "Upgrade to Nexus Premium (30-Day Institutional Analytics Pass)?\n\n" +
                        "• Interactive Cash Flow, Donut & Trend Charts\n" +
                        "• Direct VIP Login Access\n" +
                        "• Valid for 30 days from activation",
                        "Nexus Premium Upgrade",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (confirm != DialogResult.Yes) return;

                    user.IsPremium = true; // أو 1 حسب نوع العمود في الموديل
                    user.PremiumExpiryDate = DateTime.Now.AddDays(30);
                    db.SaveChanges();
                }

                SessionManager.SaveSession(LoginForm.CurrentUserID, LoginForm.CurrentUserName, true, user.PremiumExpiryDate);
            }

            NavigateToPremiumWithAnimation();
        }


        private bool isTransitioningToPremium = false;

        private void NavigateToPremiumWithAnimation()
        {
            if (isTransitioningToPremium) return;
            isTransitioningToPremium = true;

            // طبقة انتقال أنيقة تغطي الفورم الحالي بنعومة أثناء التلاشي
            Panel transitionBanner = new Panel
            {
                Size = new Size(340, 82),
                Location = new Point(
                    Math.Max(20, (this.ClientSize.Width - 340) / 2),
                    Math.Max(20, (this.ClientSize.Height - 82) / 2)
                ),
                BackColor = Color.FromArgb(18, 30, 54)
            };

            transitionBanner.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                using (LinearGradientBrush topGrad = new LinearGradientBrush(
                    new Rectangle(0, 0, transitionBanner.Width, 3),
                    Color.FromArgb(56, 189, 248),
                    Color.FromArgb(16, 185, 129),
                    0f))
                {
                    g.FillRectangle(topGrad, 0, 0, transitionBanner.Width, 3);
                }

                using (Pen borderPen = new Pen(Color.FromArgb(16, 185, 129), 1.2f))
                {
                    g.DrawRectangle(borderPen, 0, 0, transitionBanner.Width - 1, transitionBanner.Height - 1);
                }

                using (Font titleF = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (SolidBrush titleB = new SolidBrush(Color.FromArgb(241, 245, 249)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString("★  ENTERING NEXUS PREMIUM", titleF, titleB, transitionBanner.Width / 2f, 20, sf);
                }

                using (Font subF = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                using (SolidBrush subB = new SolidBrush(Color.FromArgb(148, 163, 184)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString("Loading analytics workspace...", subF, subB, transitionBanner.Width / 2f, 47, sf);
                }
            };

            this.Controls.Add(transitionBanner);
            transitionBanner.BringToFront();

            System.Windows.Forms.Timer fadeOutTimer = new System.Windows.Forms.Timer { Interval = 15 };
            fadeOutTimer.Tick += (s, e) =>
            {
                if (this.Opacity > 0.12)
                {
                    this.Opacity = Math.Max(0.0, this.Opacity - 0.14);
                }
                else
                {
                    fadeOutTimer.Stop();
                    fadeOutTimer.Dispose();

                    PremiumDashboardForm premForm = new PremiumDashboardForm
                    {
                        StartPosition = FormStartPosition.Manual,
                        Location = this.Location,
                        Size = this.Size,
                        WindowState = this.WindowState,
                        Opacity = 0
                    };

                    premForm.Shown += (ps, pe) =>
                    {
                        System.Windows.Forms.Timer fadeInTimer = new System.Windows.Forms.Timer { Interval = 15 };
                        fadeInTimer.Tick += (fs, fe) =>
                        {
                            if (premForm.Opacity < 1.0)
                            {
                                premForm.Opacity = Math.Min(1.0, premForm.Opacity + 0.12);
                            }
                            else
                            {
                                fadeInTimer.Stop();
                                fadeInTimer.Dispose();
                            }
                        };
                        fadeInTimer.Start();
                    };

                    premForm.Show();
                    this.Hide();
                    this.Opacity = 1.0;
                    this.Controls.Remove(transitionBanner);
                    transitionBanner.Dispose();
                    isTransitioningToPremium = false;
                }
            };

            fadeOutTimer.Start();
        }


        private void LayoutDashboard()
        {


            if (contentPanel == null || sidebarPanel == null || topBarPanel == null ||
                balanceCard == null || accountCard == null || txCountCard == null || dgvTransactions == null)
                return;

            this.SuspendLayout();
            contentPanel.SuspendLayout();

            int topOffset = topBarPanel.Height;
            int bodyHeight = Math.Max(400, this.ClientSize.Height - topOffset);
            int leftWidth = isSidebarOpen ? SidebarExpandedWidth : 0;

            sidebarPanel.Visible = isSidebarOpen;
            if (isSidebarOpen)
            {
                sidebarPanel.SetBounds(0, topOffset, leftWidth, bodyHeight);
            }

            contentPanel.SetBounds(leftWidth, topOffset, Math.Max(500, this.ClientSize.Width - leftWidth), bodyHeight);

            int marginX = 28;
            int gap = 18;
            int usableWidth = Math.Max(550, contentPanel.ClientSize.Width - (marginX * 2));
            int headerRightX = marginX + usableWidth;

            if (btnRefresh != null)
            {
                btnRefresh.Location = new Point(headerRightX - btnRefresh.Width, 24);
            }

            if (accountSelectorCard != null && btnRefresh != null)
            {
                accountSelectorCard.Location = new Point(btnRefresh.Left - accountSelectorCard.Width - 12, 22);
            }

            int cardWidth = Math.Max(190, (usableWidth - (gap * 2)) / 3);
            int cardsTop = 94;

            balanceCard.SetBounds(marginX, cardsTop, cardWidth, 132);
            accountCard.SetBounds(marginX + cardWidth + gap, cardsTop, cardWidth, 132);
            txCountCard.SetBounds(marginX + ((cardWidth + gap) * 2), cardsTop, cardWidth, 132);

            int txHeaderTop = cardsTop + 132 + 22;
            if (lblTxTitle != null) lblTxTitle.Location = new Point(marginX, txHeaderTop);
            if (lblTxSub != null) lblTxSub.Location = new Point(marginX + 2, txHeaderTop + 28);

            int gridTop = txHeaderTop + 54;
            int gridHeight = Math.Max(170, contentPanel.ClientSize.Height - gridTop - 22);
            dgvTransactions.SetBounds(marginX, gridTop, usableWidth, gridHeight);

            contentPanel.ResumeLayout(true);
            this.ResumeLayout(true);
        }
        private Panel CreateMetricCard(Color accentColor, string topTitle, out Label mainValueLabel,
            string initialValue, out Label bottomCaptionLabel, string bottomCaption)
        {
            Panel card = new Panel
            {
                Height = 132,
                BackColor = BgCard
            };

            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen borderPen = new Pen(Color.FromArgb(90, accentColor), 1.2f))
                    e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);

                // شريط علوي رفيع بلون مميز لكل كارت
                using (SolidBrush topAccent = new SolidBrush(accentColor))
                    e.Graphics.FillRectangle(topAccent, 0, 0, card.Width, 3);
            };

            Label lblTop = new Label
            {
                Text = topTitle,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextSecondary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            card.Controls.Add(lblTop);

            mainValueLabel = new Label
            {
                Text = initialValue,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(18, 42),
                AutoSize = true
            };
            card.Controls.Add(mainValueLabel);

            bottomCaptionLabel = new Label
            {
                Text = bottomCaption,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TextSecondary,
                Location = new Point(18, 96),
                AutoSize = true
            };
            card.Controls.Add(bottomCaptionLabel);

            return card;
        }

        private void SetupAnimations()
        {
            // أنيميشن ظهور الشاشة تدريجياً
            fadeTimer = new System.Windows.Forms.Timer { Interval = 16 };
            fadeTimer.Tick += (s, e) =>
            {
                if (this.Opacity < 1.0)
                {
                    this.Opacity = Math.Min(1.0, this.Opacity + 0.06);
                }
                else
                {
                    fadeTimer.Stop();
                }
            };

            // أنيميشن تصاعد الرصيد رقمياً بسلاسة
            counterTimer = new System.Windows.Forms.Timer { Interval = 20 };
            counterTimer.Tick += (s, e) =>
            {
                decimal diff = targetBalance - currentAnimatedBalance;
                if (Math.Abs(diff) < 0.5m)
                {
                    currentAnimatedBalance = targetBalance;
                    lblBalanceValue.Text = $"{currentAnimatedBalance:N2} EGP";
                    counterTimer.Stop();
                }
                else
                {
                    currentAnimatedBalance += diff * 0.18m;
                    lblBalanceValue.Text = $"{currentAnimatedBalance:N2} EGP";
                }
            };
        }

        private System.Collections.Generic.List<Account> userAccounts = new System.Collections.Generic.List<Account>();

     

        private Panel CreateStyledAccountSelector()
        {
            Panel card = new Panel
            {
                Size = new Size(260, 40),
                BackColor = BgCard,
                Cursor = Cursors.Hand
            };

            // ComboBox مخفي عملياً داخل الكارت لإدارة العناصر والقائمة المنسدلة بسهولة
            cmbAccounts = new ComboBox
            {
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                BackColor = BgCardElevated,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 8),
                Width = 200,
                Visible = false
            };

            cmbAccounts.SelectedIndexChanged += (s, e) =>
            {
                card.Invalidate();
                DisplaySelectedAccount();
            };

            cmbAccounts.DropDownClosed += (s, e) =>
            {
                isSelectorHovered = false;
                card.Invalidate();
            };

            card.Controls.Add(cmbAccounts);

            card.MouseEnter += (s, e) =>
            {
                isSelectorHovered = true;
                card.Invalidate();
            };

            card.MouseLeave += (s, e) =>
            {
                // نسيب حالة التمييز شغالة لو القائمة مفتوحة حالياً
                if (!cmbAccounts.DroppedDown)
                {
                    isSelectorHovered = false;
                    card.Invalidate();
                }
            };

            card.Click += (s, e) =>
            {
                if (cmbAccounts.Items.Count > 0)
                {
                    cmbAccounts.DroppedDown = true;
                    card.Invalidate();
                }
            };

            card.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                bool isOpen = cmbAccounts.DroppedDown;

                Color fillStart = isOpen ? BgCardElevated : (isSelectorHovered ? Color.FromArgb(24, 39, 68) : BgCard);
                Color fillEnd = isOpen ? Color.FromArgb(32, 52, 88) : BgCardElevated;
                Color borderCol = isOpen ? AccentEmerald : (isSelectorHovered ? AccentCyan : BorderSubtle);
                Color topBarCol = isOpen ? AccentEmerald : AccentCyan;

                // 1. تعبئة خلفية الصندوق بتدرج لوني ناعم
                Rectangle rect = new Rectangle(0, 0, card.Width, card.Height);
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, fillStart, fillEnd, 0f))
                {
                    g.FillRectangle(bgBrush, rect);
                }

                // 2. شريط علوي رفيع يعطي طابع Fintech
                using (SolidBrush topBrush = new SolidBrush(topBarCol))
                {
                    g.FillRectangle(topBrush, 0, 0, card.Width, 2);
                }

                // 3. إطار خارجي نظيف
                using (Pen borderPen = new Pen(borderCol, isOpen ? 1.5f : 1f))
                {
                    g.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                }

                // 4. نقطة حالة الحساب على الشمال
                int dotSize = 8;
                int dotX = 14;
                int dotY = (card.Height - dotSize) / 2;
                using (SolidBrush dotBrush = new SolidBrush(isOpen ? AccentCyan : AccentEmerald))
                {
                    g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
                }

                // 5. نص الحساب المختار (جاري / توفير + رقم الحساب)
                string selectedLabel = cmbAccounts.SelectedItem != null
                    ? cmbAccounts.SelectedItem.ToString()
                    : "Select Account";

                Rectangle textBounds = new Rectangle(30, 1, card.Width - 58, card.Height - 2);
                StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                };

                using (Font labelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (SolidBrush labelBrush = new SolidBrush(TextPrimary))
                {
                    g.DrawString(selectedLabel, labelFont, labelBrush, textBounds, sf);
                }

                // 6. سهم مخصص أنيق على اليمين
                int cx = card.Width - 18;
                int cy = card.Height / 2;
                Color arrowColor = isOpen ? AccentEmerald : (isSelectorHovered ? AccentCyan : TextSecondary);

                using (Pen arrowPen = new Pen(arrowColor, 2f))
                {
                    arrowPen.StartCap = LineCap.Round;
                    arrowPen.EndCap = LineCap.Round;

                    if (isOpen)
                    {
                        // سهم لأعلى ▼ -> ▲
                        g.DrawLine(arrowPen, cx - 4, cy + 2, cx, cy - 2);
                        g.DrawLine(arrowPen, cx, cy - 2, cx + 4, cy + 2);
                    }
                    else
                    {
                        // سهم لأسفل
                        g.DrawLine(arrowPen, cx - 4, cy - 2, cx, cy + 2);
                        g.DrawLine(arrowPen, cx, cy + 2, cx + 4, cy - 2);
                    }
                }
            };

            return card;
        }



        private void LoadCustomerData()
        {
            try
            {
                using (var db = new OnlineBankingDbContext())
                {
                    int userId = LoginForm.CurrentUserID;

                    // جلب كل حسابات العميل (جاري، توفير، إلخ)
                    userAccounts = db.Accounts
                        .Where(a => a.UserId == userId)
                        .ToList();

                    cmbAccounts.Items.Clear();


                    // ... كود تحميل بيانات العميل والحساب المختار وتحديث الرصيد ...
                    PopulateTransactionsLedger(db, LoginForm.CurrentUserID);


                    // في LoadCustomerData():
                    if (userAccounts.Count > 0)
                    {
                      

                        foreach (var acc in userAccounts)
                        {
                            string accType = acc.AccountType ?? "Account";
                            cmbAccounts.Items.Add($"{accType} • {acc.AccountNumber}");
                        }

                        accountSelectorCard.Visible = true;
                        cmbAccounts.SelectedIndex = 0;
                        accountSelectorCard.Invalidate();


                    }
                    else
                    {
                        accountSelectorCard.Visible = false;
                    }

                 
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load customer accounts via ORM:\n" + ex.Message,
                    "System Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DisplaySelectedAccount()
        {
            if (cmbAccounts == null || cmbAccounts.SelectedIndex < 0 || cmbAccounts.SelectedIndex >= userAccounts.Count)
                return;

            var selectedAcc = userAccounts[cmbAccounts.SelectedIndex];

            try
            {
                using (var db = new OnlineBankingDbContext())
                {
                    targetBalance = Convert.ToDecimal(selectedAcc.Balance);
                    currentAnimatedBalance = 0m;
                    counterTimer?.Start();

                    lblAccountNumber.Text = $"{selectedAcc.AccountNumber}";
                    string accType = selectedAcc.AccountType ?? "Bank Account";
                    lblAccountStatus.Text = $"{accType} • Active & Verified";

                    var transactions = db.Transactions
                        .Where(t => t.SourceAccountId == selectedAcc.AccountId)
                        .OrderByDescending(t => t.TransactionsTime)
                        .Select(t => new
                        {
                            ID = t.TransactionsId,
                            Type = t.TransactionsType,
                            Amount = t.Amount,
                            Date = t.TransactionsTime
                        })
                        .ToList();

                    lblTxCountValue.Text = transactions.Count.ToString();
                    dgvTransactions.DataSource = null;
                    dgvTransactions.DataSource = transactions;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load account transactions:\n" + ex.Message,
                    "System Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnUpgradePremium_Click(object sender, EventArgs e)
        {
            using (var upgradeForm = new UpgradePremiumForm())
            {
                if (upgradeForm.ShowDialog(this) == DialogResult.OK)
                {
                    int daysToAdd = upgradeForm.SelectedDays;
                    decimal subscriptionFee = upgradeForm.SelectedPrice;
                    string planName = upgradeForm.SelectedPlanName;

                    using (var db = new OnlineBankingDbContext())
                    using (var dbTx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            var user = db.Users.FirstOrDefault(u => u.UserId == LoginForm.CurrentUserID);
                            if (user == null)
                            {
                                MessageBox.Show("User not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }

                            // جلب حساب العميل الرئيسي (عدّل اسم الخاصية/الجدول حسب الموديل عندك)
                            var account = db.Accounts.FirstOrDefault(a => a.UserId == user.UserId);
                            if (account == null)
                            {
                                MessageBox.Show("No bank account found for this user.", "Account Missing",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }

                            if (account.Balance < subscriptionFee)
                            {
                                MessageBox.Show(
                                    $"Insufficient balance! Required: {subscriptionFee:N2} EGP, Available: {account.Balance:N2} EGP.",
                                    "Balance Too Low", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }

                            // 1) خصم مبلغ الاشتراك حسب الباقة المختارة
                            account.Balance -= subscriptionFee;

                            // 2) حساب تاريخ الانتهاء الجديد (لو لسه ساري نمدد من تاريخ الانتهاء الحالي، وإلا من الآن)
                            DateTime baseDate = (user.IsPremium && user.PremiumExpiryDate.HasValue && user.PremiumExpiryDate.Value > DateTime.Now)
                                ? user.PremiumExpiryDate.Value
                                : DateTime.Now;

                            DateTime newExpiry = baseDate.AddDays(daysToAdd);
                            user.IsPremium = true;
                            user.PremiumExpiryDate = newExpiry;

                            // 3) تسجيل عملية الخصم في جدول Transactions
                            int nextTransId = (db.Transactions.Any()
                                     ? db.Transactions.Max(t => t.TransactionsId)
                                     : 0) + 1;

                            var txRecord = new Transaction
                            {
                                TransactionsId = nextTransId,
                                SourceAccountId = account.AccountId,
                                DestinationAccountId = account.AccountId,
                                Amount = subscriptionFee,
                                TransactionsType = $"Subscription ({planName})",
                                TransactionsTime = DateTime.Now
                            };
                            db.Transactions.Add(txRecord);

                            db.SaveChanges();
                            dbTx.Commit();

                            SessionManager.SaveSession(user.UserId, user.FullName, true, user.PremiumExpiryDate);

                            MessageBox.Show(
                                $"{planName} activated! {subscriptionFee:N2} EGP deducted.\nValid until: {newExpiry:yyyy-MM-dd}",
                                "Subscription Active", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            var premDash = new PremiumDashboardForm();
                            premDash.FormClosed += (s, args) => Application.Exit();
                            premDash.Show();
                            this.Hide();
                        }
                        catch (Exception ex)
                        {
                            dbTx.Rollback();

                            string fullMessage = ex.Message;
                            Exception inner = ex.InnerException;
                            while (inner != null)
                            {
                                fullMessage += "\n--- Inner ---\n" + inner.Message;
                                inner = inner.InnerException;
                            }

                            MessageBox.Show(fullMessage, "EF Core Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }




    }
}