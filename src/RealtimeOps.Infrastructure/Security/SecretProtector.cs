using Microsoft.AspNetCore.DataProtection;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Security;

public class SecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;

    public SecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("RealtimeOps.NotificationSecrets.v1");
    }

    public string Protect(string plainText) => _protector.Protect(plainText);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);

    public string Mask(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;
        if (plainText.Length <= 4) return new string('*', plainText.Length);
        return new string('*', plainText.Length - 4) + plainText[^4..];
    }
}
