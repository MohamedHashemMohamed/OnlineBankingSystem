using Microsoft.EntityFrameworkCore;
using OnlineBankingSystem.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class PayBillsForm : Form
    {
        // لوحة الألوان المتناسقة مع Dashboard و Transfer Studio
        private readonly Color BgCanvas = Color.FromArgb(11, 17, 32);
        private readonly Color BgPanel = Color.FromArgb(20, 30, 48);
        private readonly Color BgSurface = Color.FromArgb(30, 41, 59);
        private readonly Color BgField = Color.FromArgb(13, 20, 36);
        private readonly Color BorderIdle = Color.FromArgb(51, 65, 85);

        private readonly Color GoldPrimary = Color.FromArgb(245, 185, 66);
        private readonly Color GoldHighlight = Color.FromArgb(254, 240, 138);
        private readonly Color CyanAccent = Color.FromArgb(56, 189, 248);
        private readonly Color EmeraldLive = Color.FromArgb(52, 211, 153);
        private readonly Color RoseAlert = Color.FromArgb(251, 113, 133);

        private readonly Color InkPrimary = Color.FromArgb(248, 250, 252);
        private readonly Color InkSecondary = Color.FromArgb(148, 163, 184);

        private readonly int _currentUserId;
        private int _selectedSourceAccountId;
        private decimal _selectedSourceBalance;

        private bool _isCustomBillMode = false;
        private int? _selectedBillId = null;

        private List<AccountOption> _userAccounts = new List<AccountOption>();
        private List<Bill> _unpaidBills = new List<Bill>();

        private sealed class AccountOption
        {
            public int AccountId { get; set; }
            public decimal Balance { get; set; }
            public string DisplayText { get; set; } = string.Empty;
            public override string ToString() => DisplayText;
        }

        // عناصر الواجهة
        private Panel pnlHeader;
        private Panel pnlModeBar;
        private Panel pnlFormCard;
        private Panel pnlSummaryCard;

        private Button btnModeDbBills;
        private Button btnModeCustomBill;

        private Label lblSourceBadge;
        private Label lblBalanceAmount;

        private ComboBox cmbSourceAccount;
        private Label lblPendingCaption;
        private ComboBox cmbPendingBills;

        private Label lblBillerCaption;
        private TextBox txtBillerName;

        private Label lblSubscriberCaption;
        private TextBox txtSubscriberRef;

        private Label lblAmountCaption;
        private TextBox txtAmount;

        private Label lblNoteCaption;
        private TextBox txtNote;

        private Label lblErrorBanner;

        private Button btnPayNow;
        private Button btnBackDashboard;

        private Label lblSumAccount;
        private Label lblSumBiller;
        private Label lblSumRef;
        private Label lblSumAmount;
        private Label lblSumAfter;

        public PayBillsForm(int currentUserId)
        {
            _currentUserId = currentUserId;

            ConfigureWindow();
            BuildTopHeader();
            BuildModeSwitchBar();
            BuildLeftBillForm();
            BuildRightSummaryPanel();

            LoadAccountSnapshot();
            LoadUnpaidBillsFromDb();
            SetBillMode(customMode: false);
            RefreshSummary();
        }

        private void ConfigureWindow()
        {
            this.Text = "Nexus Bill Pay — Database Bills & Custom Bill Option";
            this.Size = new Size(1120, 740);
            this.MinimumSize = new Size(1080, 700);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;
            this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        }

        private void BuildTopHeader()
        {
            pnlHeader = new Panel
            {
                Location = new Point(28, 20),
                Size = new Size(1048, 86),
                BackColor = BgPanel
            };
            pnlHeader.Paint += (s, e) =>
            {
                DrawRoundedBox(e.Graphics, pnlHeader.ClientRectangle, 16, BgPanel, BorderIdle, 1.2f);
                using var grad = new LinearGradientBrush(
                    new Rectangle(12, 2, pnlHeader.Width - 24, 4),
                    CyanAccent, EmeraldLive, LinearGradientMode.Horizontal);
                e.Graphics.FillRectangle(grad, 12, 2, pnlHeader.Width - 24, 3);
            };
            this.Controls.Add(pnlHeader);

            var lblBrand = new Label
            {
                Text = "✦  BILL PAYMENT CENTER",
                Font = new Font("Segoe UI", 16.5F, FontStyle.Bold),
                ForeColor = CyanAccent,
                Location = new Point(24, 14),
                Size = new Size(380, 32),
                BackColor = Color.Transparent
            };
            pnlHeader.Controls.Add(lblBrand);

            lblSourceBadge = new Label
            {
                Text = "Loading account details...",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = InkSecondary,
                Location = new Point(24, 48),
                Size = new Size(640, 24),
                BackColor = Color.Transparent
            };
            pnlHeader.Controls.Add(lblSourceBadge);

            var lblBalTitle = new Label
            {
                Text = "AVAILABLE BALANCE",
                Font = new Font("Segoe UI", 8.2F, FontStyle.Bold),
                ForeColor = InkSecondary,
                Location = new Point(720, 14),
                Size = new Size(300, 18),
                TextAlign = ContentAlignment.TopRight,
                BackColor = Color.Transparent
            };
            pnlHeader.Controls.Add(lblBalTitle);

            lblBalanceAmount = new Label
            {
                Text = "0.00 EGP",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = EmeraldLive,
                Location = new Point(700, 34),
                Size = new Size(320, 34),
                TextAlign = ContentAlignment.TopRight,
                BackColor = Color.Transparent
            };
            pnlHeader.Controls.Add(lblBalanceAmount);
        }

        private void BuildModeSwitchBar()
        {
            pnlModeBar = new Panel
            {
                Location = new Point(28, 118),
                Size = new Size(1048, 56),
                BackColor = BgPanel
            };
            pnlModeBar.Paint += (s, e) =>
                DrawRoundedBox(e.Graphics, pnlModeBar.ClientRectangle, 14, BgPanel, BorderIdle, 1f);
            this.Controls.Add(pnlModeBar);

            btnModeDbBills = new Button
            {
                Text = "①  Pay Database Bills (Due Bills)",
                Location = new Point(18, 10),
                Size = new Size(496, 36),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnModeDbBills.FlatAppearance.BorderSize = 1;
            btnModeDbBills.Click += (s, e) => SetBillMode(customMode: false);
            pnlModeBar.Controls.Add(btnModeDbBills);

            btnModeCustomBill = new Button
            {
                Text = "②  Custom Bill Option (Specify Biller, Reference & Amount)",
                Location = new Point(534, 10),
                Size = new Size(496, 36),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnModeCustomBill.FlatAppearance.BorderSize = 1;
            btnModeCustomBill.Click += (s, e) => SetBillMode(customMode: true);
            pnlModeBar.Controls.Add(btnModeCustomBill);
        }

        private void SetBillMode(bool customMode)
        {
            _isCustomBillMode = customMode;

            btnModeDbBills.BackColor = !customMode ? Color.FromArgb(40, 56, 189, 248) : BgField;
            btnModeDbBills.ForeColor = !customMode ? CyanAccent : InkSecondary;
            btnModeDbBills.FlatAppearance.BorderColor = !customMode ? CyanAccent : BorderIdle;

            btnModeCustomBill.BackColor = customMode ? Color.FromArgb(45, 245, 185, 66) : BgField;
            btnModeCustomBill.ForeColor = customMode ? GoldHighlight : InkSecondary;
            btnModeCustomBill.FlatAppearance.BorderColor = customMode ? GoldPrimary : BorderIdle;

            lblPendingCaption.Visible = !customMode;
            cmbPendingBills.Visible = !customMode;

            txtBillerName.ReadOnly = !customMode;
            txtSubscriberRef.ReadOnly = !customMode;
            txtAmount.ReadOnly = !customMode;

            if (!customMode)
            {
                ApplySelectedUnpaidBill();
            }
            else
            {
                _selectedBillId = null;
                txtBillerName.Clear();
                txtSubscriberRef.Clear();
                txtAmount.Clear();
            }

            RefreshSummary();
        }

        private void BuildLeftBillForm()
        {
            pnlFormCard = new Panel
            {
                Location = new Point(28, 188),
                Size = new Size(645, 495),
                BackColor = BgPanel
            };
            pnlFormCard.Paint += (s, e) =>
                DrawRoundedBox(e.Graphics, pnlFormCard.ClientRectangle, 16, BgPanel, BorderIdle, 1.2f);
            this.Controls.Add(pnlFormCard);

            int x = 24;
            int y = 16;

            pnlFormCard.Controls.Add(MakeSectionLabel("Pay From Account:", x, y));
            y += 22;
            cmbSourceAccount = new ComboBox
            {
                Location = new Point(x, y),
                Size = new Size(597, 34),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = EmeraldLive,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            cmbSourceAccount.SelectedIndexChanged += (s, e) =>
            {
                OnSourceAccountChanged();
                RefreshSummary();
            };
            pnlFormCard.Controls.Add(cmbSourceAccount);
            y += 44;

            lblPendingCaption = MakeSectionLabel("Select Due Bill from Database:", x, y);
            pnlFormCard.Controls.Add(lblPendingCaption);
            y += 22;
            cmbPendingBills = new ComboBox
            {
                Location = new Point(x, y),
                Size = new Size(597, 34),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = GoldHighlight,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            cmbPendingBills.SelectedIndexChanged += (s, e) =>
            {
                if (!_isCustomBillMode)
                {
                    ApplySelectedUnpaidBill();
                    RefreshSummary();
                }
            };
            pnlFormCard.Controls.Add(cmbPendingBills);
            y += 44;

            lblBillerCaption = MakeSectionLabel("Biller / Service Name:", x, y);
            pnlFormCard.Controls.Add(lblBillerCaption);
            y += 22;
            txtBillerName = MakeInputBox(x, y, 597, "e.g. Electricity, Water, Internet, Gas");
            txtBillerName.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtBillerName);
            y += 42;

            lblSubscriberCaption = MakeSectionLabel("Subscriber / Meter / Reference Number:", x, y);
            pnlFormCard.Controls.Add(lblSubscriberCaption);
            y += 22;
            txtSubscriberRef = MakeInputBox(x, y, 597, "Enter subscriber or reference number");
            txtSubscriberRef.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtSubscriberRef);
            y += 42;

            lblAmountCaption = MakeSectionLabel("Bill Amount (EGP):", x, y);
            pnlFormCard.Controls.Add(lblAmountCaption);
            y += 22;
            txtAmount = MakeInputBox(x, y, 597, "0.00");
            txtAmount.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            txtAmount.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtAmount);
            y += 42;

            lblNoteCaption = MakeSectionLabel("Payment Note (Optional):", x, y);
            pnlFormCard.Controls.Add(lblNoteCaption);
            y += 22;
            txtNote = MakeInputBox(x, y, 597, "Optional reference or note");
            pnlFormCard.Controls.Add(txtNote);
            y += 40;

            lblErrorBanner = new Label
            {
                Location = new Point(x, y),
                Size = new Size(597, 26),
                ForeColor = RoseAlert,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            pnlFormCard.Controls.Add(lblErrorBanner);
        }

        private void BuildRightSummaryPanel()
        {
            pnlSummaryCard = new Panel
            {
                Location = new Point(691, 188),
                Size = new Size(385, 495),
                BackColor = BgPanel
            };
            pnlSummaryCard.Paint += (s, e) =>
                DrawRoundedBox(e.Graphics, pnlSummaryCard.ClientRectangle, 16, BgPanel, CyanAccent, 1.3f);
            this.Controls.Add(pnlSummaryCard);

            var lblSumHeader = new Label
            {
                Text = "Bill Payment Summary",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = CyanAccent,
                Location = new Point(24, 20),
                Size = new Size(330, 30),
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblSumHeader);

            lblSumAccount = AddSummaryLine("From Account:", "—", 68, EmeraldLive);
            lblSumBiller = AddSummaryLine("Biller:", "—", 112, InkPrimary);
            lblSumRef = AddSummaryLine("Subscriber Ref:", "—", 156, GoldHighlight);
            lblSumAmount = AddSummaryLine("Bill Amount:", "0.00 EGP", 200, GoldHighlight);
            lblSumAfter = AddSummaryLine("Balance After:", "0.00 EGP", 244, EmeraldLive);

            var lblInfo = new Label
            {
                Text = "Debits your selected account, removes paid database bills, and records the transaction.",
                Font = new Font("Segoe UI", 8.8F),
                ForeColor = InkSecondary,
                Location = new Point(24, 298),
                Size = new Size(336, 42),
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblInfo);

            btnPayNow = new Button
            {
                Text = "Confirm & Pay Bill",
                Location = new Point(24, 362),
                Size = new Size(336, 48),
                BackColor = EmeraldLive,
                ForeColor = Color.FromArgb(10, 20, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPayNow.FlatAppearance.BorderSize = 0;
            btnPayNow.Click += BtnPayNow_Click;
            pnlSummaryCard.Controls.Add(btnPayNow);

            btnBackDashboard = new Button
            {
                Text = "Back to Dashboard",
                Location = new Point(24, 424),
                Size = new Size(336, 42),
                BackColor = BgSurface,
                ForeColor = InkPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnBackDashboard.FlatAppearance.BorderColor = BorderIdle;
            btnBackDashboard.Click += (s, e) => this.Close();
            pnlSummaryCard.Controls.Add(btnBackDashboard);
        }

        private void LoadAccountSnapshot()
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                var accounts = db.Accounts
                    .AsNoTracking()
                    .Where(a => a.UserId == _currentUserId)
                    .OrderBy(a => a.AccountId)
                    .ToList();

                if (accounts.Count == 0)
                {
                    lblSourceBadge.Text = "No linked bank account found for this user.";
                    lblBalanceAmount.Text = "0.00 EGP";
                    cmbSourceAccount.DataSource = null;
                    btnPayNow.Enabled = false;
                    return;
                }

                _userAccounts = accounts.Select(a => new AccountOption
                {
                    AccountId = a.AccountId,
                    Balance = Convert.ToDecimal(a.Balance),
                    DisplayText = $"Account #{a.AccountId}  —  Balance: {a.Balance:N2} EGP"
                }).ToList();

                cmbSourceAccount.DataSource = null;
                cmbSourceAccount.DataSource = _userAccounts;
                cmbSourceAccount.DisplayMember = nameof(AccountOption.DisplayText);
                cmbSourceAccount.ValueMember = nameof(AccountOption.AccountId);

                btnPayNow.Enabled = true;
                OnSourceAccountChanged();
            }
            catch (Exception ex)
            {
                lblErrorBanner.Text = "Error loading accounts: " + ex.Message;
                btnPayNow.Enabled = false;
            }
        }

        private void LoadUnpaidBillsFromDb()
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                _unpaidBills = db.Bills
                    .AsNoTracking()
                    .Where(b => b.UserId == _currentUserId &&
                                (b.PaymentStatus == null || b.PaymentStatus.Trim().ToLower() != "paid"))
                    .OrderBy(b => b.BillId)
                    .ToList();

                cmbPendingBills.Items.Clear();

                if (_unpaidBills.Count == 0)
                {
                    cmbPendingBills.Items.Add("No unpaid bills found in database");
                    cmbPendingBills.SelectedIndex = 0;
                    _selectedBillId = null;
                    return;
                }

                foreach (var bill in _unpaidBills)
                {
                    string statusText = string.IsNullOrWhiteSpace(bill.PaymentStatus)
                        ? "Unpaid"
                        : bill.PaymentStatus.Trim();

                    cmbPendingBills.Items.Add(
                        $"Bill #{bill.BillId} | {bill.BillerName} ({bill.SubscriberNumber}) — {bill.Amount:N2} EGP [{statusText}]");
                }

                cmbPendingBills.SelectedIndex = 0;
                if (!_isCustomBillMode)
                {
                    ApplySelectedUnpaidBill();
                }
            }
            catch (Exception ex)
            {
                lblErrorBanner.Text = "Error loading bills: " + ex.Message;
            }
        }

        private void ApplySelectedUnpaidBill()
        {
            if (_unpaidBills.Count == 0 ||
                cmbPendingBills.SelectedIndex < 0 ||
                cmbPendingBills.SelectedIndex >= _unpaidBills.Count)
            {
                _selectedBillId = null;
                txtBillerName.Clear();
                txtSubscriberRef.Clear();
                txtAmount.Clear();
                return;
            }

            var bill = _unpaidBills[cmbPendingBills.SelectedIndex];
            _selectedBillId = bill.BillId;
            txtBillerName.Text = bill.BillerName;
            txtSubscriberRef.Text = bill.SubscriberNumber;
            txtAmount.Text = bill.Amount.ToString("0.##");
        }

        private void OnSourceAccountChanged()
        {
            if (cmbSourceAccount.SelectedItem is AccountOption selected)
            {
                _selectedSourceAccountId = selected.AccountId;
                _selectedSourceBalance = selected.Balance;
                lblSourceBadge.Text = $"Paying from Account #{_selectedSourceAccountId}  •  User #{_currentUserId}";
                lblBalanceAmount.Text = $"{_selectedSourceBalance:N2} EGP";
            }
        }

        private void RefreshSummary()
        {
            string biller = txtBillerName != null ? txtBillerName.Text.Trim() : string.Empty;
            string subRef = txtSubscriberRef != null ? txtSubscriberRef.Text.Trim() : string.Empty;

            lblSumAccount.Text = _selectedSourceAccountId > 0 ? $"Account #{_selectedSourceAccountId}" : "—";
            lblSumBiller.Text = string.IsNullOrWhiteSpace(biller) ? "—" : biller;
            lblSumRef.Text = string.IsNullOrWhiteSpace(subRef) ? "—" : subRef;

            if (txtAmount != null && decimal.TryParse(txtAmount.Text.Trim(), out decimal amt) && amt > 0)
            {
                decimal after = _selectedSourceBalance - amt;
                lblSumAmount.Text = $"{amt:N2} EGP";
                lblSumAfter.Text = $"{after:N2} EGP";
                lblSumAfter.ForeColor = after >= 0 ? EmeraldLive : RoseAlert;
            }
            else
            {
                lblSumAmount.Text = "0.00 EGP";
                lblSumAfter.Text = $"{_selectedSourceBalance:N2} EGP";
                lblSumAfter.ForeColor = EmeraldLive;
            }
        }

        private void BtnPayNow_Click(object sender, EventArgs e)
        {
            lblErrorBanner.Text = string.Empty;

            if (_selectedSourceAccountId <= 0)
            {
                lblErrorBanner.Text = "Please select a valid source account.";
                return;
            }

            if (!_isCustomBillMode && !_selectedBillId.HasValue)
            {
                lblErrorBanner.Text = "No unpaid bill selected. Switch to Custom Bill Option to enter a bill manually.";
                return;
            }

            string billerName = txtBillerName.Text.Trim();
            if (string.IsNullOrWhiteSpace(billerName))
            {
                lblErrorBanner.Text = "Please enter the biller name.";
                return;
            }

            string subscriberRef = txtSubscriberRef.Text.Trim();
            if (string.IsNullOrWhiteSpace(subscriberRef))
            {
                lblErrorBanner.Text = "Please enter the subscriber or reference number.";
                return;
            }

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount) || amount <= 0)
            {
                lblErrorBanner.Text = "Please enter a valid positive bill amount.";
                return;
            }

            if (amount > _selectedSourceBalance)
            {
                lblErrorBanner.Text = $"Insufficient balance ({_selectedSourceBalance:N2} EGP available).";
                return;
            }

            using (var confirm = new ConfirmCredentialsDialog($"Bill: {billerName} ({subscriberRef})", amount))
            {
                if (confirm.ShowDialog(this) != DialogResult.OK || !confirm.IsVerified)
                    return;
            }

            using var db = new OnlineBankingDbContext();
            db.Database.SetCommandTimeout(10);

            using var dbTx = db.Database.BeginTransaction();
            try
            {
                var senderAcc = db.Accounts.FirstOrDefault(a =>
                    a.AccountId == _selectedSourceAccountId && a.UserId == _currentUserId);

                if (senderAcc == null)
                {
                    dbTx.Rollback();
                    lblErrorBanner.Text = "Selected source account not found.";
                    return;
                }

                if (senderAcc.Balance < amount)
                {
                    dbTx.Rollback();
                    lblErrorBanner.Text = "Insufficient balance to complete bill payment.";
                    return;
                }

                senderAcc.Balance -= amount;

                if (_selectedBillId.HasValue)
                {
                    var billEntity = db.Bills.FirstOrDefault(b =>
                        b.BillId == _selectedBillId.Value && b.UserId == _currentUserId);

                    if (billEntity == null)
                    {
                        dbTx.Rollback();
                        lblErrorBanner.Text = "Selected bill record not found in database.";
                        return;
                    }

                    db.Bills.Remove(billEntity);
                }

                string notePart = string.IsNullOrWhiteSpace(txtNote.Text)
                    ? string.Empty
                    : $" - {txtNote.Text.Trim()}";

                string txType = $"Bill Paid: {billerName} ({subscriberRef}){notePart}";
                if (txType.Length > 100)
                    txType = txType[..100];

                var txRecord = new Transaction
                {
                    SourceAccountId = senderAcc.AccountId,
                    DestinationAccountId = null,
                    Amount = amount,
                    TransactionsType = txType,
                    TransactionsTime = DateTime.Now
                };

                db.Transactions.Add(txRecord);
                db.SaveChanges();
                dbTx.Commit();

                MessageBox.Show(
                    $"Bill Paid Successfully!\n\nBiller: {billerName}\nSubscriber Ref: {subscriberRef}\nAmount Paid: {amount:N2} EGP",
                    "Payment Confirmed", MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                try { dbTx.Rollback(); } catch { }

                string err = ex.InnerException?.InnerException?.Message
                             ?? ex.InnerException?.Message
                             ?? ex.Message;

                MessageBox.Show("Bill payment failed and rolled back:\n" + err,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Label MakeSectionLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(597, 20),
                ForeColor = InkSecondary,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        private TextBox MakeInputBox(int x, int y, int width, string placeholder)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 32),
                BackColor = BgField,
                ForeColor = InkPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                PlaceholderText = placeholder
            };
        }

        private Label AddSummaryLine(string caption, string valueText, int y, Color valueColor)
        {
            var lblCap = new Label
            {
                Text = caption,
                Location = new Point(24, y),
                Size = new Size(135, 28),
                ForeColor = InkSecondary,
                Font = new Font("Segoe UI", 9.5F),
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblCap);

            var lblVal = new Label
            {
                Text = valueText,
                Location = new Point(160, y),
                Size = new Size(200, 38),
                ForeColor = valueColor,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.TopRight,
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblVal);

            return lblVal;
        }

        private void DrawRoundedBox(Graphics g, Rectangle bounds, int radius, Color fill, Color border, float borderWidth)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2);

            using var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            using var sb = new SolidBrush(fill);
            g.FillPath(sb, path);

            using var pen = new Pen(border, borderWidth);
            g.DrawPath(pen, path);
        }
    }
}