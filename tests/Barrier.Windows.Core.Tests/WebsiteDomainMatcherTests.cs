using Xunit;
using Barrier.Windows.Core.Policies;

namespace Barrier.Windows.Core.Tests;

public class WebsiteDomainMatcherTests
{
    [Theory]
    [InlineData("github.com", true)]
    [InlineData("docs.example.co.uk", true)]
    [InlineData("https://github.com", false)]
    [InlineData("github.com/path", false)]
    [InlineData("-invalid.com", false)]
    [InlineData("bad domain.com", false)]
    public void ValidatesDomainInput(string input, bool expected) =>
        Assert.Equal(expected, WebsiteDomainMatcher.IsValidDomain(input));

    [Fact]
    public void AllowsExactAndSubdomainsButNotLookalikes()
    {
        var allowlist = new[] { "github.com" };
        Assert.True(WebsiteDomainMatcher.IsAllowed(new Uri("https://github.com"), allowlist));
        Assert.True(WebsiteDomainMatcher.IsAllowed(new Uri("https://docs.github.com"), allowlist));
        Assert.False(WebsiteDomainMatcher.IsAllowed(new Uri("https://github.com.attacker.test"), allowlist));
        Assert.False(WebsiteDomainMatcher.IsAllowed(new Uri("ftp://github.com"), allowlist));
    }
}
