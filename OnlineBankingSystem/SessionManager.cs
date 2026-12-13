using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NexusBank // عدّل الـ namespace ليطابق مشروعك
{
    public static class SessionManager
    {
        private static readonly string SessionFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NexusBank",
            "session.dat");

        private static readonly byte[] AppEntropy = Encoding.UTF8.GetBytes("NexusBank_Local_Session_Key_2026");

        public static void SaveSession(int userId, string userName, bool isPremium = false, DateTime? premiumExpiry = null)
        {
            try
            {
                string folder = Path.GetDirectoryName(SessionFilePath);
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                long expiryTicks = premiumExpiry.HasValue ? premiumExpiry.Value.Ticks : 0L;
                string payload = $"{userId}|{userName ?? string.Empty}|{(isPremium ? 1 : 0)}|{expiryTicks}";

                byte[] plainBytes = Encoding.UTF8.GetBytes(payload);
                byte[] cipherBytes = ProtectedData.Protect(plainBytes, AppEntropy, DataProtectionScope.CurrentUser);

                File.WriteAllBytes(SessionFilePath, cipherBytes);
            }
            catch { }
        }

        public static bool TryLoadSession(out int userId, out string userName, out bool isPremium, out DateTime? premiumExpiry)
        {
            userId = 0;
            userName = string.Empty;
            isPremium = false;
            premiumExpiry = null;

            try
            {
                if (!File.Exists(SessionFilePath))
                    return false;

                byte[] cipherBytes = File.ReadAllBytes(SessionFilePath);
                if (cipherBytes.Length == 0)
                    return false;

                byte[] plainBytes = ProtectedData.Unprotect(cipherBytes, AppEntropy, DataProtectionScope.CurrentUser);
                string payload = Encoding.UTF8.GetString(plainBytes);

                string[] parts = payload.Split('|');
                if (parts.Length < 2 || !int.TryParse(parts[0], out userId) || userId <= 0)
                    return false;

                userName = parts[1];

                if (parts.Length >= 4)
                {
                    bool flag = parts[2] == "1";
                    if (long.TryParse(parts[3], out long ticks) && ticks > 0)
                    {
                        DateTime exp = new DateTime(ticks);
                        if (flag && exp > DateTime.Now)
                        {
                            isPremium = true;
                            premiumExpiry = exp;
                        }
                    }
                }

                return true;
            }
            catch
            {
                ClearSession();
                return false;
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