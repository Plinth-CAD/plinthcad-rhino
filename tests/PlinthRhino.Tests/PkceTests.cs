using PlinthRhino.Logic;
using Xunit;

namespace PlinthRhino.Tests;

public class PkceTests
{
    [Fact]
    public void ChallengeMatchesRfc7636Vector() =>
        Assert.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"));

    [Fact]
    public void SecretsAreUrlSafeAndDistinct()
    {
        var a = Pkce.NewSecret();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", a);
        Assert.NotEqual(a, Pkce.NewSecret());
    }
}
