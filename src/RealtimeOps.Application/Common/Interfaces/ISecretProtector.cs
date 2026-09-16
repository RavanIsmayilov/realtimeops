namespace RealtimeOps.Application.Common.Interfaces;

public interface ISecretProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
    string Mask(string plainText);
}
