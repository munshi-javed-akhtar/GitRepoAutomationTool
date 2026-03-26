using System;
using System.Security.Cryptography;
using System.Text;

namespace DependencyAutomation.Infrastructure.Services;

public static class WindowsCredentialSecretProvider
{
    public static string Protect(string plaintext)
    {
        var bytes = Encoding.UTF8.GetBytes(plaintext);
        var encrypted = System.Security.Cryptography.ProtectedData.Protect(bytes, null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    public static string Unprotect(string encrypted)
    {
        var bytes = Convert.FromBase64String(encrypted);
        var decrypted = System.Security.Cryptography.ProtectedData.Unprotect(bytes, null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(decrypted);
    }
}
