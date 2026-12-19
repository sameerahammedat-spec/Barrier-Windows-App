namespace Barrier.Windows.Core.Policies;

public static class WebsiteDomainMatcher
{
    public static bool IsValidDomain(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        var candidate = input.Trim();
        if (candidate.Contains("://", StringComparison.Ordinal) ||
            candidate.Contains('/') || candidate.Contains('@') ||
            candidate.Contains(' ') || candidate.Contains('*')) return false;

        candidate = candidate.TrimEnd('.');
        if (candidate.Length is < 1 or > 253) return false;
        var labels = candidate.Split('.');
        return labels.Length >= 2 && labels.All(label =>
            label.Length is >= 1 and <= 63 &&
            label[0] != '-' && label[^1] != '-' &&
            label.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '-'));
    }

    public static string Normalize(string input)
    {
        var value = input.Trim().TrimEnd('.').ToLowerInvariant();
        if (!IsValidDomain(value))
            throw new ArgumentException("Enter a valid domain such as github.com.", nameof(input));
        return value;
    }

    public static bool IsAllowed(Uri uri, IEnumerable<string> allowedDomains)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps &&
            uri.Scheme != Uri.UriSchemeHttp) return false;

        var host = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
        return allowedDomains.Any(domain =>
        {
            var normalized = Normalize(domain);
            return host == normalized || host.EndsWith("." + normalized, StringComparison.Ordinal);
        });
    }
}
