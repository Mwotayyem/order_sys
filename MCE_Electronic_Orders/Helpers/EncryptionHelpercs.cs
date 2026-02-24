using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MCE_Electronic_Orders.Helpers
{
    public static class EncryptionHelper
    {
        // 🔒 مفتاح التشفير السري (احفظه في appsettings.json في الإنتاج)
        private static readonly string EncryptionKey = "YourSecretKey123!@#$%^&*()_+AbCdEf"; // 32 حرف

        /// <summary>
        /// تشفير النص
        /// </summary>
        public static string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return string.Empty;

            byte[] key = Encoding.UTF8.GetBytes(EncryptionKey.Substring(0, 32));

            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    // حفظ IV في بداية البيانات المشفرة
                    ms.Write(aes.IV, 0, aes.IV.Length);

                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs))
                        {
                            sw.Write(plainText);
                        }
                    }

                    return Convert.ToBase64String(ms.ToArray())
                        .Replace("+", "-")
                        .Replace("/", "_")
                        .Replace("=", ""); // URL-safe Base64
                }
            }
        }

        /// <summary>
        /// فك التشفير
        /// </summary>
        public static string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return string.Empty;

            try
            {
                // تحويل من URL-safe Base64
                cipherText = cipherText
                    .Replace("-", "+")
                    .Replace("_", "/");

                // إضافة padding إذا لزم الأمر
                int padding = 4 - (cipherText.Length % 4);
                if (padding < 4)
                    cipherText += new string('=', padding);

                byte[] buffer = Convert.FromBase64String(cipherText);
                byte[] key = Encoding.UTF8.GetBytes(EncryptionKey.Substring(0, 32));

                using (Aes aes = Aes.Create())
                {
                    aes.Key = key;

                    // استخراج IV من بداية البيانات
                    byte[] iv = new byte[aes.IV.Length];
                    Array.Copy(buffer, 0, iv, 0, iv.Length);
                    aes.IV = iv;

                    ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                    using (MemoryStream ms = new MemoryStream(buffer, iv.Length, buffer.Length - iv.Length))
                    {
                        using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                        {
                            using (StreamReader sr = new StreamReader(cs))
                            {
                                return sr.ReadToEnd();
                            }
                        }
                    }
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// إنشاء Token مشفر للطباعة العادية (صالح لمدة محددة)
        /// </summary>
        public static string CreatePrintToken(string voucher, string marketCode, int validMinutes = 5)
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long expiryTimestamp = timestamp + (validMinutes * 60);

            // نوع Token: USER
            string tokenData = $"USER|{voucher}|{marketCode}|{expiryTimestamp}";

            return Encrypt(tokenData);
        }

        /// <summary>
        /// 🔑 إنشاء Token أدمن (بدون انتهاء صلاحية - صالح دائماً)
        /// </summary>
        public static string CreateAdminPrintToken(string voucher, string marketCode, bool isActualAdmin = true)
        {
            // نوع Token: ADMIN
            // الحقل الخامس: 1 للأدمن الحقيقي، 0 لغيره (مستودعات أو أسواق يستخدمون شاشة البحث)
            string tokenData = $"ADMIN|{voucher}|{marketCode}|0|{(isActualAdmin ? "1" : "0")}";

            return Encrypt(tokenData);
        }

        /// <summary>
        /// التحقق من صحة Token وفك تشفيره
        /// </summary>
        public static (bool isValid, string voucher, string marketCode, bool isAdmin) ValidatePrintToken(string token)
        {
            try
            {
                string decryptedData = Decrypt(token);

                if (string.IsNullOrEmpty(decryptedData))
                    return (false, "", "", false);

                string[] parts = decryptedData.Split('|');

                if (parts.Length < 4)
                    return (false, "", "", false);

                string tokenType = parts[0]; // USER أو ADMIN
                string voucher = parts[1];
                string marketCode = parts[2];
                long expiryTimestamp = long.Parse(parts[3]);

                // 🔑 إذا كان Token أدمن، يعمل دائماً
                if (tokenType == "ADMIN")
                {
                    // فحص إذا كان هناك حقل إضافي للأدمن الحقيقي (للتوافق مع التوكينات القديمة نفترض 1)
                    bool isRealAdmin = true;
                    if (parts.Length >= 5)
                    {
                        isRealAdmin = (parts[4] == "1");
                    }

                    return (true, voucher, marketCode, isRealAdmin);
                }

                // Token عادي - التحقق من انتهاء الصلاحية
                long currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                if (currentTimestamp > expiryTimestamp)
                    return (false, "", "", false); // منتهي الصلاحية

                return (true, voucher, marketCode, false);
            }
            catch
            {
                return (false, "", "", false);
            }
        }
    }
}