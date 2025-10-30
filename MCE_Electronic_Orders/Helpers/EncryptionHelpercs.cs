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
        /// إنشاء Token مشفر للطباعة مع Timestamp
        /// </summary>
        public static string CreatePrintToken(string voucher, string marketCode, int validMinutes = 5)
        {
            // إنشاء بيانات Token
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long expiryTimestamp = timestamp + (validMinutes * 60);

            string tokenData = $"{voucher}|{marketCode}|{expiryTimestamp}";

            return Encrypt(tokenData);
        }

        /// <summary>
        /// التحقق من صحة Token وفك تشفيره
        /// </summary>
        public static (bool isValid, string voucher, string marketCode) ValidatePrintToken(string token)
        {
            try
            {
                string decryptedData = Decrypt(token);

                if (string.IsNullOrEmpty(decryptedData))
                    return (false, "", "");

                string[] parts = decryptedData.Split('|');

                if (parts.Length != 3)
                    return (false, "", "");

                string voucher = parts[0];
                string marketCode = parts[1];
                long expiryTimestamp = long.Parse(parts[2]);

                // التحقق من انتهاء الصلاحية
                long currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                if (currentTimestamp > expiryTimestamp)
                    return (false, "", ""); // منتهي الصلاحية

                return (true, voucher, marketCode);
            }
            catch
            {
                return (false, "", "");
            }
        }
    }
}