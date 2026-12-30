using System;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;

public static class Security
{
    const int Rounds = 100000;

    static byte[] Derive(string password, byte[] salt)
    {
        using (var k = new Rfc2898DeriveBytes(password, salt, Rounds, HashAlgorithmName.SHA256))
            return k.GetBytes(32);
    }

    public static string Hash(string password)
    {
        var salt = new byte[16];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(salt);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(Derive(password, salt));
    }

    // Random token for password-reset links; only its SHA-256 hash is stored
    public static string NewToken()
    {
        var b = new byte[32];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
    }

    public static string Sha256Hex(string text)
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
    }

    public static bool SameText(string a, string b)
    {
        if (a == null || b == null) return false;
        int diff = a.Length ^ b.Length;
        for (int i = 0; i < a.Length && i < b.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split(':');
        return SameText(Convert.ToBase64String(Derive(password, Convert.FromBase64String(parts[0]))), parts[1]);
    }

    public static bool ValidSignature(byte[] body, string header)
    {
        return ValidSignature(body, header, new[] {
            ConfigurationManager.AppSettings["AppSecret"], ConfigurationManager.AppSettings["InstagramAppSecret"] });
    }

    public static bool ValidSignature(byte[] body, string header, string[] secrets)
    {
        foreach (var secret in secrets)
        {
            if (string.IsNullOrEmpty(secret)) continue;
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                var expected = "sha256=" + BitConverter.ToString(h.ComputeHash(body)).Replace("-", "").ToLowerInvariant();
                if (SameText(expected, header)) return true;
            }
        }
        return false;
    }
}
