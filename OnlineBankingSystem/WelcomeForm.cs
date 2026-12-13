using Microsoft.EntityFrameworkCore;
using NexusBank;
using OnlineBankingSystem.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public partial class WelcomeForm : Form
    {
        // --- عدّل اسم التيم واسم المشروع من هنا براحتك ---
        private readonly string TeamName = "ALPHA TEAM"; // <-- اكتب اسم التيم هنا
        private readonly string ProjectTitle = "NEXUS ONLINE BANKING";
        private readonly string SubTitle = "Secure • Fast • Next-Gen Financial Platform";
        // -----------------------------------------------

        private System.Windows.Forms.Timer animTimer;
        private float progress = 0f;       // نسبة التحميل من 0 لـ 100
        private bool fadingOut = false;    // حالة الاختفاء التدريجي
        private int pulseAlpha = 100;      // تأثير نبض خفيف للّوجو
        private int pulseStep = 5;

        // لجعل حواف الفورم دائرية (Rounded Corners)
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(
            int nLeftRect, int nTopRect, int nRightRect, int nBottomRect,
            int nWidthEllipse, int nHeightEllipse);

        public WelcomeForm()
        {
            InitializeComponent();
            SetupFormDesign();
            StartAnimations();



        }

        private void SetupFormDesign()
        {
            // إعدادات الفورم الأساسية
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(720, 420);
            this.DoubleBuffered = true; // لمنع أي رعشة (Flickering) أثناء الرسم والأنيميشن
            this.Opacity = 0; // تبدأ مخفية عشان تعمل Fade In

            // تطبيق الحواف الدائرية (نصف قطر 28px)
            this.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 28, 28));
        }

        private void StartAnimations()
        {
            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 16; // ~60 إطار في الثانية (60 FPS) لنعومة فائقة
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            // 1. أنيميشن ظهور واختفاء الشاشة (Fade In / Fade Out)
            if (!fadingOut)
            {
                if (this.Opacity < 1.0)
                    this.Opacity += 0.04;
            }
            else
            {
                if (this.Opacity > 0.0)
                {
                    this.Opacity -= 0.05;
                }
                else
                {
                    animTimer.Stop();
                    OpenLoginForm();
                    return;
                }
            }

            // 2. أنيميشن النبض للّوجو
            pulseAlpha += pulseStep;
            if (pulseAlpha >= 230 || pulseAlpha <= 90)
                pulseStep = -pulseStep;

            // 3. أنيميشن شريط التحميل (يتباطأ قليلاً في المنتصف ثم ينطلق لنعومة واقعية)
            if (progress < 100f)
            {
                float speed = (progress > 65f && progress < 85f) ? 0.35f : 0.75f;
                progress += speed;
                if (progress > 100f) progress = 100f;
            }
            else
            {
                // بمجرد الوصول لـ 100% نبدأ الاختفاء التدريجي
                fadingOut = true;
            }

            // إعادة رسم الشاشة بكل تحديث
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 1. رسم الخلفية المتدرجة (Modern Deep Navy to Slate Blue)
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                this.ClientRectangle,
                Color.FromArgb(13, 21, 38),    // كحلي غامق فخم
                Color.FromArgb(24, 44, 78),    // أزرق داكن عصري
                45f))
            {
                g.FillRectangle(bgBrush, this.ClientRectangle);
            }

            // 2. رسم دوائر ديكورية شفافة في الخلفية لإعطاء عمق (Glassmorphism vibe)
            using (SolidBrush circleBrush1 = new SolidBrush(Color.FromArgb(18, 56, 189, 248)))
            using (SolidBrush circleBrush2 = new SolidBrush(Color.FromArgb(12, 16, 185, 129)))
            {
                g.FillEllipse(circleBrush1, -80, -80, 320, 320);
                g.FillEllipse(circleBrush2, Width - 240, Height - 220, 340, 340);
            }

            // 3. رسم إطار خارجي رفيع لامع (Border Glow)
            using (Pen borderPen = new Pen(Color.FromArgb(60, 56, 189, 248), 2f))
            {
                g.DrawPath(borderPen, GetRoundedRectPath(new Rectangle(1, 1, Width - 3, Height - 3), 26));
            }

            // 4. رسم أيقونة/شعار البنك الهندسي في المنتصف العلوي مع تأثير النبض
            int logoSize = 68;
            int logoX = (Width - logoSize) / 2;
            int logoY = 55;

            using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(pulseAlpha / 4, 56, 189, 248)))
            {
                g.FillEllipse(glowBrush, logoX - 10, logoY - 10, logoSize + 20, logoSize + 20);
            }

            using (LinearGradientBrush logoBrush = new LinearGradientBrush(
                new Rectangle(logoX, logoY, logoSize, logoSize),
                Color.FromArgb(56, 189, 248),   // سماوي مضيء
                Color.FromArgb(16, 185, 129),   // أخضر زمردي (Fintech)
                45f))
            {
                g.FillEllipse(logoBrush, logoX, logoY, logoSize, logoSize);
            }

            // حرف B أو رمز البنك داخل الشعار
            using (Font iconFont = new Font("Segoe UI", 26, FontStyle.Bold))
            using (SolidBrush whiteBrush = new SolidBrush(Color.White))
            {
                StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("B", iconFont, whiteBrush, new RectangleF(logoX, logoY, logoSize, logoSize), sfCenter);
            }

            // 5. رسم اسم المشروع الرئيسي
            using (Font titleFont = new Font("Segoe UI", 22, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(ProjectTitle, titleFont, titleBrush, new RectangleF(0, 145, Width, 45), sf);
            }

            // 6. رسم الوصف الفرعي
            using (Font subFont = new Font("Segoe UI", 10.5f, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(170, 203, 213, 225)))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(SubTitle, subFont, subBrush, new RectangleF(0, 190, Width, 30), sf);
            }

            // 7. رسم شارة (Badge) احترافية لاسم الـ Team
            string teamBadgeText = $"DEVELOPED BY  |  {TeamName.ToUpper()}";
            using (Font teamFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            {
                SizeF textSize = g.MeasureString(teamBadgeText, teamFont);
                int badgeW = (int)textSize.Width + 36;
                int badgeH = 32;
                int badgeX = (Width - badgeW) / 2;
                int badgeY = 235;

                Rectangle badgeRect = new Rectangle(badgeX, badgeY, badgeW, badgeH);
                using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                using (Pen badgeBorder = new Pen(Color.FromArgb(80, 56, 189, 248), 1f))
                using (GraphicsPath badgePath = GetRoundedRectPath(badgeRect, 16))
                {
                    g.FillPath(badgeBg, badgePath);
                    g.DrawPath(badgeBorder, badgePath);
                }

                using (SolidBrush teamTextBrush = new SolidBrush(Color.FromArgb(125, 211, 252)))
                {
                    StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(teamBadgeText, teamFont, teamTextBrush, badgeRect, sfCenter);
                }
            }

            // 8. شريط التحميل الاحترافي (Smooth Progress Bar)
            int barWidth = 520;
            int barHeight = 8;
            int barX = (Width - barWidth) / 2;
            int barY = 335;

            // خلفية شريط التحميل
            Rectangle trackRect = new Rectangle(barX, barY, barWidth, barHeight);
            using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            using (GraphicsPath trackPath = GetRoundedRectPath(trackRect, 4))
            {
                g.FillPath(trackBrush, trackPath);
            }

            // الجزء الممتلئ من شريط التحميل
            int fillWidth = (int)(barWidth * (progress / 100f));
            if (fillWidth > 4)
            {
                Rectangle fillRect = new Rectangle(barX, barY, fillWidth, barHeight);
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    trackRect,
                    Color.FromArgb(56, 189, 248),
                    Color.FromArgb(16, 185, 129),
                    0f))
                using (GraphicsPath fillPath = GetRoundedRectPath(fillRect, 4))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            // 9. نص حالة التحميل المتغير + النسبة المئوية
            string statusText = GetLoadingStatusText((int)progress);
            using (Font statusFont = new Font("Segoe UI", 9f, FontStyle.Regular))
            using (SolidBrush statusBrush = new SolidBrush(Color.FromArgb(180, 148, 163, 184)))
            using (SolidBrush percentBrush = new SolidBrush(Color.FromArgb(56, 189, 248)))
            {
                g.DrawString(statusText, statusFont, statusBrush, barX, barY - 22);

                StringFormat sfRight = new StringFormat { Alignment = StringAlignment.Far };
                g.DrawString($"{(int)progress}%", statusFont, percentBrush, new RectangleF(barX, barY - 22, barWidth, 20), sfRight);
            }
        }

        private string GetLoadingStatusText(int pct)
        {
            if (pct < 25) return "Initializing secure banking environment...";
            if (pct < 55) return "Establishing encrypted connection to MySQL Server...";
            if (pct < 85) return "Loading account modules & security protocols...";
            return "Ready! Launching authentication portal...";
        }

        private GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void OpenLoginForm()
        {
            this.Hide();

            if (SessionManager.TryLoadSession(out int savedUserId, out string savedUserName, out bool isPrem, out DateTime? expDate))
            {
                LoginForm.CurrentUserID = savedUserId;
                LoginForm.CurrentUserName = savedUserName;

                string userRole = "Customer";
                bool activePremium = isPrem;

                try
                {
                    using (var db = new OnlineBankingDbContext())
                    {
                        db.Database.SetCommandTimeout(8);
                        var user = db.Users.AsNoTracking().FirstOrDefault(u => u.UserId == savedUserId);
                        if (user != null)
                        {
                            userRole = (user.UserRole ?? "Customer").Trim();

                            activePremium = (user.IsPremium == true)
                                            && user.PremiumExpiryDate.HasValue
                                            && user.PremiumExpiryDate.Value > DateTime.Now;

                            try
                            {
                                SessionManager.SaveSession(savedUserId, savedUserName, activePremium, user.PremiumExpiryDate);
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                if (userRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    var adminDash = new AdminDashboardForm();
                    adminDash.Show();
                    return;
                }

                if (userRole.Equals("Staff", StringComparison.OrdinalIgnoreCase))
                {
                    var staffDash = new StaffDashboardForm();
                    staffDash.Show();
                    return;
                }

                if (activePremium)
                {
                    var preDashboard = new PremiumDashboardForm();
                    preDashboard.Show();
                }
                else
                {
                    var cusDashboard = new CustomerDashboard();
                    cusDashboard.Show();
                }
            }
            else
            {
                var login = new LoginForm();
                login.Show();
            }
        }
    }
}