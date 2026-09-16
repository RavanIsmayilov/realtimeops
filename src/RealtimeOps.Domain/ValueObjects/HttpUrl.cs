namespace RealtimeOps.Domain.ValueObjects;

public sealed record HttpUrl
{
    public string Value { get; }

    private HttpUrl(string value) => Value = value;

    public static HttpUrl Create(string value)
    {
        if (!TryCreate(value, out var url, out var error))
            throw new ArgumentException(error, nameof(value));
        return url!;
    }

    public static bool TryCreate(string? value, out HttpUrl? url, out string? error)
    {
        url = null;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "URL must not be empty.";
            return false;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            error = "URL is not well formed.";
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            error = "Only http and https URLs are allowed.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            error = "URLs with embedded credentials are not allowed.";
            return false;
        }

        url = new HttpUrl(uri.ToString());
        return true;
    }

    public override string ToString() => Value;
}
