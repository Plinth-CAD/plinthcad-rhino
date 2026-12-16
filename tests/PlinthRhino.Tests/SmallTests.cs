using PlinthRhino.Logic;
using Xunit;

namespace PlinthRhino.Tests;

public class OAuthCallbackTests
{
    [Fact] public void ReturnsCode() => Assert.Equal("abc", OAuthCallback.ParseCode(new Uri("http://127.0.0.1:1/callback?code=abc&state=s"), "s"));

    [Theory]
    [InlineData("?code=abc&state=other", "did not match")]
    [InlineData("?state=s&error=access_denied", "cancelled")]
    [InlineData("?state=s&error=server_error", "server_error")]
    [InlineData("?state=s", "no code")]
    public void Refuses(string query, string expected) =>
        Assert.Contains(expected, Assert.Throws<InvalidOperationException>(() => OAuthCallback.ParseCode(new Uri("http://127.0.0.1:1/callback" + query), "s")).Message);
}

public class PlinthApiExceptionTests
{
    [Fact]
    public void ReadsPlanLimitWithUpgrade()
    {
        var e = PlinthApiException.FromResponse(413, "{\"error\":{\"code\":\"RESOURCE_LIMIT_EXCEEDED\",\"message\":\"Limit reached\",\"details\":{\"upgrade\":{\"plan\":\"maker\",\"url\":\"/plans\"}}}}");
        Assert.Equal(("RESOURCE_LIMIT_EXCEEDED", "Limit reached", "/plans"), (e.Code, e.Message, e.UpgradePath));
    }

    [Fact]
    public void ReadsPlainError()
    {
        var e = PlinthApiException.FromResponse(400, "{\"error\":{\"code\":\"BAD\"}}");
        Assert.Equal(("BAD", "HTTP 400", null), (e.Code, e.Message, e.UpgradePath));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    public void FallsBackToStatus(string body) => Assert.Equal("HTTP_502", PlinthApiException.FromResponse(502, body).Code);
}

public class SettingsAndConsentTests
{
    [Fact] public void DefaultsToProduction() => Assert.Equal(new Uri(PlinthSettings.DefaultOrigin), PlinthSettings.ResolveOrigin(null));
    [Fact] public void KeepsOnlyTheOrigin() => Assert.Equal(new Uri("http://localhost:8090/"), PlinthSettings.ResolveOrigin(" http://localhost:8090/some/path "));

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("ftp://localhost")]
    [InlineData("nonsense")]
    public void RefusesInsecureOrOdd(string value) => Assert.Throws<ArgumentException>(() => PlinthSettings.ResolveOrigin(value));

    [Fact]
    public void ConsentNamesWhatAndWhere()
    {
        var text = Consent.Text(new Uri("https://plinth.example"), 1, "a.3dm", 2048);
        Assert.Contains("1 selected object to", text);
        Assert.Contains("2 KB", text);
        Assert.Contains("plinth.example", text);
        Assert.Contains("3 selected objects", Consent.Text(new Uri("https://x.y"), 3, "a.3dm", 5));
    }

    [Theory]
    [InlineData(10, "10 bytes")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(3 * 1048576, "3 MB")]
    public void FormatsSizes(long bytes, string expected) => Assert.Equal(expected, Consent.FormatSize(bytes));
}
