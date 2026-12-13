using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OnlineBankingSystem // <-- عدّل الـ Namespace لاسم مشروعك
{
    public partial class UpgradePremiumForm : Form
    {
        public int SelectedDays { get; private set; } = 0;
        public decimal SelectedPrice { get; private set; } = 0m;
        public string SelectedPlanName { get; private set; } = string.Empty;

        private Panel pnlMonthly;
        private Panel pnlQuarterly;
        private Panel pnlSemiAnnual;
        private Panel pnlAnnual;

        private Label lblSelectedSummary;
        private Button btnConfirm;
        private Button btnCancel;

        // لوحة ألوان دهبي × عسلي × كناري (بدون أي لون أبيض باهت في الهيدر)
        private readonly Color BgCream = Color.FromArgb(255, 250, 232);
        private readonly Color AmberDeep = Color.FromArgb(146, 64, 14);
        private readonly Color HoneyGold = Color.FromArgb(217, 119, 6);
        private readonly Color CanaryBright = Color.FromArgb(250, 204, 21);
        private readonly Color CanarySoft = Color.FromArgb(254, 240, 138);
        private readonly Color CardDefaultBg = Color.FromArgb(255, 253, 245);
        private readonly Color CardSelectedBg = Color.FromArgb(254, 243, 199);
        private readonly Color TextDark = Color.FromArgb(41, 37, 36);
        private readonly Color TextMuted = Color.FromArgb(120, 113, 108);

        public UpgradePremiumForm()
        {
            InitializeLegendaryUI();
            // اختيار افتراضي للباقة السنوية (الأعلى توفيراً)
            SelectPlan(365, 864m, "Annual VIP Crown", "Save 40% (576 EGP off)");
        }

        private void InitializeLegendaryUI()
        {
            this.Text = "VIP Premium Membership — Upgrade Center";
            this.Size = new Size(840, 710);
            this.MinimumSize = new Size(840, 710);
            this.MaximumSize = new Size(840, 710);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = BgCream;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.DoubleBuffered = true;

            // 1. Top Banner (عسلي غامق × دهبي × كناري بدون أبيض)
            Panel pnlHeader = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(840, 132),
                BackColor = AmberDeep
            };
            pnlHeader.Paint += PnlHeader_Paint;
            this.Controls.Add(pnlHeader);

            // 2. قسم المزايا والسبب وراء قوة الاشتراك
            Label lblBenefitsHeader = new Label
            {
                Text = "✨  VIP Privileges & Why Longer Plans Save You More",
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = AmberDeep,
                Location = new Point(28, 146),
                Size = new Size(780, 24)
            };
            this.Controls.Add(lblBenefitsHeader);

            Panel pnlBenefitsBox = new Panel
            {
                Location = new Point(28, 174),
                Size = new Size(768, 116),
                BackColor = Color.FromArgb(254, 249, 224)
            };
            pnlBenefitsBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen borderPen = new Pen(HoneyGold, 1.5f))
                {
                    e.Graphics.DrawRectangle(borderPen, 0, 0, pnlBenefitsBox.Width - 1, pnlBenefitsBox.Height - 1);
                }
            };
            this.Controls.Add(pnlBenefitsBox);

            // عمود المزايا (يسار)
            AddBenefitLabel(pnlBenefitsBox, "⚡ Zero Transfer Fees: 0% commission on instant transfers", 14, 12);
            AddBenefitLabel(pnlBenefitsBox, "📈 +3.5% Bonus Yield: Higher returns on savings", 14, 44);
            AddBenefitLabel(pnlBenefitsBox, "💳 Higher Limits: Raised daily transfer & withdrawal caps", 14, 76);

            // عمود "ليه التوفير بيزيد؟" (يمين)
            AddBenefitLabel(pnlBenefitsBox, "💡 Why longer plans save more:", 395, 12, true);
            AddBenefitLabel(pnlBenefitsBox, "✔ Lower monthly billing & processing overhead", 395, 44);
            AddBenefitLabel(pnlBenefitsBox, "✔ Locked-in rate + extra loyalty discount tiers", 395, 76);

            // 3. عنوان اختيار الخطط (4 خطط: شهري - ربع سنوي - نص سنوي - سنوي)
            Label lblPlansTitle = new Label
            {
                Text = "Select Your Subscription Plan (Base Rate: 120 EGP / Month):",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = TextDark,
                Location = new Point(28, 304),
                Size = new Size(780, 24)
            };
            this.Controls.Add(lblPlansTitle);

            int cardWidth = 374;
            int cardHeight = 132;
            int leftColX = 28;
            int rightColX = 422;
            int topRowY = 334;
            int bottomRowY = 478;

            // خطة 1: شهرية (30 يوم) — بدون خصم (120 EGP)
            pnlMonthly = CreatePlanCard(
                location: new Point(leftColX, topRowY),
                width: cardWidth,
                height: cardHeight,
                planTitle: "1. Monthly Gold (30 Days)",
                priceText: "120 EGP",
                effectiveText: "120 EGP / mo",
                discountBadge: "STANDARD",
                discountColor: HoneyGold,
                savingsReason: "No discount • Full flexibility month-to-month",
                onSelect: () => SelectPlan(30, 120m, "Monthly Gold", "Standard rate (no discount)")
            );
            this.Controls.Add(pnlMonthly);

            // خطة 2: ربع سنوية (90 يوم) — خصم 15% (بدل 360 -> 306 EGP، توفير 54 EGP)
            pnlQuarterly = CreatePlanCard(
                location: new Point(rightColX, topRowY),
                width: cardWidth,
                height: cardHeight,
                planTitle: "2. Quarterly Honey (90 Days)",
                priceText: "306 EGP",
                effectiveText: "102 EGP / mo",
                discountBadge: "SAVE 15% • -54 EGP",
                discountColor: AmberDeep,
                savingsReason: "Saves 54 EGP vs monthly • 3-month commitment reward",
                onSelect: () => SelectPlan(90, 306m, "Quarterly Honey", "Save 15% (54 EGP off)")
            );
            this.Controls.Add(pnlQuarterly);

            // خطة 3: نصف سنوية (180 يوم) — خصم 25% (بدل 720 -> 540 EGP، توفير 180 EGP)
            pnlSemiAnnual = CreatePlanCard(
                location: new Point(leftColX, bottomRowY),
                width: cardWidth,
                height: cardHeight,
                planTitle: "3. Semi-Annual Canary (180 Days)",
                priceText: "540 EGP",
                effectiveText: "90 EGP / mo",
                discountBadge: "SAVE 25% • -180 EGP",
                discountColor: AmberDeep,
                savingsReason: "Saves 180 EGP vs monthly • Half-year priority rate",
                onSelect: () => SelectPlan(180, 540m, "Semi-Annual Canary", "Save 25% (180 EGP off)")
            );
            this.Controls.Add(pnlSemiAnnual);

            // خطة 4: سنوية (365 يوم) — خصم 40% (بدل 1440 -> 864 EGP، توفير 576 EGP)
            pnlAnnual = CreatePlanCard(
                location: new Point(rightColX, bottomRowY),
                width: cardWidth,
                height: cardHeight,
                planTitle: "4. Annual VIP Crown (365 Days)",
                priceText: "864 EGP",
                effectiveText: "72 EGP / mo",
                discountBadge: "BEST DEAL • SAVE 40%",
                discountColor: Color.FromArgb(120, 53, 15),
                savingsReason: "Saves 576 EGP/yr • Lowest monthly cost & max perks",
                onSelect: () => SelectPlan(365, 864m, "Annual VIP Crown", "Save 40% (576 EGP off)")
            );
            this.Controls.Add(pnlAnnual);

            // 4. الشريط السفلي الثابت (ملخص الاختيار + أزرار التأكيد والإلغاء)
            lblSelectedSummary = new Label
            {
                Text = "Selected: Annual VIP Crown — 864 EGP (Save 40% / 576 EGP off)",
                Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
                ForeColor = AmberDeep,
                Location = new Point(28, 624),
                Size = new Size(515, 24)
            };
            this.Controls.Add(lblSelectedSummary);

            btnCancel = new Button
            {
                Text = "Cancel",
                Size = new Size(105, 36),
                Location = new Point(552, 618),
                FlatStyle = FlatStyle.Flat,
                BackColor = CanarySoft,
                ForeColor = TextDark,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderColor = HoneyGold;
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            btnConfirm = new Button
            {
                Text = "Confirm Upgrade  ➔",
                Size = new Size(138, 36),
                Location = new Point(665, 618),
                FlatStyle = FlatStyle.Flat,
                BackColor = HoneyGold,
                ForeColor = CanarySoft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            btnConfirm.Click += BtnContinue_Click;
            this.Controls.Add(btnConfirm);
        }

        private void AddBenefitLabel(Panel parent, string text, int x, int y, bool bold = false)
        {
            Label lbl = new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(355, 24),
                ForeColor = bold ? AmberDeep : TextDark,
                Font = new Font("Segoe UI", 9F, bold ? FontStyle.Bold : FontStyle.Regular)
            };
            parent.Controls.Add(lbl);
        }

        private Panel CreatePlanCard(
            Point location,
            int width,
            int height,
            string planTitle,
            string priceText,
            string effectiveText,
            string discountBadge,
            Color discountColor,
            string savingsReason,
            Action onSelect)
        {
            Panel card = new Panel
            {
                Location = location,
                Size = new Size(width, height),
                BackColor = CardDefaultBg,
                Cursor = Cursors.Hand,
                Tag = false
            };

            card.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool selected = (bool)card.Tag;

                Color borderClr = selected ? AmberDeep : HoneyGold;
                int thickness = selected ? 3 : 1;

                using (Pen pen = new Pen(borderClr, thickness))
                {
                    g.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                }
            };

            // عنوان الخطة
            Label lblTitle = new Label
            {
                Text = planTitle,
                Location = new Point(14, 12),
                Size = new Size(215, 22),
                ForeColor = TextDark,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            // شارة الخصم / التوفير على اليمين
            Label lblBadge = new Label
            {
                Text = discountBadge,
                Location = new Point(width - 142, 12),
                Size = new Size(128, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = CanaryBright,
                ForeColor = discountColor,
                Font = new Font("Segoe UI", 7.8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            // السعر الإجمالي + السعر الشهري المكافئ
            Label lblPrice = new Label
            {
                Text = priceText,
                Location = new Point(14, 42),
                Size = new Size(135, 34),
                ForeColor = AmberDeep,
                Font = new Font("Segoe UI", 15.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            Label lblPerMonth = new Label
            {
                Text = $"({effectiveText})",
                Location = new Point(152, 52),
                Size = new Size(195, 22),
                ForeColor = HoneyGold,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            // سبب التوفير والوصف في أسفل الكارت
            Label lblReason = new Label
            {
                Text = savingsReason,
                Location = new Point(14, 88),
                Size = new Size(width - 28, 32),
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                Cursor = Cursors.Hand
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblBadge);
            card.Controls.Add(lblPrice);
            card.Controls.Add(lblPerMonth);
            card.Controls.Add(lblReason);

            card.Click += (s, e) => onSelect();
            foreach (Control c in card.Controls)
            {
                c.Click += (s, e) => onSelect();
            }

            return card;
        }

        private void SelectPlan(int days, decimal price, string planName, string discountSummary)
        {
            SelectedDays = days;
            SelectedPrice = price;
            SelectedPlanName = planName;

            SetCardState(pnlMonthly, days == 30);
            SetCardState(pnlQuarterly, days == 90);
            SetCardState(pnlSemiAnnual, days == 180);
            SetCardState(pnlAnnual, days == 365);

            lblSelectedSummary.Text = $"Selected: {planName} — {price:N0} EGP ({discountSummary})";
        }

        private void SetCardState(Panel card, bool isSelected)
        {
            card.Tag = isSelected;
            card.BackColor = isSelected ? CardSelectedBg : CardDefaultBg;
            card.Invalidate();
        }


        // تعريف الخطط الثلاث: Plus / Pro / Premium
        // 1) Plus (30 Days - Monthly): 120 EGP (Standard rate)
        // 2) Pro (90 Days - Quarterly): 306 EGP (Save 15% - 54 EGP off)
        // 3) Premium (365 Days - Annual): 864 EGP (Save 40% - 576 EGP off)

        // تعريف الخطط الثلاث: Plus / Pro / Premium
        // 1) Plus (30 Days - Monthly): 120 EGP (Standard rate)
        // 2) Pro (90 Days - Quarterly): 306 EGP (Save 15% - 54 EGP off)
        // 3) Premium (365 Days - Annual): 864 EGP (Save 40% - 576 EGP off)

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            if (SelectedDays <= 0)
            {
                MessageBox.Show("Please select a plan first.", "Plan Required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var authDialog = new ConfirmCredentialsDialog(SelectedPlanName, SelectedPrice))
            {
                if (authDialog.ShowDialog(this) == DialogResult.OK && authDialog.IsVerified)
                {
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
        }
        // بانر علوي دهبي × عسلي × كناري بدون أي لون أبيض
        private void PnlHeader_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, ((Panel)sender).Width, ((Panel)sender).Height);
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                rect,
                Color.FromArgb(120, 53, 15),   // عسلي محروق غني
                Color.FromArgb(217, 119, 6),  // دهبي عسلي
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(bgBrush, rect);
            }

            // هالات دائرية كنارية دافئة في الخلفية
            using (SolidBrush halo1 = new SolidBrush(Color.FromArgb(45, 250, 204, 21)))
            using (SolidBrush halo2 = new SolidBrush(Color.FromArgb(30, 254, 240, 138)))
            {
                g.FillEllipse(halo1, rect.Width - 220, -45, 230, 230);
                g.FillEllipse(halo2, rect.Width - 140, 25, 140, 140);
            }

            // شارة أيقونة التاج الذهبي-الكناري على اليمين
            int circleSize = 86;
            int circleX = rect.Width - 132;
            int circleY = 23;

            using (SolidBrush circleBg = new SolidBrush(CanaryBright))
            using (Pen circleRing = new Pen(CanarySoft, 3f))
            {
                g.FillEllipse(circleBg, circleX, circleY, circleSize, circleSize);
                g.DrawEllipse(circleRing, circleX, circleY, circleSize, circleSize);
            }

            Point[] crown =
            {
                new Point(circleX + 20, circleY + 58),
                new Point(circleX + 16, circleY + 33),
                new Point(circleX + 31, circleY + 45),
                new Point(circleX + 43, circleY + 26),
                new Point(circleX + 55, circleY + 45),
                new Point(circleX + 70, circleY + 33),
                new Point(circleX + 66, circleY + 58)
            };
            using (SolidBrush crownBrush = new SolidBrush(AmberDeep))
            {
                g.FillPolygon(crownBrush, crown);
            }

            // النصوص داخل البانر بلون كناري فاتح ودهبي بدل الأبيض
            using (Font titleFont = new Font("Segoe UI", 18.5F, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 9.8F, FontStyle.Regular))
            using (SolidBrush titleBrush = new SolidBrush(Color.FromArgb(254, 240, 138)))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(253, 230, 138)))
            {
                g.DrawString("GOLD & HONEY VIP MEMBERSHIP", titleFont, titleBrush, new PointF(28, 28));
                g.DrawString("Flexible plans from 30 to 365 days — lock in lower monthly rates & zero transfer fees.",
                    subFont, subBrush, new PointF(28, 72));
            }
        }
    }
}