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
    public partial class TransferMoneyForm : Form
    {
        private const decimal StandardFeeRate = 0.015m; // 1.5% للعميل Standard (0% للـ Premium)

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
        private bool _isActivePremium = false;
        private List<AccountOption> _userAccounts = new List<AccountOption>();

        private class AccountOption
        {
            public int AccountId { get; set; }
            public decimal Balance { get; set; }
            public string DisplayText { get; set; } = string.Empty;
            public override string ToString() => DisplayText;
        }

        private Panel pnlHeader;
        private Panel pnlQuickModes;
        private Panel pnlFormCard;
        private Panel pnlSummaryCard;

        private Button[] modeButtons;
        private int activeModeIndex = 0;

        private Label lblSourceBadge;
        private Label lblBalanceAmount;
        private Label lblRemainingAfter;

        private Label lblFromCaption;
        private ComboBox cmbSourceAccount;

        private Label lblOfficialCaption;
        private ComboBox cmbOfficialPreset;

        private Label lblAccountCaption;
        private TextBox txtDestinationAccount;

        private Label lblRecipientCaption;
        private TextBox txtRecipientName;

        private Label lblAmountCaption;
        private TextBox txtAmount;
        private Panel pnlQuickChips;

        private Label lblNoteCaption;
        private TextBox txtNote;

        private Label lblErrorBanner;
        private Button btnSendNow;
        private Button btnBackDashboard;

        private Label lblSumFrom;
        private Label lblSumMode;
        private Label lblSumDest;
        private Label lblSumAmount;
        private Label lblSumFee;
        private Label lblSumAfter;

        public TransferMoneyForm(int currentUserId)
        {
            _currentUserId = currentUserId;
            ConfigureWindow();
            BuildTopHeader();
            BuildModeSelectorBar();
            BuildLeftTransferForm();
            BuildRightSummaryPanel();
            RelayoutFormFields();
            LoadUserTierStatus();
            LoadAccountSnapshot();
            RefreshSummary();
        }

        private void ConfigureWindow()
        {
            this.Text = "Nexus Transfer Studio — Personal, Saving/Current & Official Payments";
            this.Size = new Size(1120, 760);
            this.MinimumSize = new Size(1080, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.BackColor = BgCanvas;
            this.DoubleBuffered = true;
            this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        }

        private void LoadUserTierStatus()
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(8);

                var user = db.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.UserId == _currentUserId);

                _isActivePremium = user != null
                                   && user.IsPremium == true
                                   && user.PremiumExpiryDate.HasValue
                                   && user.PremiumExpiryDate.Value > DateTime.Now;
            }
            catch
            {
                _isActivePremium = false;
            }
        }

        private decimal CalculateFee(decimal amount)
        {
            if (amount <= 0 || _isActivePremium)
                return 0m;

            return Math.Round(amount * StandardFeeRate, 2);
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
                    GoldPrimary, CyanAccent, LinearGradientMode.Horizontal);
                e.Graphics.FillRectangle(grad, 12, 2, pnlHeader.Width - 24, 3);
            };
            this.Controls.Add(pnlHeader);

            var lblBrand = new Label
            {
                Text = "✦  TRANSFER STUDIO",
                Font = new Font("Segoe UI", 16.5F, FontStyle.Bold),
                ForeColor = GoldPrimary,
                Location = new Point(24, 14),
                Size = new Size(340, 32),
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
                Text = "SELECTED ACCOUNT BALANCE",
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

        private void BuildModeSelectorBar()
        {
            pnlQuickModes = new Panel
            {
                Location = new Point(28, 118),
                Size = new Size(1048, 56),
                BackColor = BgPanel
            };
            pnlQuickModes.Paint += (s, e) => DrawRoundedBox(e.Graphics, pnlQuickModes.ClientRectangle, 14, BgPanel, BorderIdle, 1f);
            this.Controls.Add(pnlQuickModes);

            string[] modes =
            {
                "①  Individual / Friend Transfer",
                "②  Official / Government / Utilities",
                "③  Merchant & Institutional Transfer"
            };

            modeButtons = new Button[modes.Length];
            int btnWidth = 324;
            int gap = 18;
            int startX = 18;

            for (int i = 0; i < modes.Length; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Text = modes[i],
                    Location = new Point(startX + (i * (btnWidth + gap)), 10),
                    Size = new Size(btnWidth, 36),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 1;
                b.Click += (s, e) => SelectMode(idx);
                modeButtons[i] = b;
                pnlQuickModes.Controls.Add(b);
            }

            ApplyModeButtonStyles();
        }

        private void SelectMode(int index)
        {
            activeModeIndex = index;
            ApplyModeButtonStyles();

            if (index == 1)
            {
                ApplyOfficialSelection();
            }
            else if (index == 0)
            {
                txtDestinationAccount.Clear();
                txtRecipientName.Clear();
            }

            RelayoutFormFields();
            RefreshSummary();
        }

        private void ApplyModeButtonStyles()
        {
            for (int i = 0; i < modeButtons.Length; i++)
            {
                bool active = (i == activeModeIndex);
                modeButtons[i].BackColor = active ? Color.FromArgb(45, 245, 185, 66) : BgField;
                modeButtons[i].ForeColor = active ? GoldHighlight : InkSecondary;
                modeButtons[i].FlatAppearance.BorderColor = active ? GoldPrimary : BorderIdle;
            }
        }

        private void BuildLeftTransferForm()
        {
            pnlFormCard = new Panel
            {
                Location = new Point(28, 188),
                Size = new Size(645, 518),
                BackColor = BgPanel
            };
            pnlFormCard.Paint += (s, e) => DrawRoundedBox(e.Graphics, pnlFormCard.ClientRectangle, 16, BgPanel, BorderIdle, 1.2f);
            this.Controls.Add(pnlFormCard);

            lblFromCaption = MakeSectionLabel("Pay From Account (Choose Saving / Current / Any Account):");
            pnlFormCard.Controls.Add(lblFromCaption);

            cmbSourceAccount = new ComboBox
            {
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

            lblOfficialCaption = MakeSectionLabel("Official / Government / Utility Service:");
            pnlFormCard.Controls.Add(lblOfficialCaption);

            cmbOfficialPreset = new ComboBox
            {
                Size = new Size(597, 34),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgField,
                ForeColor = GoldHighlight,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F)
            };
            cmbOfficialPreset.Items.AddRange(new object[]
            {
                "Electricity & Power Authority — Acc #1001",
                "Water & Sanitation Authority — Acc #1002",
                "Telecom & Fiber Internet — Acc #1003",
                "Tax & Government Services — Acc #1004",
                "University & Academic Fees — Acc #1005"
            });
            cmbOfficialPreset.SelectedIndex = 0;
            cmbOfficialPreset.SelectedIndexChanged += (s, e) =>
            {
                ApplyOfficialSelection();
                RefreshSummary();
            };
            pnlFormCard.Controls.Add(cmbOfficialPreset);

            lblAccountCaption = MakeSectionLabel("Destination Account ID:");
            pnlFormCard.Controls.Add(lblAccountCaption);

            txtDestinationAccount = MakeInputBox(597, "Enter recipient or official entity Account ID (e.g. 2 or 1001)");
            txtDestinationAccount.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtDestinationAccount);

            lblRecipientCaption = MakeSectionLabel("Recipient / Entity Name (Optional):");
            pnlFormCard.Controls.Add(lblRecipientCaption);

            txtRecipientName = MakeInputBox(597, "Full name of person, company, or official body");
            txtRecipientName.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtRecipientName);

            lblAmountCaption = MakeSectionLabel("Transfer Amount (EGP):");
            pnlFormCard.Controls.Add(lblAmountCaption);

            txtAmount = MakeInputBox(597, "0.00");
            txtAmount.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            txtAmount.TextChanged += (s, e) => RefreshSummary();
            pnlFormCard.Controls.Add(txtAmount);

            pnlQuickChips = new Panel
            {
                Size = new Size(597, 34),
                BackColor = Color.Transparent
            };
            pnlFormCard.Controls.Add(pnlQuickChips);

            int[] chips = { 100, 250, 500, 1000, 2500, 5000 };
            int chipX = 0;
            foreach (int val in chips)
            {
                var chip = new Button
                {
                    Text = $"+{val}",
                    Location = new Point(chipX, 2),
                    Size = new Size(92, 30),
                    BackColor = BgSurface,
                    ForeColor = CyanAccent,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                chip.FlatAppearance.BorderColor = BorderIdle;
                chip.Click += (s, e) =>
                {
                    decimal cur = decimal.TryParse(txtAmount.Text.Trim(), out decimal d) ? d : 0m;
                    txtAmount.Text = (cur + val).ToString("0.##");
                };
                pnlQuickChips.Controls.Add(chip);
                chipX += 101;
            }

            lblNoteCaption = MakeSectionLabel("Payment Note / Reference Code (Optional):");
            pnlFormCard.Controls.Add(lblNoteCaption);

            txtNote = MakeInputBox(597, "Invoice number, bill period, or transfer reason");
            pnlFormCard.Controls.Add(txtNote);

            lblErrorBanner = new Label
            {
                Size = new Size(597, 26),
                ForeColor = RoseAlert,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                BackColor = Color.Transparent
            };
            pnlFormCard.Controls.Add(lblErrorBanner);
        }

        private void RelayoutFormFields()
        {
            bool showOfficial = (activeModeIndex == 1);
            int leftMargin = 24;
            int y = 16;

            lblFromCaption.Location = new Point(leftMargin, y);
            y += 22;
            cmbSourceAccount.Location = new Point(leftMargin, y);
            y += 42;

            lblOfficialCaption.Visible = showOfficial;
            cmbOfficialPreset.Visible = showOfficial;

            if (showOfficial)
            {
                lblOfficialCaption.Location = new Point(leftMargin, y);
                y += 22;
                cmbOfficialPreset.Location = new Point(leftMargin, y);
                y += 42;
            }

            lblAccountCaption.Location = new Point(leftMargin, y);
            y += 22;
            txtDestinationAccount.Location = new Point(leftMargin, y);
            y += 40;

            lblRecipientCaption.Location = new Point(leftMargin, y);
            y += 22;
            txtRecipientName.Location = new Point(leftMargin, y);
            y += 40;

            lblAmountCaption.Location = new Point(leftMargin, y);
            y += 22;
            txtAmount.Location = new Point(leftMargin, y);
            y += 38;

            pnlQuickChips.Location = new Point(leftMargin, y);
            y += 40;

            lblNoteCaption.Location = new Point(leftMargin, y);
            y += 22;
            txtNote.Location = new Point(leftMargin, y);
            y += 38;

            lblErrorBanner.Location = new Point(leftMargin, y);
        }

        private void BuildRightSummaryPanel()
        {
            pnlSummaryCard = new Panel
            {
                Location = new Point(691, 188),
                Size = new Size(385, 518),
                BackColor = BgPanel
            };
            pnlSummaryCard.Paint += (s, e) => DrawRoundedBox(e.Graphics, pnlSummaryCard.ClientRectangle, 16, BgPanel, GoldPrimary, 1.3f);
            this.Controls.Add(pnlSummaryCard);

            var lblSumHeader = new Label
            {
                Text = "Live Transfer Summary",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = GoldPrimary,
                Location = new Point(24, 18),
                Size = new Size(330, 28),
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblSumHeader);

            lblSumFrom = AddSummaryLine("From Account:", "—", 54, EmeraldLive);
            lblSumMode = AddSummaryLine("Channel:", "Individual / Friend", 92, InkPrimary);
            lblSumDest = AddSummaryLine("Destination:", "—", 130, InkPrimary);
            lblSumAmount = AddSummaryLine("Transfer Amount:", "0.00 EGP", 168, GoldHighlight);
            lblSumFee = AddSummaryLine("Transfer Fee:", "0.00 EGP", 206, CyanAccent);
            lblSumAfter = AddSummaryLine("Balance After:", "0.00 EGP", 244, EmeraldLive);

            lblRemainingAfter = new Label
            {
                Text = "Standard applies a percentage fee; active Premium members pay 0.00 EGP fee.",
                Font = new Font("Segoe UI", 8.8F),
                ForeColor = InkSecondary,
                Location = new Point(24, 292),
                Size = new Size(336, 44),
                BackColor = Color.Transparent
            };
            pnlSummaryCard.Controls.Add(lblRemainingAfter);

            btnSendNow = new Button
            {
                Text = "Confirm & Send Money",
                Location = new Point(24, 356),
                Size = new Size(336, 48),
                BackColor = GoldPrimary,
                ForeColor = Color.FromArgb(20, 20, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSendNow.FlatAppearance.BorderSize = 0;
            btnSendNow.Click += BtnSendNow_Click;
            pnlSummaryCard.Controls.Add(btnSendNow);

            btnBackDashboard = new Button
            {
                Text = "Back to Dashboard",
                Location = new Point(24, 418),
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

        private void ApplyOfficialSelection()
        {
            if (cmbOfficialPreset.SelectedItem == null) return;
            string itemText = cmbOfficialPreset.SelectedItem.ToString() ?? string.Empty;

            int hashPos = itemText.LastIndexOf('#');
            if (hashPos >= 0)
            {
                string digits = new string(itemText.Substring(hashPos + 1).Where(char.IsDigit).ToArray());
                if (!string.IsNullOrEmpty(digits))
                    txtDestinationAccount.Text = digits;
            }

            int dashPos = itemText.IndexOf('—');
            txtRecipientName.Text = dashPos > 0 ? itemText.Substring(0, dashPos).Trim() : itemText;
        }

        private void LoadAccountSnapshot(int? preferredAccountId = null)
        {
            try
            {
                using var db = new OnlineBankingDbContext();
                db.Database.SetCommandTimeout(10);

                var accounts = db.Accounts
                    .AsNoTracking()
                    .Where(a => a.UserId == _currentUserId)
                    .ToList();

                if (accounts.Count == 0)
                {
                    lblSourceBadge.Text = "No linked bank account found for this user.";
                    lblBalanceAmount.Text = "0.00 EGP";
                    cmbSourceAccount.DataSource = null;
                    btnSendNow.Enabled = false;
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

                if (preferredAccountId.HasValue)
                {
                    var target = _userAccounts.FirstOrDefault(x => x.AccountId == preferredAccountId.Value);
                    if (target != null)
                        cmbSourceAccount.SelectedItem = target;
                }

                btnSendNow.Enabled = true;
                OnSourceAccountChanged();
            }
            catch (Exception ex)
            {
                lblErrorBanner.Text = "Error loading accounts: " + ex.Message;
                btnSendNow.Enabled = false;
            }
        }

        private void OnSourceAccountChanged()
        {
            if (cmbSourceAccount.SelectedItem is AccountOption selected)
            {
                _selectedSourceAccountId = selected.AccountId;
                _selectedSourceBalance = selected.Balance;
                string tierLabel = _isActivePremium ? "PREMIUM (0% Fee)" : $"STANDARD ({StandardFeeRate * 100:0.##}% Fee)";

                lblSourceBadge.Text = $"Source #{_selectedSourceAccountId}  •  {tierLabel}  •  {_userAccounts.Count} Account(s)";
                lblBalanceAmount.Text = $"{_selectedSourceBalance:N2} EGP";
            }
        }

        private string GetModeTitle()
        {
            if (activeModeIndex == 1)
                return "Official / Utility";
            if (activeModeIndex == 2)
                return "Merchant / Institution";
            return "Individual / Friend";
        }

        private void RefreshSummary()
        {
            string modeTitle = GetModeTitle();
            string accText = txtDestinationAccount.Text.Trim();
            string recText = txtRecipientName.Text.Trim();

            lblSumFrom.Text = _selectedSourceAccountId > 0 ? $"Account #{_selectedSourceAccountId}" : "—";
            lblSumMode.Text = modeTitle;
            lblSumDest.Text = string.IsNullOrWhiteSpace(recText)
                ? (string.IsNullOrWhiteSpace(accText) ? "—" : $"Account #{accText}")
                : $"{recText} (#{(string.IsNullOrWhiteSpace(accText) ? "?" : accText)})";

            if (decimal.TryParse(txtAmount.Text.Trim(), out decimal amt) && amt > 0)
            {
                decimal fee = CalculateFee(amt);
                decimal totalDebit = amt + fee;
                decimal after = _selectedSourceBalance - totalDebit;

                lblSumAmount.Text = $"{amt:N2} EGP";
                lblSumFee.Text = _isActivePremium ? "0.00 EGP (Premium)" : $"{fee:N2} EGP";
                lblSumFee.ForeColor = _isActivePremium ? EmeraldLive : CyanAccent;
                lblSumAfter.Text = $"{after:N2} EGP";
                lblSumAfter.ForeColor = after >= 0 ? EmeraldLive : RoseAlert;
            }
            else
            {
                lblSumAmount.Text = "0.00 EGP";
                lblSumFee.Text = _isActivePremium ? "0.00 EGP (Premium)" : "0.00 EGP";
                lblSumFee.ForeColor = _isActivePremium ? EmeraldLive : CyanAccent;
                lblSumAfter.Text = $"{_selectedSourceBalance:N2} EGP";
                lblSumAfter.ForeColor = EmeraldLive;
            }
        }

        private void BtnSendNow_Click(object? sender, EventArgs e)
        {
            lblErrorBanner.Text = string.Empty;
            LoadUserTierStatus();

            if (_selectedSourceAccountId <= 0)
            {
                lblErrorBanner.Text = "Please select a valid source account.";
                return;
            }

            if (!int.TryParse(txtDestinationAccount.Text.Trim(), out int destAccountId) || destAccountId <= 0)
            {
                lblErrorBanner.Text = "Please enter a valid numeric destination account ID.";
                return;
            }

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount) || amount <= 0)
            {
                lblErrorBanner.Text = "Please enter a valid positive transfer amount.";
                return;
            }

            if (destAccountId == _selectedSourceAccountId)
            {
                lblErrorBanner.Text = "Cannot transfer funds to the same selected source account.";
                return;
            }

            decimal fee = CalculateFee(amount);
            decimal totalDebit = amount + fee;

            if (totalDebit > _selectedSourceBalance)
            {
                lblErrorBanner.Text = $"Insufficient balance ({_selectedSourceBalance:N2} EGP available; {totalDebit:N2} EGP needed including fee).";
                return;
            }

            string authLabel = string.IsNullOrWhiteSpace(txtRecipientName.Text)
                ? $"Transfer from #{_selectedSourceAccountId} to #{destAccountId}"
                : $"Transfer to {txtRecipientName.Text.Trim()}";

            using (var confirm = new ConfirmCredentialsDialog(authLabel, totalDebit))
            {
                if (confirm.ShowDialog(this) != DialogResult.OK || !confirm.IsVerified)
                    return;
            }

            using var db = new OnlineBankingDbContext();
            db.Database.SetCommandTimeout(10);
            using var dbTx = db.Database.BeginTransaction();
            try
            {
                var userEntity = db.Users.AsNoTracking().FirstOrDefault(u => u.UserId == _currentUserId);
                bool isPremNow = userEntity != null
                                 && userEntity.IsPremium == true
                                 && userEntity.PremiumExpiryDate.HasValue
                                 && userEntity.PremiumExpiryDate.Value > DateTime.Now;

                decimal finalFee = isPremNow ? 0m : Math.Round(amount * StandardFeeRate, 2);
                decimal finalDebit = amount + finalFee;

                var senderAcc = db.Accounts.FirstOrDefault(a => a.AccountId == _selectedSourceAccountId && a.UserId == _currentUserId);
                var receiverAcc = db.Accounts.FirstOrDefault(a => a.AccountId == destAccountId);

                if (senderAcc == null)
                {
                    dbTx.Rollback();
                    lblErrorBanner.Text = "Selected source account not found.";
                    return;
                }

                if (receiverAcc == null)
                {
                    dbTx.Rollback();
                    lblErrorBanner.Text = $"Destination account #{destAccountId} does not exist.";
                    return;
                }

                if (senderAcc.Balance < finalDebit)
                {
                    dbTx.Rollback();
                    lblErrorBanner.Text = "Insufficient balance to complete transfer and fees.";
                    return;
                }

                senderAcc.Balance -= finalDebit;
                receiverAcc.Balance += amount;

                string tag = activeModeIndex == 1 ? "Official" : (activeModeIndex == 2 ? "Merchant" : "Transfer");
                string feeTag = isPremNow ? " [NoFee]" : $" [Fee:{finalFee:0.##}]";
                string notePart = string.IsNullOrWhiteSpace(txtNote.Text) ? "" : $" - {txtNote.Text.Trim()}";
                string txType = $"{tag} #{senderAcc.AccountId}->{destAccountId}{feeTag}{notePart}";
                if (txType.Length > 100)
                    txType = txType[..100];

                var txRecord = new Transaction
                {
                    SourceAccountId = senderAcc.AccountId,
                    DestinationAccountId = receiverAcc.AccountId,
                    Amount = amount,
                    TransactionsType = txType,
                    TransactionsTime = DateTime.Now
                };

                db.Transactions.Add(txRecord);
                db.SaveChanges();
                dbTx.Commit();

                int keepAccountId = _selectedSourceAccountId;
                _isActivePremium = isPremNow;
                LoadAccountSnapshot(keepAccountId);

                if (activeModeIndex != 1)
                {
                    txtDestinationAccount.Clear();
                    txtRecipientName.Clear();
                }
                txtAmount.Clear();
                txtNote.Clear();
                RefreshSummary();

                MessageBox.Show(
                    $"Transferred {amount:N2} EGP (Fee: {finalFee:N2} EGP) from Account #{senderAcc.AccountId} to Account #{receiverAcc.AccountId}!",
                    "Transfer Completed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                try { dbTx.Rollback(); } catch { }
                string err = ex.InnerException?.InnerException?.Message
                             ?? ex.InnerException?.Message
                             ?? ex.Message;
                MessageBox.Show("Transfer failed and rolled back:\n" + err,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Label MakeSectionLabel(string text)
        {
            return new Label
            {
                Text = text,
                Size = new Size(597, 20),
                ForeColor = InkSecondary,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                BackColor = Color.Transparent
            };
        }

        private TextBox MakeInputBox(int width, string placeholder)
        {
            return new TextBox
            {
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
                Size = new Size(200, 34),
                ForeColor = valueColor,
                Font = new Font("Segoe UI", 9.6F, FontStyle.Bold),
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