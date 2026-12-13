using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace OnlineBankingSystem
{
    public class SavedWindowInfo
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public FormWindowState WindowState { get; set; }
    }

    public static class WindowStateManager
    {
        private static readonly string FolderPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OnlineBankingSystem", "Windows");

        private static string GetFilePath(string formKey)
        {
            Directory.CreateDirectory(FolderPath);
            return Path.Combine(FolderPath, $"{formKey}.json");
        }

        public static void Save(Form form, string formKey = null)
        {
            if (form == null) return;
            string key = string.IsNullOrWhiteSpace(formKey) ? form.Name : formKey;

            SavedWindowInfo info = new SavedWindowInfo
            {
                WindowState = form.WindowState == FormWindowState.Minimized
                    ? FormWindowState.Normal
                    : form.WindowState
            };

            // لو الفورم Maximized بنحفظ RestoreBounds عشان لما يرجع Normal ياخد مقاسه الطبيعي
            Rectangle bounds = form.WindowState == FormWindowState.Normal
                ? form.Bounds
                : form.RestoreBounds;

            info.X = bounds.X;
            info.Y = bounds.Y;
            info.Width = Math.Max(bounds.Width, form.MinimumSize.Width);
            info.Height = Math.Max(bounds.Height, form.MinimumSize.Height);

            string json = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GetFilePath(key), json);
        }

        public static void Restore(Form form, string formKey = null)
        {
            if (form == null) return;
            string key = string.IsNullOrWhiteSpace(formKey) ? form.Name : formKey;
            string path = GetFilePath(key);

            if (!File.Exists(path)) return;

            try
            {
                string json = File.ReadAllText(path);
                SavedWindowInfo info = JsonSerializer.Deserialize<SavedWindowInfo>(json);
                if (info == null) return;

                int w = Math.Max(info.Width, form.MinimumSize.Width);
                int h = Math.Max(info.Height, form.MinimumSize.Height);
                Rectangle targetRect = new Rectangle(info.X, info.Y, w, h);

                // التأكد أن النافذة تقع داخل حدود أي شاشة متصلة حالياً
                bool onScreen = false;
                foreach (Screen scr in Screen.AllScreens)
                {
                    if (scr.WorkingArea.IntersectsWith(targetRect))
                    {
                        onScreen = true;
                        break;
                    }
                }

                if (onScreen)
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Bounds = targetRect;
                }

                if (info.WindowState == FormWindowState.Maximized)
                {
                    form.WindowState = FormWindowState.Maximized;
                }
            }
            catch
            {
                // في حالة تلف ملف الإعدادات نتجاهله بهدوء ونستخدم المقاس الافتراضي
            }
        }
    }
}