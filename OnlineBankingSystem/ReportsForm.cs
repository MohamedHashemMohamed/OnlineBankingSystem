using Microsoft.EntityFrameworkCore;
using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class ReportsForm : Form
    {
        // لوحة الألوان المتناسقة مع باقي شاشات النظام
        private static readonly Color BgCanvas = Color.FromArgb(11, 17, 32);
        private static readonly Color BgPanel = Color.FromArgb(20, 30, 48);
        private static readonly Color BgField = Color.FromArgb(13, 20, 36);
        private static readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private static readonly Color BorderSubtle = Color.FromArgb(51, 65, 85);

        private static readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private static readonly Color EmeraldLive = Color.FromArgb(52, 211, 153);
        private static readonly Color GoldPrimary = Color.FromArgb(245, 185, 66);
        private static readonly Color GoldHighlight = Color.FromArgb(254, 240, 138);
        private static readonly Color RoseAlert = Color.FromArgb(251, 113, 133);

        private static readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private static readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private Panel topFilterPanel;
        private Panel contentPanel;

        private ComboBox cmbMonth;
        private ComboBox cmbYear;
        private ComboBox cmbBreakdownMode;
        private Button btnShowReport;
        private Button btnCloseForm;

        // كروت التقرير التجميعي الأول (SUM / COUNT / AVG / MAX)
        private Panel cardTotalVolume;
        private Label lblTotalVolumeVal;

        private Panel cardTxCount;
        private Label lblTxCountVal;

        private Panel cardAvgAmount;
        private Label lblAvgAmountVal;

        private Panel cardMaxAmount;
        private Label lblMaxAmountVal;

        private Label lblReportHeading;
        private Label lblReportSub;
        private DataGridView dgvBreakdown;

        public ReportsForm()
        {
            InitializeComponent();
            BuildReportsForm();
        }

        private void BuildReportsForm()
        {
            this.SuspendLayout();

            this.Text = "Nexus Banking — Monthly & Aggregate Reports";
            this.MinimumSize = new Size(1020, 680);
            this.Size = new Size(1220, 760);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;

            this.Load += (s, e) =>
            {
                WindowStateManager.Restore(this, "ReportsForm");
                LayoutReportsForm();
                GenerateMonthlyReports();
            };

            this.Resize += (s, e) => LayoutReportsForm();

            this.FormClosing += (s, e) =>
            {
                WindowStateManager.Save(this, "ReportsForm");
            };

            BuildFilterBar();
            BuildReportContent();

            LayoutReportsForm();
            this.ResumeLayout(true);
        }

        private void BuildFilterBar()
        {
            topFilterPanel = new Panel
            {
                Height = 112,
                Dock = DockStyle.Top,
                BackColor = BgPanel
            };
            topFilterPanel.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, topFilterPanel.Height - 1, topFilterPanel.Width, topFilterPanel.Height - 1);
                using var topBar = new SolidBrush(CyanAccent);
                e.Graphics.FillRectangle(topBar, 0, 0, topFilterPanel.Width, 3);
            };
            this.Controls.Add(topFilterPanel);

            var lblTitle = new Label
            {
                Text = "✦  TRANSACTIONS ANALYTICS & MONTHLY REPORTS",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = CyanAccent,
                Location = new Point(24, 12),
                AutoSize = true
            };
            topFilterPanel.Controls.Add(lblTitle);

            var lblMonth = new Label
            {
                Text = "Month:",
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = InkSecondary,
                Location = new Point(24, 52),
                Size = new Size(55, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };
            topFilterPanel.Controls.Add(lblMonth);

            cmbMonth = new ComboBox
            {
                Location = new Point(82, 50),
                Size = new Size(165, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = InkPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            for (int m = 1; m <= 12; m++)
            {
                string monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m);
                cmbMonth.Items.Add($"{m:00} - {monthName}");
            }
            cmbMonth.SelectedIndex = DateTime.Now.Month - 1;
            topFilterPanel.Controls.Add(cmbMonth);

            var lblYear = new Label
            {
                Text = "Year:",
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = InkSecondary,
                Location = new Point(265, 52),
                Size = new Size(45, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };
            topFilterPanel.Controls.Add(lblYear);

            cmbYear = new ComboBox
            {
                Location = new Point(312, 50),
                Size = new Size(120, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = InkPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            int currentYear = DateTime.Now.Year;
            for (int y = currentYear - 5; y <= currentYear + 1; y++)
            {
                cmbYear.Items.Add(y);
            }
            cmbYear.SelectedItem = currentYear;
            topFilterPanel.Controls.Add(cmbYear);

            var lblMode = new Label
            {
                Text = "Group By:",
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = InkSecondary,
                Location = new Point(450, 52),
                Size = new Size(72, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };
            topFilterPanel.Controls.Add(lblMode);

            cmbBreakdownMode = new ComboBox
            {
                Location = new Point(525, 50),
                Size = new Size(215, 32),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = GoldHighlight,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            cmbBreakdownMode.Items.AddRange(new object[]
            {
                "Daily Totals in Month",
                "By Transaction Type"
            });
            cmbBreakdownMode.SelectedIndex = 0;
            cmbBreakdownMode.SelectedIndexChanged += (s, e) => GenerateMonthlyReports();
            topFilterPanel.Controls.Add(cmbBreakdownMode);

            btnShowReport = new Button
            {
                Text = "Show Report",
                Location = new Point(756, 49),
                Size = new Size(145, 34),
                BackColor = EmeraldLive,
                ForeColor = Color.FromArgb(10, 20, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnShowReport.FlatAppearance.BorderSize = 0;
            btnShowReport.Click += (s, e) => GenerateMonthlyReports();
            topFilterPanel.Controls.Add(btnShowReport);

            btnCloseForm = new Button
            {
                Text = "Back",
                Location = new Point(913, 49),
                Size = new Size(95, 34),
                BackColor = BgSurface,
                ForeColor = InkPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCloseForm.FlatAppearance.BorderColor = BorderSubtle;
            btnCloseForm.Click += (s, e) => this.Close();
            topFilterPanel.Controls.Add(btnCloseForm);
        }

        private void BuildReportContent()
        {
            contentPanel = new Panel
            {
                BackColor = BgCanvas
            };
            this.Controls.Add(contentPanel);

            cardTotalVolume = CreateStatCard(EmeraldLive, "MONTHLY TOTAL (SUM)", out lblTotalVolumeVal, "0.00 EGP");
            cardTxCount = CreateStatCard(CyanAccent, "TRANSACTIONS (COUNT)", out lblTxCountVal, "0");
            cardAvgAmount = CreateStatCard(GoldPrimary, "AVERAGE AMOUNT (AVG)", out lblAvgAmountVal, "0.00 EGP");
            cardMaxAmount = CreateStatCard(GoldHighlight, "LARGEST TX (MAX)", out lblMaxAmountVal, "0.00 EGP");

            contentPanel.Controls.Add(cardTotalVolume);
            contentPanel.Controls.Add(cardTxCount);
            contentPanel.Controls.Add(cardAvgAmount);
            contentPanel.Controls.Add(cardMaxAmount);

            lblReportHeading = new Label
            {
                Text = "Monthly Breakdown Report",
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = InkPrimary,
                AutoSize = true
            };
            contentPanel.Controls.Add(lblReportHeading);

            lblReportSub = new Label
            {
                Text = "Aggregated from Transactions for the selected month and year",
                Font = new Font("Segoe UI", 9F),
                ForeColor = InkSecondary,
                AutoSize = true
            };
            contentPanel.Controls.Add(lblReportSub);

            dgvBreakdown = new DataGridView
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

            dgvBreakdown.ColumnHeadersDefaultCellStyle.BackColor = BgSurface;
            dgvBreakdown.ColumnHeadersDefaultCellStyle.ForeColor = CyanAccent;
            dgvBreakdown.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvBreakdown.ColumnHeadersHeight = 40;

            dgvBreakdown.DefaultCellStyle.BackColor = BgPanel;
            dgvBreakdown.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 38, 66)
            };
            dgvBreakdown.DefaultCellStyle.ForeColor = InkPrimary;
            dgvBreakdown.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 64, 110);
            dgvBreakdown.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvBreakdown.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgvBreakdown.RowTemplate.Height = 36;

            contentPanel.Controls.Add(dgvBreakdown);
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
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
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

        private void LayoutReportsForm()
        {
            if (topFilterPanel == null || contentPanel == null || dgvBreakdown == null)
                return;

            this.SuspendLayout();
            contentPanel.SuspendLayout();

            int topOffset = topFilterPanel.Height;
            int bodyHeight = Math.Max(420, this.ClientSize.Height - topOffset);
            contentPanel.SetBounds(0, topOffset, this.ClientSize.Width, bodyHeight);

            if (btnCloseForm != null)
            {
                btnCloseForm.Location = new Point(Math.Max(913, topFilterPanel.ClientSize.Width - btnCloseForm.Width - 24), 49);
            }
            if (btnShowReport != null && btnCloseForm != null)
            {
                btnShowReport.Location = new Point(btnCloseForm.Left - btnShowReport.Width - 12, 49);
            }

            int marginX = 24;
            int gap = 16;
            int usableWidth = Math.Max(560, contentPanel.ClientSize.Width - (marginX * 2));

            int cardCount = 4;
            int cardWidth = Math.Max(155, (usableWidth - (gap * (cardCount - 1))) / cardCount);
            int cardsTop = 20;
            int cardHeight = 94;

            cardTotalVolume.SetBounds(marginX, cardsTop, cardWidth, cardHeight);
            cardTxCount.SetBounds(marginX + (cardWidth + gap), cardsTop, cardWidth, cardHeight);
            cardAvgAmount.SetBounds(marginX + ((cardWidth + gap) * 2), cardsTop, cardWidth, cardHeight);
            cardMaxAmount.SetBounds(marginX + ((cardWidth + gap) * 3), cardsTop, cardWidth, cardHeight);

            int headingTop = cardsTop + cardHeight + 18;
            if (lblReportHeading != null)
            {
                lblReportHeading.Location = new Point(marginX, headingTop);
            }
            if (lblReportSub != null)
            {
                lblReportSub.Location = new Point(marginX + 2, headingTop + 28);
            }

            int gridTop = headingTop + 54;
            int gridHeight = Math.Max(180, contentPanel.ClientSize.Height - gridTop - 20);
            dgvBreakdown.SetBounds(marginX, gridTop, usableWidth, gridHeight);

            contentPanel.ResumeLayout(true);
            this.ResumeLayout(true);
        }

        private void GenerateMonthlyReports()
        {
            try
            {
                int selectedMonth = (cmbMonth?.SelectedIndex ?? (DateTime.Now.Month - 1)) + 1;
                int selectedYear = cmbYear?.SelectedItem is int y ? y : DateTime.Now.Year;

                var startDate = new DateTime(selectedYear, selectedMonth, 1, 0, 0, 0);
                var endDate = startDate.AddMonths(1);

                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                var monthTx = db.Transactions
                    .AsNoTracking()
                    .Where(t => t.TransactionsTime.HasValue &&
                                t.TransactionsTime.Value >= startDate &&
                                t.TransactionsTime.Value < endDate)
                    .ToList();

                // التقرير الأول: إحصائيات تجميعية شهرية (SUM, COUNT, AVG, MAX)
                int count = monthTx.Count;
                decimal sum = count > 0 ? monthTx.Sum(t => t.Amount) : 0m;
                decimal avg = count > 0 ? monthTx.Average(t => t.Amount) : 0m;
                decimal max = count > 0 ? monthTx.Max(t => t.Amount) : 0m;

                lblTotalVolumeVal.Text = $"{sum:N2} EGP";
                lblTxCountVal.Text = count.ToString();
                lblAvgAmountVal.Text = $"{avg:N2} EGP";
                lblMaxAmountVal.Text = $"{max:N2} EGP";

                string periodLabel = startDate.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
                dgvBreakdown.DataSource = null;

                bool byType = cmbBreakdownMode?.SelectedIndex == 1;

                if (!byType)
                {
                    // التقرير الثاني (الوضع 1): إجمالي وعدد المعاملات لكل يوم في الشهر المختار (GROUP BY Day)
                    lblReportHeading.Text = $"Daily Transactions Report — {periodLabel}";
                    lblReportSub.Text = "Grouped by day within the selected month (SUM & COUNT)";

                    var dailyRows = monthTx
                        .GroupBy(t => t.TransactionsTime!.Value.Date)
                        .OrderBy(g => g.Key)
                        .Select(g => new
                        {
                            Date = g.Key.ToString("dd/MM/yyyy"),
                            TransactionsCount = g.Count(),
                            DailyTotal = $"{g.Sum(x => x.Amount):N2} EGP",
                            AverageAmount = $"{g.Average(x => x.Amount):N2} EGP"
                        })
                        .ToList();

                    dgvBreakdown.DataSource = dailyRows;
                }
                else
                {
                    // التقرير الثاني (الوضع 2): تجميع حسب نوع المعاملة في الشهر المختار (GROUP BY Type)
                    lblReportHeading.Text = $"By Transaction Type — {periodLabel}";
                    lblReportSub.Text = "Grouped by transaction type within the selected month (SUM, COUNT & AVG)";

                    var typeRows = monthTx
                        .GroupBy(t => string.IsNullOrWhiteSpace(t.TransactionsType)
                            ? "Unspecified"
                            : t.TransactionsType.Trim())
                        .OrderByDescending(g => g.Sum(x => x.Amount))
                        .Select(g => new
                        {
                            TransactionType = g.Key,
                            Count = g.Count(),
                            TotalAmount = $"{g.Sum(x => x.Amount):N2} EGP",
                            AverageAmount = $"{g.Average(x => x.Amount):N2} EGP"
                        })
                        .ToList();

                    dgvBreakdown.DataSource = typeRows;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to generate report:\n" + ex.Message,
                    "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}