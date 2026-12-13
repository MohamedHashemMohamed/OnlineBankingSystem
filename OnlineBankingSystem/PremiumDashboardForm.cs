using Google.Protobuf.Collections;
using Microsoft.EntityFrameworkCore;
using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class PremiumDashboardForm : Form
    {
        // لوحة الألوان (Dark Navy / Emerald / Cyan / Gold)
        private static readonly Color BgPrimary = Color.FromArgb(10, 18, 34);
        private static readonly Color BgSidebar = Color.FromArgb(14, 24, 45);
        private static readonly Color BgCard = Color.FromArgb(18, 30, 54);
        private static readonly Color BgCardElevated = Color.FromArgb(24, 39, 68);
        private static readonly Color BorderSubtle = Color.FromArgb(38, 58, 94);

        private static readonly Color AccentCyan = Color.FromArgb(56, 189, 248);
        private static readonly Color AccentEmerald = Color.FromArgb(16, 185, 129);
        private static readonly Color AccentAmber = Color.FromArgb(251, 191, 36);
        private static readonly Color AccentCoral = Color.FromArgb(248, 113, 113);

        private static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        private static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);

        private enum AnalyticsViewMode
        {
            TableLedger,
            IncomeVsExpenseBar,
            TransactionDistributionDonut,
            ActivityTrendLine
        }

        private sealed class TransactionRecordVM
        {
            public int ID { get; init; }
            public string Type { get; init; } = string.Empty;
            public string Category { get; init; } = "Other";
            public decimal Amount { get; init; }
            public DateTime Date { get; init; }
        }

        private sealed class CategorySummaryVM
        {
            public string Category { get; init; } = "Other";
            public decimal Total { get; init; }
            public int Count { get; init; }
            public double Percentage { get; init; }
            public Rectangle HitBounds { get; set; }
            public float StartAngle { get; set; }
            public float SweepAngle { get; set; }
        }

        private sealed class DailyPointVM
        {
            public DateTime Day { get; init; }
            public decimal Total { get; init; }
            public int Count { get; init; }
            public string TopCategory { get; init; } = "Transfer";
            public PointF ScreenPoint { get; set; }
        }

        private static readonly string SessionFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NexusBank",
        "session.dat");

        // عناصر التخطيط
        private Panel? topBarPanel;
        private Panel? sidebarPanel;
        private Panel? contentPanel;

        private bool isSidebarOpen = false;
        private const int SidebarExpandedWidth = 235;

        private Label? lblWelcomeTitle;
        private Label? lblWelcomeSub;
        private Label? lblPremiumBadge;
        private Button? btnRefresh;
        private Button? btnClearChartFilter;

        private Panel? accountSelectorCard;
        private ComboBox? cmbAccounts;
        private bool isSelectorHovered = false;
        // تعريف القوائم (Fields)
        private List<Account> userAccounts = new List<Account>();
       

        private Panel? balanceCard;
        private Label? lblBalanceValue;
        private Label? lblAccountStatus;

        private Panel? accountCard;
        private Label? lblAccountNumber;
        private Label? lblAccountSub;

        private Panel? txCountCard;
        private Label? lblTxCountValue;

        private Label? lblTxTitle;
        private Label? lblTxSub;

        private AnalyticsViewMode currentViewMode = AnalyticsViewMode.TableLedger;
        private Panel? viewSwitcherBar;
        private Panel? chartCanvasPanel;
        private DataGridView? dgvTransactions;

        // بيانات مخزنة ومحسوبة مرة واحدة لتجنب أي O(n^2) أو إعادة حساب أثناء الرسم
        private List<TransactionRecordVM> currentTransactions = new List<TransactionRecordVM>();
        private List<CategorySummaryVM> cachedCategorySummaries = new List<CategorySummaryVM>();
        private List<DailyPointVM> cachedDailyPoints = new List<DailyPointVM>();
        private string? selectedCategoryFilter = null;

        // حالة التفاعل الخفيفة داخل المخطط
        private int hoveredIndex = -1;
        private string liveInspectorText = "Hover over bars, slices, or timeline points for exact figures • Click to filter";
        private Rectangle donutAreaRect = Rectangle.Empty;

        // مؤقت وحراس الأداء والتحميل
        private System.Windows.Forms.Timer? counterTimer;
        private CancellationTokenSource? _loadCts;
        private bool _suppressAccountSelectionChanged = false;
        private decimal targetBalance = 0m;
        private decimal currentAnimatedBalance = 0m;
        private int loadVersion = 0;

        public PremiumDashboardForm()
        {
            InitializeComponent();
            InitializeCounterTimer();
            BuildExecutiveDashboard();
        }

        private void InitializeCounterTimer()
        {
            counterTimer = new System.Windows.Forms.Timer { Interval = 16 };
            counterTimer.Tick += (s, e) =>
            {
                if (lblBalanceValue == null || this.IsDisposed)
                {
                    counterTimer?.Stop();
                    return;
                }

                decimal diff = targetBalance - currentAnimatedBalance;
                if (Math.Abs(diff) <= 1.00m)
                {
                    currentAnimatedBalance = targetBalance;
                    lblBalanceValue.Text = $"{currentAnimatedBalance:N2} EGP";
                    counterTimer?.Stop();
                }
                else
                {
                    currentAnimatedBalance += diff * 0.35m;
                    lblBalanceValue.Text = $"{currentAnimatedBalance:N2} EGP";
                }
            };
        }

        private static void EnableDoubleBuffering(Control? ctrl)
        {
            if (ctrl == null) return;
            try
            {
                PropertyInfo? prop = typeof(Control).GetProperty(
                "DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic);
                prop?.SetValue(ctrl, true, null);
            }
            catch { }
        }

        private static string NormalizeTxCategory(string? rawType)
        {
            string text = (rawType ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(text))
                return "Other";

            string lower = text.ToLowerInvariant();

            if (lower.Contains("deposit"))
                return "Deposit";
            if (lower.Contains("withdraw"))
                return "Withdraw";
            if (lower.Contains("bill"))
                return "Bill Payment";
            if (lower.StartsWith("official"))
                return "Official";
            if (lower.StartsWith("merchant"))
                return "Merchant";
            if (lower.StartsWith("transfer"))
                return "Transfer";

            int colonIdx = text.IndexOf(':');
            if (colonIdx > 0)
                return text[..colonIdx].Trim();

            int spaceIdx = text.IndexOf(' ');
            return spaceIdx > 0 ? text[..spaceIdx].Trim() : text;
        }

        private void BuildExecutiveDashboard()
        {
            this.SuspendLayout();

            this.Text = "Nexus Institutional Banking — Customer Portal";
            this.MinimumSize = new Size(1020, 660);
            this.Size = new Size(1240, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgPrimary;
            this.DoubleBuffered = true;
            this.Opacity = 1.0;

            this.Load += async (s, e) =>
            {
                WindowStateManager.Restore(this, "CustomerDashboard");
                this.Opacity = 1.0;
                LayoutDashboard();
                await LoadCustomerDataAsync();
            };

            this.Shown += (s, e) =>
            {
                this.Opacity = 1.0;
                this.Refresh();
            };

            this.Resize += (s, e) => LayoutDashboard();

            this.FormClosing += (s, e) =>
            {
                counterTimer?.Stop();
                _loadCts?.Cancel();
                _loadCts?.Dispose();
                WindowStateManager.Save(this, "CustomerDashboard");
            };

            // 1. الشريط العلوي
            topBarPanel = new Panel
            {
                Height = 76,
                Dock = DockStyle.Top,
                BackColor = BgSidebar
            };

            lblPremiumBadge = new Label
            {
                Text = "★ PREMIUM ACTIVE",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentAmber,
                AutoSize = true,
                Location = new Point(305, 28)
            };
            topBarPanel.Controls.Add(lblPremiumBadge);

            topBarPanel.Paint += (s, e) =>
            {
                if (topBarPanel == null) return;
                using var p = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(p, 0, topBarPanel.Height - 1, topBarPanel.Width, topBarPanel.Height - 1);
            };
            this.Controls.Add(topBarPanel);

            var logoTrigger = new Panel
            {
                Location = new Point(20, 10),
                Size = new Size(275, 56),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            logoTrigger.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                using var lgb = new LinearGradientBrush(
                new Rectangle(4, 10, 36, 36), AccentCyan, AccentEmerald, 45f);
                g.FillEllipse(lgb, 4, 10, 36, 36);

                using var f = new Font("Segoe UI", 14, FontStyle.Bold);
                using var b = new SolidBrush(Color.White);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("N", f, b, new RectangleF(4, 10, 36, 36), sf);

                using var titleF = new Font("Segoe UI", 13.5f, FontStyle.Bold);
                using var titleB = new SolidBrush(TextPrimary);
                g.DrawString("NEXUS BANK", titleF, titleB, 48, 6);

                using var subF = new Font("Segoe UI", 8f, FontStyle.Bold);
                using var subB = new SolidBrush(isSidebarOpen ? AccentEmerald : AccentCyan);
                string statusText = isSidebarOpen
                ? "MENU OPENED"
                : "TRUSTED DIGITAL CORE •MENU";
                g.DrawString(statusText, subF, subB, 49, 31);
            };
            logoTrigger.Click += (s, e) =>
            {
                isSidebarOpen = !isSidebarOpen;
                logoTrigger.Invalidate();
                LayoutDashboard();
            };
            topBarPanel.Controls.Add(logoTrigger);

            var btnSignOutTop = new Button
            {
                Text = "Sign Out",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentCoral,
                BackColor = BgCard,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(105, 36),
                Cursor = Cursors.Hand
            };
            btnSignOutTop.FlatAppearance.BorderColor = Color.FromArgb(120, 248, 113, 113);
            btnSignOutTop.FlatAppearance.BorderSize = 1;

            btnSignOutTop.Click += (s, e) =>
            {
                ClearSession();
                LoginForm.CurrentUserID = 0;
                LoginForm.CurrentUserName = string.Empty;

                var login = Application.OpenForms.OfType<LoginForm>().FirstOrDefault() ?? new LoginForm();
                login.StartPosition = FormStartPosition.CenterScreen;
                login.Show();
                login.BringToFront();
                this.Close();
            };

            topBarPanel.Controls.Add(btnSignOutTop);
            topBarPanel.Resize += (s, e) =>
            {
                if (topBarPanel != null)
                    btnSignOutTop.Location = new Point(topBarPanel.ClientSize.Width - btnSignOutTop.Width - 28, 20);
            };
            btnSignOutTop.Location = new Point(topBarPanel.ClientSize.Width - btnSignOutTop.Width - 28, 20);

            // 2. القائمة الجانبية
            sidebarPanel = new Panel
            {
                Width = 0,
                Visible = false,
                BackColor = BgSidebar
            };
            sidebarPanel.Paint += (s, e) =>
            {
                if (sidebarPanel == null) return;
                using var p = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(p, sidebarPanel.Width - 1, 0, sidebarPanel.Width - 1, sidebarPanel.Height);
            };
            this.Controls.Add(sidebarPanel);

            string[] navItems = { "Dashboard Overview", "Transfer Money", "Pay Bills", "Report" };
            int navY = 24;

            foreach (string item in navItems)
            {
                bool isActive = item == "Dashboard Overview";

                var navBtn = new Button
                {
                    Text = " " + item,
                    Font = new Font("Segoe UI", 10f, isActive ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = isActive ? TextPrimary : TextSecondary,
                    BackColor = isActive ? BgCardElevated : Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(199, 42),
                    Location = new Point(18, navY),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand
                };
                navBtn.FlatAppearance.BorderSize = 0;
                navBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 56, 189, 248);

                if (isActive)
                {
                    navBtn.Click += async (s, e) =>
                    {
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();
                        await LoadCustomerDataAsync();
                    };
                }
                else if (item == "Transfer Money")
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        using var transferForm = new TransferMoneyForm(LoginForm.CurrentUserID);
                        if (transferForm.ShowDialog(this) == DialogResult.OK)
                        {
                          

                           
                        }

                        this.BeginInvoke(new Action(async () => await LoadCustomerDataAsync()));
                    };
                }
                else if (item == "Pay Bills")
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        using var payBillsForm = new PayBillsForm(LoginForm.CurrentUserID);
                        payBillsForm.ShowDialog(this);

                        this.BeginInvoke(new Action(async () => await LoadCustomerDataAsync()));
                    };
                }
                else if (item == "Report")
                {
                    navBtn.Click += (s, e) =>
                    {
                        isSidebarOpen = false;
                        logoTrigger.Invalidate();
                        LayoutDashboard();

                        using var reportForm = new ReportsForm();
                        if (reportForm.ShowDialog(this) == DialogResult.OK)
                        {
                            this.BeginInvoke(new Action(async () => await LoadCustomerDataAsync()));
                        }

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
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(28, 16),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblWelcomeTitle);

            lblWelcomeSub = new Label
            {
                Text = "Real-time portfolio overview, account standing, and verified transaction ledger",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = TextSecondary,
                Location = new Point(30, 58),
                AutoSize = true
            };
            contentPanel.Controls.Add(lblWelcomeSub);

            btnRefresh = new Button
            {
                Text = "↻ Refresh Data",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentCyan,
                BackColor = BgCard,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(135, 38),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = AccentCyan;
            btnRefresh.FlatAppearance.BorderSize = 1;
            btnRefresh.Click += async (s, e) => await LoadCustomerDataAsync();
            contentPanel.Controls.Add(btnRefresh);

            accountSelectorCard = CreateStyledAccountSelector();
            contentPanel.Controls.Add(accountSelectorCard);

            balanceCard = CreateMetricCard(AccentEmerald, "AVAILABLE BALANCE", out lblBalanceValue, "0.00 EGP",
            out lblAccountStatus, "Active & Verified");
            lblBalanceValue.ForeColor = AccentEmerald;
            contentPanel.Controls.Add(balanceCard);

            accountCard = CreateMetricCard(AccentCyan, "PRIMARY ACCOUNT NUMBER", out lblAccountNumber, "Loading...",
            out lblAccountSub, "Bank Account");
            lblAccountNumber.ForeColor = AccentCyan;
            contentPanel.Controls.Add(accountCard);

            txCountCard = CreateMetricCard(AccentCyan, "COMPLETED TRANSACTIONS", out lblTxCountValue, "0",
            out _, "Recorded in Ledger");
            lblTxCountValue.ForeColor = AccentCyan;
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
                Text = "Latest financial movements linked to your selected account",
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextSecondary,
                AutoSize = true
            };
            contentPanel.Controls.Add(lblTxSub);

            btnClearChartFilter = new Button
            {
                Text = "✕ Clear Filter",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = AccentAmber,
                BackColor = BgCardElevated,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(124, 30),
                Visible = false,
                Cursor = Cursors.Hand
            };
            btnClearChartFilter.FlatAppearance.BorderColor = AccentAmber;
            btnClearChartFilter.Click += (s, e) => ClearCategoryFilter();
            contentPanel.Controls.Add(btnClearChartFilter);

            viewSwitcherBar = new Panel
            {
                Size = new Size(540, 36),
                BackColor = BgCard
            };
            viewSwitcherBar.Paint += (s, e) =>
            {
                if (viewSwitcherBar == null) return;
                using var p = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawRectangle(p, 0, 0, viewSwitcherBar.Width - 1, viewSwitcherBar.Height - 1);
            };
            contentPanel.Controls.Add(viewSwitcherBar);

            AddViewTabButton("Ledger Table", AnalyticsViewMode.TableLedger, 4, 126);
            AddViewTabButton("Cash Flow Bar", AnalyticsViewMode.IncomeVsExpenseBar, 134, 130);
            AddViewTabButton("Distribution Donut", AnalyticsViewMode.TransactionDistributionDonut, 268, 142);
            AddViewTabButton("Trend Line", AnalyticsViewMode.ActivityTrendLine, 414, 122);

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
            dgvTransactions.CellFormatting += DgvTransactions_CellFormatting;

            contentPanel.Controls.Add(dgvTransactions);

            chartCanvasPanel = new Panel
            {
                BackColor = BgCard,
                Visible = false
            };
            EnableDoubleBuffering(chartCanvasPanel);

            chartCanvasPanel.Paint += ChartCanvasPanel_Paint;
            chartCanvasPanel.MouseMove += ChartCanvasPanel_MouseMove;
            chartCanvasPanel.MouseClick += ChartCanvasPanel_MouseClick;
            chartCanvasPanel.MouseLeave += (s, e) =>
            {
                if (hoveredIndex != -1 && chartCanvasPanel != null)
                {
                    hoveredIndex = -1;
                    liveInspectorText = "Hover over bars, slices, or timeline points for exact figures • Click to filter";
                    chartCanvasPanel.Cursor = Cursors.Default;
                    chartCanvasPanel.Invalidate();
                }
            };
            chartCanvasPanel.Resize += (s, e) => chartCanvasPanel?.Invalidate();
            contentPanel.Controls.Add(chartCanvasPanel);

            UpdateViewModeUI();
            LayoutDashboard();
            this.ResumeLayout(true);
        }

        private void ClearCategoryFilter()
        {
            selectedCategoryFilter = null;
            if (btnClearChartFilter != null)
                btnClearChartFilter.Visible = false;

            ApplyGridDataSource();
            LayoutDashboard();
        }

        private void ApplyGridDataSource()
        {
            if (dgvTransactions == null) return;

            var source = string.IsNullOrWhiteSpace(selectedCategoryFilter)
            ? currentTransactions
            : currentTransactions.Where(t => string.Equals(t.Category, selectedCategoryFilter, StringComparison.OrdinalIgnoreCase)).ToList();

            dgvTransactions.DataSource = null;
            dgvTransactions.DataSource = source.Select(t => new
            {
                t.ID,
                t.Category,
                t.Type,
                Amount = $"{t.Amount:N2} EGP",
                Date = t.Date.ToString("dd/MM/yyyy hh:mm tt")
            }).ToList();
        }

        private void RebuildAnalyticsCache()
        {
            if (currentTransactions.Count == 0)
            {
                cachedCategorySummaries = new List<CategorySummaryVM>();
                cachedDailyPoints = new List<DailyPointVM>();
                return;
            }
            // O(n) مرة واحدة فقط عند تحميل المعاملات
            var catMap = new Dictionary<string, (decimal Total, int Count)>(StringComparer.OrdinalIgnoreCase);
            var dayMap = new Dictionary<DateTime, (decimal Total, int Count, Dictionary<string, decimal> CatTotals)>();

            decimal grandTotal = 0m;

            foreach (var tx in currentTransactions)
            {
                decimal absAmt = Math.Abs(tx.Amount);
                grandTotal += absAmt;

                string cat = string.IsNullOrWhiteSpace(tx.Category) ? NormalizeTxCategory(tx.Type) : tx.Category;
                if (catMap.TryGetValue(cat, out var existingCat))
                    catMap[cat] = (existingCat.Total + absAmt, existingCat.Count + 1);
                else
                    catMap[cat] = (absAmt, 1);

                DateTime dayKey = tx.Date.Date;
                if (!dayMap.TryGetValue(dayKey, out var existingDay))
                {
                    var dCats = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { [cat] = absAmt };
                    dayMap[dayKey] = (absAmt, 1, dCats);
                }
                else
                {
                    existingDay.CatTotals[cat] = existingDay.CatTotals.TryGetValue(cat, out decimal prevC)
                    ? prevC + absAmt
                    : absAmt;
                    dayMap[dayKey] = (existingDay.Total + absAmt, existingDay.Count + 1, existingDay.CatTotals);
                }
            }

            if (grandTotal <= 0m) grandTotal = 1m;

            cachedCategorySummaries = catMap
            .OrderByDescending(kv => kv.Value.Total)
            .Select(kv => new CategorySummaryVM
            {
                Category = kv.Key,
                Total = kv.Value.Total,
                Count = kv.Value.Count,
                Percentage = (double)(kv.Value.Total / grandTotal) * 100.0
            })
            .ToList();

            cachedDailyPoints = dayMap
            .OrderBy(kv => kv.Key)
            .Select(kv =>
            {
                string topCat = "Transfer";
                decimal topVal = -1m;
                foreach (var ck in kv.Value.CatTotals)
                {
                    if (ck.Value > topVal)
                    {
                        topVal = ck.Value;
                        topCat = ck.Key;
                    }
                }

                return new DailyPointVM
                {
                    Day = kv.Key,
                    Total = kv.Value.Total,
                    Count = kv.Value.Count,
                    TopCategory = topCat
                };
            })
            .ToList();
        }

        private void ChartCanvasPanel_MouseMove(object? sender, MouseEventArgs e)
        {
            if (chartCanvasPanel == null) return;

            int newHovered = -1;
            string newText = "Hover over bars, slices, or timeline points for exact figures • Click to filter";

            if (currentViewMode == AnalyticsViewMode.IncomeVsExpenseBar)
            {
                for (int i = 0; i < cachedCategorySummaries.Count; i++)
                {
                    if (cachedCategorySummaries[i].HitBounds.Contains(e.Location))
                    {
                        newHovered = i;
                        var c = cachedCategorySummaries[i];
                        newText = $"{c.Category} | Total: {c.Total:N2} EGP | {c.Count} tx ({c.Percentage:F1}%) • Click to filter";
                        break;
                    }
                }
            }
            else if (currentViewMode == AnalyticsViewMode.TransactionDistributionDonut)
            {
                for (int i = 0; i < cachedCategorySummaries.Count; i++)
                {
                    if (cachedCategorySummaries[i].HitBounds.Contains(e.Location))
                    {
                        newHovered = i;
                        var c = cachedCategorySummaries[i];
                        newText = $"{c.Category} | {c.Total:N2} EGP ({c.Percentage:F1}%) | {c.Count} tx • Click to filter";
                        break;
                    }
                }

                if (newHovered == -1 && !donutAreaRect.IsEmpty && donutAreaRect.Width > 0)
                {
                    float cx = donutAreaRect.X + donutAreaRect.Width / 2f;
                    float cy = donutAreaRect.Y + donutAreaRect.Height / 2f;
                    double dx = e.X - cx;
                    double dy = e.Y - cy;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    double outerR = donutAreaRect.Width / 2.0 + 6.0;
                    double innerR = (donutAreaRect.Width * 0.56) / 2.0;

                    if (dist >= innerR && dist <= outerR)
                    {
                        double deg = Math.Atan2(dy, dx) * 180.0 / Math.PI;
                        if (deg < 0) deg += 360.0;
                        double relAngle = (deg - 270.0 + 360.0) % 360.0;

                        float acc = 0f;
                        for (int i = 0; i < cachedCategorySummaries.Count; i++)
                        {
                            float sw = cachedCategorySummaries[i].SweepAngle;
                            if (relAngle >= acc && relAngle <= acc + sw)
                            {
                                newHovered = i;
                                var c = cachedCategorySummaries[i];
                                newText = $"{c.Category} | {c.Total:N2} EGP ({c.Percentage:F1}%) | {c.Count} tx • Click to filter";
                                break;
                            }
                            acc += sw;
                        }
                    }
                }
            }
            else if (currentViewMode == AnalyticsViewMode.ActivityTrendLine)
            {
                double bestDistSq = 18.0 * 18.0;
                for (int i = 0; i < cachedDailyPoints.Count; i++)
                {
                    PointF pt = cachedDailyPoints[i].ScreenPoint;
                    double dx = e.X - pt.X;
                    double dy = e.Y - pt.Y;
                    double dSq = dx * dx + dy * dy;
                    if (dSq <= bestDistSq)
                    {
                        bestDistSq = dSq;
                        newHovered = i;
                        var dp = cachedDailyPoints[i];
                        newText = $"Date: {dp.Day:dd/MM/yyyy} | Volume: {dp.Total:N2} EGP | {dp.Count} tx | Top: {dp.TopCategory}";
                    }
                }
            }

            if (newHovered != hoveredIndex || newText != liveInspectorText)
            {
                hoveredIndex = newHovered;
                liveInspectorText = newText;
                chartCanvasPanel.Cursor = hoveredIndex >= 0 ? Cursors.Hand : Cursors.Default;
                chartCanvasPanel.Invalidate();
            }
        }

        private void ChartCanvasPanel_MouseClick(object? sender, MouseEventArgs e)
        {
            if (hoveredIndex < 0) return;

            string? targetCategory = null;
            if ((currentViewMode == AnalyticsViewMode.IncomeVsExpenseBar ||
            currentViewMode == AnalyticsViewMode.TransactionDistributionDonut) &&
            hoveredIndex < cachedCategorySummaries.Count)
            {
                targetCategory = cachedCategorySummaries[hoveredIndex].Category;
            }
            else if (currentViewMode == AnalyticsViewMode.ActivityTrendLine &&
            hoveredIndex < cachedDailyPoints.Count)
            {
                targetCategory = cachedDailyPoints[hoveredIndex].TopCategory;
            }

            if (string.IsNullOrWhiteSpace(targetCategory)) return;

            selectedCategoryFilter = targetCategory;
            if (btnClearChartFilter != null)
            {
                btnClearChartFilter.Text = $"✕ {selectedCategoryFilter}";
                btnClearChartFilter.Visible = true;
            }

            currentViewMode = AnalyticsViewMode.TableLedger;
            hoveredIndex = -1;
            ApplyGridDataSource();
            UpdateViewModeUI();
            LayoutDashboard();
        }

        private void DgvTransactions_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvTransactions == null || e.RowIndex < 0 || e.RowIndex >= dgvTransactions.Rows.Count || e.Value == null)
                return;

            var row = dgvTransactions.Rows[e.RowIndex];
            string cellText = e.Value.ToString() ?? string.Empty;

            bool isIncoming = cellText.StartsWith("+") || cellText.Contains("IN") || cellText.Contains("Incoming") || cellText.Equals("Deposit", StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = cellText.StartsWith("-") || cellText.Contains("OUT") || cellText.Contains("Outgoing") || cellText.Equals("Withdraw", StringComparison.OrdinalIgnoreCase);

            if (isIncoming)
                row.DefaultCellStyle.BackColor = Color.FromArgb(15, 43, 37);
            else if (isOutgoing)
                row.DefaultCellStyle.BackColor = Color.FromArgb(45, 20, 30);
            else
                row.DefaultCellStyle.BackColor = Color.FromArgb(22, 36, 62);

            if (e.CellStyle != null)
            {
                if (isIncoming)
                {
                    e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                    e.CellStyle.ForeColor = AccentEmerald;
                }
                else if (isOutgoing)
                {
                    e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                    e.CellStyle.ForeColor = AccentCoral;
                }
            }
        }

        private Panel CreateStyledAccountSelector()
        {
            var card = new Panel
            {
                Size = new Size(260, 40),
                BackColor = BgCard,
                Cursor = Cursors.Hand
            };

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

            cmbAccounts.SelectedIndexChanged += async (s, e) =>
            {
                card.Invalidate();
                await DisplaySelectedAccountAsync();
            };

            cmbAccounts.DropDownClosed += (s, e) =>
            {
                isSelectorHovered = false;
                card.Invalidate();
            };

            card.Controls.Add(cmbAccounts);

            card.MouseEnter += (s, e) => { isSelectorHovered = true; card.Invalidate(); };
            card.MouseLeave += (s, e) =>
            {
                if (cmbAccounts != null && !cmbAccounts.DroppedDown)
                {
                    isSelectorHovered = false;
                    card.Invalidate();
                }
            };
            card.Click += (s, e) =>
            {
                if (cmbAccounts != null && cmbAccounts.Items.Count > 0)
                {
                    cmbAccounts.DroppedDown = true;
                    card.Invalidate();
                }
            };

            card.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                bool isOpen = cmbAccounts != null && cmbAccounts.DroppedDown;

                Color fillStart = isOpen ? BgCardElevated : (isSelectorHovered ? Color.FromArgb(24, 39, 68) : BgCard);
                Color fillEnd = isOpen ? Color.FromArgb(32, 52, 88) : BgCardElevated;
                Color borderCol = isOpen ? AccentEmerald : (isSelectorHovered ? AccentCyan : BorderSubtle);
                Color topBarCol = isOpen ? AccentEmerald : AccentCyan;

                var rect = new Rectangle(0, 0, card.Width, card.Height);
                using var bgBrush = new LinearGradientBrush(rect, fillStart, fillEnd, 0f);
                g.FillRectangle(bgBrush, rect);

                using var topBrush = new SolidBrush(topBarCol);
                g.FillRectangle(topBrush, 0, 0, card.Width, 2);

                using var borderPen = new Pen(borderCol, isOpen ? 1.5f : 1f);
                g.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);

                int dotSize = 8;
                int dotX = 14;
                int dotY = (card.Height - dotSize) / 2;
                using var dotBrush = new SolidBrush(isOpen ? AccentCyan : AccentEmerald);
                g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);

                string selectedLabel = cmbAccounts?.SelectedItem?.ToString() ?? "Select Account";

                var textBounds = new Rectangle(30, 1, card.Width - 58, card.Height - 2);
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                };

                using var labelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                using var labelBrush = new SolidBrush(TextPrimary);
                g.DrawString(selectedLabel, labelFont, labelBrush, textBounds, sf);

                int cx = card.Width - 18;
                int cy = card.Height / 2;
                Color arrowColor = isOpen ? AccentEmerald : (isSelectorHovered ? AccentCyan : TextSecondary);

                using var arrowPen = new Pen(arrowColor, 2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };

                if (isOpen)
                {
                    g.DrawLine(arrowPen, cx - 4, cy + 2, cx, cy - 2);
                    g.DrawLine(arrowPen, cx, cy - 2, cx + 4, cy + 2);
                }
                else
                {
                    g.DrawLine(arrowPen, cx - 4, cy - 2, cx, cy + 2);
                    g.DrawLine(arrowPen, cx, cy + 2, cx + 4, cy - 2);
                }
            };

            return card;
        }

        private Panel CreateMetricCard(Color accentColor, string title, out Label valLabel, string initVal,
        out Label subLabel, string initSub)
        {
            var card = new Panel
            {
                BackColor = BgCard
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextSecondary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            card.Controls.Add(lblTitle);

            valLabel = new Label
            {
                Text = initVal,
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(18, 44),
                AutoSize = true
            };
            card.Controls.Add(valLabel);

            subLabel = new Label
            {
                Text = initSub,
                Font = new Font("Segoe UI", 9f),
                ForeColor = TextSecondary,
                Location = new Point(18, 88),
                AutoSize = true
            };
            card.Controls.Add(subLabel);

            bool isCardHovered = false;
            int baseTop = 0;
            bool hasBaseTop = false;

            void OnEnter(object? s, EventArgs e)
            {
                if (!isCardHovered)
                {
                    isCardHovered = true;
                    if (!hasBaseTop) { baseTop = card.Top; hasBaseTop = true; }
                    card.Top = baseTop - 3;
                    card.Invalidate();
                }
            }

            void OnLeave(object? s, EventArgs e)
            {
                Point pt = card.PointToClient(Cursor.Position);
                if (!card.ClientRectangle.Contains(pt) && isCardHovered)
                {
                    isCardHovered = false;
                    if (hasBaseTop) card.Top = baseTop;
                    card.Invalidate();
                }
            }

            card.MouseEnter += OnEnter;
            card.MouseLeave += OnLeave;
            foreach (Control child in card.Controls)
            {
                child.MouseEnter += OnEnter;
                child.MouseLeave += OnLeave;
            }

            Label localSub = subLabel;
            card.Paint += (s, e) =>
            {
                if (card.Width <= 0 || card.Height <= 0) return;

                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color startCol = isCardHovered ? Color.FromArgb(24, 39, 68) : BgCard;
                Color endCol = isCardHovered ? Color.FromArgb(32, 52, 88) : BgCardElevated;

                using var br = new LinearGradientBrush(card.ClientRectangle, startCol, endCol, 90f);
                g.FillRectangle(br, card.ClientRectangle);

                int topThickness = isCardHovered ? 4 : 3;
                using var topBar = new SolidBrush(accentColor);
                g.FillRectangle(topBar, 0, 0, card.Width, topThickness);

                using var borderPen = new Pen(isCardHovered ? accentColor : BorderSubtle, isCardHovered ? 1.5f : 1f);
                g.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);

                localSub.Location = new Point(18, Math.Max(78, card.Height - 32));
            };

            return card;
        }

        private void AddViewTabButton(string label, AnalyticsViewMode mode, int x, int width)
        {
            if (viewSwitcherBar == null) return;

            var tabBtn = new Button
            {
                Text = label,
                Tag = mode,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(width, 28),
                Location = new Point(x, 4),
                Cursor = Cursors.Hand
            };
            tabBtn.FlatAppearance.BorderSize = 0;

            tabBtn.Click += (s, e) =>
            {
                currentViewMode = mode;
                hoveredIndex = -1;
                liveInspectorText = "Hover over bars, slices, or timeline points for exact figures • Click to filter";
                UpdateViewModeUI();
            };

            viewSwitcherBar.Controls.Add(tabBtn);
        }

        private void UpdateViewModeUI()
        {
            if (viewSwitcherBar == null || dgvTransactions == null || chartCanvasPanel == null)
                return;

            foreach (Control c in viewSwitcherBar.Controls)
            {
                if (c is Button btn && btn.Tag is AnalyticsViewMode btnMode)
                {
                    bool active = (btnMode == currentViewMode);
                    btn.BackColor = active ? AccentCyan : Color.Transparent;
                    btn.ForeColor = active ? BgPrimary : TextSecondary;
                }
            }

            bool isTable = (currentViewMode == AnalyticsViewMode.TableLedger);
            dgvTransactions.Visible = isTable;
            chartCanvasPanel.Visible = !isTable;

            if (!isTable)
            {
                chartCanvasPanel.Invalidate();
            }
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
                btnRefresh.Location = new Point(headerRightX - btnRefresh.Width, 23);
            }

            if (accountSelectorCard != null && btnRefresh != null)
            {
                accountSelectorCard.Location = new Point(btnRefresh.Left - accountSelectorCard.Width - 12, 22);
            }

            int cardWidth = Math.Max(190, (usableWidth - (gap * 2)) / 3);
            int cardsTop = 98;

            balanceCard.SetBounds(marginX, cardsTop, cardWidth, 132);
            accountCard.SetBounds(marginX + cardWidth + gap, cardsTop, cardWidth, 132);
            txCountCard.SetBounds(marginX + ((cardWidth + gap) * 2), cardsTop, cardWidth, 132);

            int txHeaderTop = cardsTop + 132 + 22;
            if (lblTxTitle != null) lblTxTitle.Location = new Point(marginX, txHeaderTop);
            if (lblTxSub != null) lblTxSub.Location = new Point(marginX + 2, txHeaderTop + 28);

            if (viewSwitcherBar != null)
            {
                viewSwitcherBar.Location = new Point(Math.Max(marginX, headerRightX - viewSwitcherBar.Width), txHeaderTop + 6);
            }

            if (btnClearChartFilter != null && btnClearChartFilter.Visible && viewSwitcherBar != null)
            {
                btnClearChartFilter.Location = new Point(viewSwitcherBar.Left - btnClearChartFilter.Width - 10, txHeaderTop + 9);
            }

            int gridTop = txHeaderTop + 56;
            int gridHeight = Math.Max(180, contentPanel.ClientSize.Height - gridTop - 22);

            dgvTransactions.SetBounds(marginX, gridTop, usableWidth, gridHeight);
            if (chartCanvasPanel != null)
            {
                chartCanvasPanel.SetBounds(marginX, gridTop, usableWidth, gridHeight);
            }

            contentPanel.ResumeLayout(true);
            this.ResumeLayout(true);
        }

        private async Task LoadCustomerDataAsync()
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            var token = _loadCts.Token;

            int version = ++loadVersion;

            try
            {
                if (btnRefresh != null) btnRefresh.Enabled = false;

                int userId = LoginForm.CurrentUserID;

                var result = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    using var db = new OnlineBankingDbContext();
                    db.Database.SetCommandTimeout(8);

                    var accounts = db.Accounts
                    .AsNoTracking()
                    .Where(a => a.UserId == userId)
                    .OrderBy(a => a.AccountId)
                    .ToList();

                    token.ThrowIfCancellationRequested();

                    var user = db.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.UserId == userId);

                    string badge = "★ PREMIUM ACTIVE";
                    if (user?.PremiumExpiryDate != null && user.PremiumExpiryDate.Value > DateTime.Now)
                    {
                        TimeSpan rem = user.PremiumExpiryDate.Value - DateTime.Now;
                        badge = rem.TotalDays >= 1
                        ? $"★ PREMIUM • {(int)Math.Ceiling(rem.TotalDays)} Days Left"
                        : $"★ PREMIUM • {Math.Max(1, rem.Hours)} Hours Left";
                    }

                    return (Accounts: accounts, Badge: badge);
                }, token);

                if (this.IsDisposed || token.IsCancellationRequested || version != loadVersion) return;

                if (lblPremiumBadge != null)
                    lblPremiumBadge.Text = result.Badge;

                userAccounts = new List<Account>(result.Accounts);

                if (cmbAccounts == null || accountSelectorCard == null)
                    return;

                _suppressAccountSelectionChanged = true;
                cmbAccounts.BeginUpdate();
                cmbAccounts.Items.Clear();

                if (userAccounts.Count > 0)
                {
                    foreach (var acc in userAccounts)
                    {
                        string accType = string.IsNullOrWhiteSpace(acc.AccountType)
                        ? "Account"
                        : acc.AccountType;
                        cmbAccounts.Items.Add($"{accType} • {acc.AccountNumber}");
                    }
                    cmbAccounts.SelectedIndex = 0;
                    cmbAccounts.EndUpdate();
                    _suppressAccountSelectionChanged = false;

                    accountSelectorCard.Visible = true;
                    accountSelectorCard.Invalidate();
                    await DisplaySelectedAccountAsync(token);
                }
                else
                {
                    cmbAccounts.EndUpdate();
                    _suppressAccountSelectionChanged = false;

                    accountSelectorCard.Visible = false;
                    targetBalance = 0m;
                    currentAnimatedBalance = 0m;
                    if (lblBalanceValue != null) lblBalanceValue.Text = "0.00 EGP";
                    if (lblAccountNumber != null) lblAccountNumber.Text = "Not Assigned";
                    if (lblAccountStatus != null) lblAccountStatus.Text = "No linked account found";
                    if (lblTxCountValue != null) lblTxCountValue.Text = "0";


                    currentTransactions = new List<TransactionRecordVM>();
                    cachedCategorySummaries = new List<CategorySummaryVM>();
                    cachedDailyPoints = new List<DailyPointVM>();
                    selectedCategoryFilter = null;

                    if (btnClearChartFilter != null) btnClearChartFilter.Visible = false;
                    if (dgvTransactions != null) dgvTransactions.DataSource = null;
                    UpdateViewModeUI();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed && !token.IsCancellationRequested)
                {
                    MessageBox.Show("Unable to load customer data:\n" + ex.Message,
                    "System Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!this.IsDisposed && btnRefresh != null)
                    btnRefresh.Enabled = true;
            }
        }

        private async Task DisplaySelectedAccountAsync(CancellationToken externalToken = default)
        {
            if (_suppressAccountSelectionChanged) return;
            if (cmbAccounts == null || cmbAccounts.SelectedIndex < 0 || cmbAccounts.SelectedIndex >= userAccounts.Count)
                return;

            var selectedAcc = userAccounts[cmbAccounts.SelectedIndex];
            int version = loadVersion;
            var token = externalToken == default ? (_loadCts?.Token ?? CancellationToken.None) : externalToken;

            try
            {
                decimal newBal = Convert.ToDecimal(selectedAcc.Balance);
                targetBalance = newBal;
                currentAnimatedBalance = newBal;
                if (lblBalanceValue != null)
                    lblBalanceValue.Text = $"{newBal:N2} EGP";

                if (lblAccountNumber != null)
                    lblAccountNumber.Text = $"{selectedAcc.AccountNumber}";

                string accType = string.IsNullOrWhiteSpace(selectedAcc.AccountType)
                ? "Bank Account"
                : selectedAcc.AccountType;

                if (lblAccountStatus != null)
                    lblAccountStatus.Text = $"{accType} • Active & Verified";

                if (lblAccountSub != null)
                    lblAccountSub.Text = $"{accType} Account";

                int accountId = selectedAcc.AccountId;

                var txs = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    using var db = new OnlineBankingDbContext();
                    db.Database.SetCommandTimeout(8);

                    var rawRows = db.Transactions
                    .AsNoTracking()
                    .Where(t => t.SourceAccountId == accountId)
                    .OrderByDescending(t => t.TransactionsTime)
                    .Select(t => new
                    {
                        t.TransactionsId,
                        t.TransactionsType,
                        t.Amount,
                        t.TransactionsTime
                    })
                    .ToList();


                    var list = new List<TransactionRecordVM>(rawRows.Count);
                    foreach (var t in rawRows)
                    {
                        list.Add(new TransactionRecordVM
                        {
                            ID = t.TransactionsId,
                            Type = t.TransactionsType ?? "Transaction",
                            Category = NormalizeTxCategory(t.TransactionsType),
                            Amount = t.Amount,
                            Date = t.TransactionsTime ?? DateTime.Now
                        });
                    }
                    return list;
                }, token);

                if (this.IsDisposed || token.IsCancellationRequested || version != loadVersion) return;

                currentTransactions = txs;
                RebuildAnalyticsCache();

                selectedCategoryFilter = null;
                hoveredIndex = -1;
                if (btnClearChartFilter != null)
                    btnClearChartFilter.Visible = false;

                if (lblTxCountValue != null)
                    lblTxCountValue.Text = currentTransactions.Count.ToString();

                ApplyGridDataSource();
                UpdateViewModeUI();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed && !token.IsCancellationRequested)
                {
                    MessageBox.Show("Unable to load account transactions:\n" + ex.Message,
                    "System Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ChartCanvasPanel_Paint(object? sender, PaintEventArgs e)
        {
            if (chartCanvasPanel == null || chartCanvasPanel.Width <= 4 || chartCanvasPanel.Height <= 4)
                return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Rectangle bounds = chartCanvasPanel.ClientRectangle;

            using var borderPen = new Pen(BorderSubtle, 1f);
            g.DrawRectangle(borderPen, 0, 0, bounds.Width - 1, bounds.Height - 1);

            int inspectorHeight = 32;
            var inspectorRect = new Rectangle(1, bounds.Height - inspectorHeight - 1, bounds.Width - 2, inspectorHeight);
            using var inspBrush = new SolidBrush(BgCardElevated);
            g.FillRectangle(inspBrush, inspectorRect);
            using var inspLine = new Pen(BorderSubtle, 1f);
            g.DrawLine(inspLine, 1, inspectorRect.Top, bounds.Width - 2, inspectorRect.Top);

            using var inspFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            using var inspTextBrush = new SolidBrush(hoveredIndex >= 0 ? AccentCyan : TextSecondary);
            var inspSf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(liveInspectorText, inspFont, inspTextBrush, new Rectangle(16, inspectorRect.Top, bounds.Width - 32, inspectorHeight), inspSf);

            if (currentTransactions.Count == 0 || cachedCategorySummaries.Count == 0)
            {
                using var emptyF = new Font("Segoe UI", 11f, FontStyle.Bold);
                using var emptyB = new SolidBrush(TextSecondary);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("No transaction records available to visualize for this account.",
                emptyF, emptyB, new Rectangle(0, 0, bounds.Width, bounds.Height - inspectorHeight), sf);
                return;
            }

            var plotBounds = new Rectangle(0, 0, bounds.Width, bounds.Height - inspectorHeight);

            if (currentViewMode == AnalyticsViewMode.IncomeVsExpenseBar)
                DrawCashFlowBarChart(g, plotBounds);
            else if (currentViewMode == AnalyticsViewMode.TransactionDistributionDonut)
                DrawDistributionDonutChart(g, plotBounds);
            else if (currentViewMode == AnalyticsViewMode.ActivityTrendLine)
                DrawActivityTrendChart(g, plotBounds);
        }

        private void DrawCashFlowBarChart(Graphics g, Rectangle bounds)
        {
            decimal maxVal = cachedCategorySummaries.Max(x => x.Total);
            if (maxVal <= 0m) maxVal = 1m;

            using var titleF = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var titleB = new SolidBrush(TextPrimary);
            g.DrawString("Volume by Transaction Category (EGP)", titleF, titleB, 24, 14);

            int chartLeft = 74;
            int chartRight = Math.Max(chartLeft + 120, bounds.Width - 45);
            int chartTop = 52;
            int chartBottom = Math.Max(chartTop + 70, bounds.Height - 40);
            int chartHeight = Math.Max(50, chartBottom - chartTop);
            int chartWidth = Math.Max(100, chartRight - chartLeft);

            using var axisPen = new Pen(BorderSubtle, 1.2f);
            g.DrawLine(axisPen, chartLeft, chartBottom, chartRight, chartBottom);

            int count = cachedCategorySummaries.Count;
            int slotWidth = chartWidth / Math.Max(1, count);
            int barWidth = Math.Min(96, Math.Max(34, slotWidth - 42));
            Color[] palette = { AccentEmerald, AccentCyan, AccentAmber, AccentCoral, Color.FromArgb(167, 139, 250) };

            using var gridPen = new Pen(Color.FromArgb(55, BorderSubtle), 1f) { DashStyle = DashStyle.Dash };
            using var axisF = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var axisB = new SolidBrush(TextSecondary);
            var axisSf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

            for (int gStep = 0; gStep <= 3; gStep++)
            {
                double ratio = gStep / 3.0;
                int gy = chartBottom - (int)((chartHeight - 20) * ratio);
                g.DrawLine(gridPen, chartLeft, gy, chartRight, gy);
                g.DrawString($"{(maxVal * (decimal)ratio):N0}", axisF, axisB, chartLeft - 8, gy, axisSf);
            }

            var centerSf = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = 0; i < count; i++)
            {
                var item = cachedCategorySummaries[i];
                bool isHovered = (hoveredIndex == i);

                int barH = (int)((item.Total / maxVal) * (chartHeight - 20));
                int barX = chartLeft + (i * slotWidth) + (slotWidth - barWidth) / 2;
                int barY = chartBottom - barH;
                Color c = palette[i % palette.Length];
                Color topColor = isHovered ? ControlPaint.Light(c, 0.22f) : c;
                Color botColor = isHovered ? Color.FromArgb(145, c) : Color.FromArgb(80, c);

                var barRect = new Rectangle(barX, barY, Math.Max(1, barWidth), Math.Max(6, barH));
                item.HitBounds = new Rectangle(barX - 6, Math.Max(chartTop, barY - 22), barWidth + 12, barH + 50);

                if (isHovered)
                {
                    using var glowB = new SolidBrush(Color.FromArgb(24, c));
                    g.FillRectangle(glowB, barX - 6, chartTop, barWidth + 12, chartBottom - chartTop);
                }

                using var br = new LinearGradientBrush(barRect, topColor, botColor, 90f);
                g.FillRectangle(br, barRect);

                using var borderP = new Pen(isHovered ? Color.White : topColor, isHovered ? 2f : 1f);
                g.DrawRectangle(borderP, barRect);

                using var valF = new Font("Segoe UI", isHovered ? 9.2f : 8.5f, FontStyle.Bold);
                using var valB = new SolidBrush(isHovered ? Color.White : TextPrimary);
                g.DrawString($"{item.Total:N0}", valF, valB, barX + barWidth / 2f, barY - 18, centerSf);

                using var lblF = new Font("Segoe UI", 9f, FontStyle.Bold);
                using var lblB = new SolidBrush(isHovered ? topColor : TextSecondary);
                g.DrawString(item.Category, lblF, lblB, barX + barWidth / 2f, chartBottom + 6, centerSf);
            }
        }

        private void DrawDistributionDonutChart(Graphics g, Rectangle bounds)
        {
            decimal grandTotal = cachedCategorySummaries.Sum(x => x.Total);
            if (grandTotal <= 0m) grandTotal = 1m;

            using var titleF = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var titleB = new SolidBrush(TextPrimary);
            g.DrawString("Portfolio Activity Breakdown (%)", titleF, titleB, 24, 14);

            int diameter = Math.Max(90, Math.Min(bounds.Height - 66, 192));
            int donutX = Math.Max(44, bounds.Width / 4 - diameter / 2);
            int donutY = Math.Max(42, (bounds.Height - diameter) / 2 + 8);
            donutAreaRect = new Rectangle(donutX, donutY, diameter, diameter);

            Color[] palette = { AccentCyan, AccentEmerald, AccentAmber, AccentCoral, Color.FromArgb(167, 139, 250) };
            float startAngle = -90f;

            for (int i = 0; i < cachedCategorySummaries.Count; i++)
            {
                var item = cachedCategorySummaries[i];
                bool isHovered = (hoveredIndex == i);
                float sweep = (float)(item.Total / grandTotal) * 360f;
                item.StartAngle = startAngle;
                item.SweepAngle = sweep;

                Color c = palette[i % palette.Length];
                Color drawColor = isHovered ? ControlPaint.Light(c, 0.22f) : c;

                Rectangle currentSliceRect = donutAreaRect;
                if (isHovered)
                {
                    double midRad = (startAngle + sweep / 2.0) * Math.PI / 180.0;
                    currentSliceRect.Offset((int)(Math.Cos(midRad) * 6), (int)(Math.Sin(midRad) * 6));
                }

                using var sliceBrush = new SolidBrush(drawColor);
                g.FillPie(sliceBrush, currentSliceRect, startAngle, sweep);

                using var sepPen = new Pen(BgCard, 2f);
                g.DrawPie(sepPen, currentSliceRect, startAngle, sweep);

                int legendX = donutX + diameter + 52;
                int legendY = donutY + 6 + (i * 32);
                var legendHit = new Rectangle(legendX - 6, legendY - 2, Math.Max(220, bounds.Width - legendX - 30), 28);
                item.HitBounds = legendHit;

                if (isHovered)
                {
                    using var hlB = new SolidBrush(Color.FromArgb(26, drawColor));
                    g.FillRectangle(hlB, legendHit);
                }

                using var boxB = new SolidBrush(drawColor);
                g.FillRectangle(boxB, legendX, legendY + 5, 12, 12);

                using var legF = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                using var legB = new SolidBrush(isHovered ? drawColor : TextPrimary);
                g.DrawString($"{item.Category}: {item.Total:N2} EGP ({item.Percentage:F1}%)",
                legF, legB, legendX + 20, legendY + 2);

                startAngle += sweep;
            }

            int holeSize = Math.Max(42, (int)(diameter * 0.56f));
            var holeRect = new Rectangle(
            donutAreaRect.X + (diameter - holeSize) / 2,
            donutAreaRect.Y + (diameter - holeSize) / 2,
            holeSize,
            holeSize);
            using var holeBrush = new SolidBrush(BgCard);
            g.FillEllipse(holeBrush, holeRect);

            var activeItem = (hoveredIndex >= 0 && hoveredIndex < cachedCategorySummaries.Count)
            ? cachedCategorySummaries[hoveredIndex]
            : null;

            string centerText = activeItem != null
            ? $"{activeItem.Category}\n{activeItem.Total:N0} EGP"
            : $"{grandTotal:N0}\nEGP";

            using var centerF = new Font("Segoe UI", activeItem != null ? 8.5f : 9.2f, FontStyle.Bold);
            using var centerB = new SolidBrush(activeItem != null ? AccentCyan : TextPrimary);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(centerText, centerF, centerB, holeRect, sf);
        }

        private void DrawActivityTrendChart(Graphics g, Rectangle bounds)
        {
            if (cachedDailyPoints.Count == 0) return;

            using var titleF = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var titleB = new SolidBrush(TextPrimary);
            g.DrawString("Daily Transaction Volume Timeline", titleF, titleB, 24, 14);

            int left = 74;
            int right = Math.Max(left + 120, bounds.Width - 45);
            int top = 52;
            int bottom = Math.Max(top + 70, bounds.Height - 40);
            int w = Math.Max(100, right - left);
            int h = Math.Max(50, bottom - top);

            decimal maxVal = cachedDailyPoints.Max(x => x.Total);
            if (maxVal <= 0m) maxVal = 1m;

            using var gridPen = new Pen(Color.FromArgb(55, BorderSubtle), 1f) { DashStyle = DashStyle.Dash };
            using var axisF = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var axisB = new SolidBrush(TextSecondary);
            var axisSf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

            for (int gStep = 0; gStep <= 3; gStep++)
            {
                double ratio = gStep / 3.0;
                int gy = bottom - (int)((h - 20) * ratio);
                g.DrawLine(gridPen, left, gy, right, gy);
                g.DrawString($"{(maxVal * (decimal)ratio):N0}", axisF, axisB, left - 8, gy, axisSf);
            }

            using var axisPen = new Pen(BorderSubtle, 1.2f);
            g.DrawLine(axisPen, left, bottom, right, bottom);

            int n = cachedDailyPoints.Count;
            var pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? left + w / 2f : left + (i * (w / (float)(n - 1)));
                float y = bottom - (float)(cachedDailyPoints[i].Total / maxVal) * (h - 20);
                var pt = new PointF(x, y);
                pts[i] = pt;
                cachedDailyPoints[i].ScreenPoint = pt;
            }

            if (pts.Length > 1)
            {
                var areaPts = new PointF[pts.Length + 2];
                areaPts[0] = new PointF(pts[0].X, bottom);
                for (int i = 0; i < pts.Length; i++)
                    areaPts[i + 1] = pts[i];
                areaPts[areaPts.Length - 1] = new PointF(pts[pts.Length - 1].X, bottom);

                using var areaBrush = new LinearGradientBrush(
                new Rectangle(left, top, Math.Max(1, w), Math.Max(1, h)),
                Color.FromArgb(75, AccentCyan),
                Color.FromArgb(6, AccentCyan),
                90f);
                g.FillPolygon(areaBrush, areaPts);

                using var linePen = new Pen(AccentCyan, 2.5f);
                g.DrawLines(linePen, pts);
            }

            int labelStep = Math.Max(1, n / 10);
            var centerSf = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = 0; i < n; i++)
            {
                var dp = cachedDailyPoints[i];
                bool isHovered = (hoveredIndex == i);
                PointF pt = pts[i];

                if (isHovered)
                {
                    using var guideP = new Pen(Color.FromArgb(90, AccentEmerald), 1f) { DashStyle = DashStyle.Dot };
                    g.DrawLine(guideP, pt.X, top, pt.X, bottom);

                    using var haloB = new SolidBrush(Color.FromArgb(55, AccentEmerald));
                    g.FillEllipse(haloB, pt.X - 9, pt.Y - 9, 18, 18);
                }

                float r = isHovered ? 5.5f : 4f;
                using var ptB = new SolidBrush(isHovered ? Color.White : AccentEmerald);
                g.FillEllipse(ptB, pt.X - r, pt.Y - r, r * 2f, r * 2f);

                using var f = new Font("Segoe UI", isHovered ? 8.8f : 8f, FontStyle.Bold);
                using var b = new SolidBrush(isHovered ? Color.White : TextSecondary);
                if (isHovered || i % labelStep == 0 || i == n - 1)
                {
                    g.DrawString($"{dp.Total:N0}", f, b, pt.X, pt.Y - 18, centerSf);
                    g.DrawString(dp.Day.ToString("MM/dd"), f, b, pt.X, bottom + 6, centerSf);
                }
            }
        }

        public static void ClearSession()
        {
            try
            {
                if (File.Exists(SessionFilePath))
                    File.Delete(SessionFilePath);
            }
            catch { }
        }
    }
}