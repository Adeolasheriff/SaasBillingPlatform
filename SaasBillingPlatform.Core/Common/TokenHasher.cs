using System.Security.Cryptography;
using System.Text;

namespace SaasBillingPlatform.Core.Common;

public static class TokenHasher
{
    // Hash token for storage 
    public static string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLower();
    }

    public static bool Verify(string rawToken, string storedHash)
        => Hash(rawToken) == storedHash;
}