using System.Security.Cryptography;
using System.Text;
using HonestPlatesMVC.Models.Databases;

namespace HonestPlatesMVC.Models.Tools
{
    // Encrypts and decrypts passwords, security answers and the login cookie with AES-256 (a 256-bit key).
    // Uses System.Security.Cryptography (Microsoft Docs: Aes, Rfc2898DeriveBytes.Pbkdf2); not in the textbooks.
    public static class Encryption
    {
        // 256-bit AES key, sourced from Connection.cs (pp1, pp2)
        // The key is made from pp1 and pp2, scrambled 100,000 times.
        private static readonly byte[] key = Rfc2898DeriveBytes.Pbkdf2( // turns pass into key
            Encoding.UTF8.GetBytes(EncryptionSecret.pp1),
            Encoding.UTF8.GetBytes(EncryptionSecret.pp2),
            100000, // scrambles both pp1 and pp2 
            HashAlgorithmName.SHA256,
            32); // length of the key: 32 bytes = 256 bits.

        // Plain text in; Base64 text out (a random IV is stored in front of the encrypted bytes).
        // A new random IV every time, so the same password never looks the same twice.
        public static string Encrypt (string plainText) 
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();

                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] encryptedBytes = aes.EncryptCbc(plainBytes, aes.IV);

                // Result = IV (16 bytes) + encrypted bytes
                byte[] result = new byte[aes.IV.Length + encryptedBytes.Length];
                Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
                Buffer.BlockCopy(encryptedBytes, 0, result, aes.IV.Length, encryptedBytes.Length);

                return Convert.ToBase64String(result);

            }
        }

        // Base64 text from Encrypt in; plain text out.
        // Throws an exception if the text didn't come from Encrypt(), or the secret changed.
        // Turns the text back into bytes, takes off the IV, then decrypts with the key.
        public static string Decrypt (string encryptedText)
        {
            byte[] allBytes = Convert.FromBase64String(encryptedText);

            // Split the converted text back to IV (first 16 bytes) and encrypted bytes
            byte[] iv = new byte[16];
            byte[] encryptedBytes = new byte[allBytes.Length - 16];
            Buffer.BlockCopy(allBytes, 0, iv, 0, 16);
            Buffer.BlockCopy(allBytes, 16, encryptedBytes, 0, encryptedBytes.Length);

            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                byte[] plainBytes = aes.DecryptCbc(encryptedBytes, iv);
                return Encoding.UTF8.GetString(plainBytes);
            }
        }
    }
}
