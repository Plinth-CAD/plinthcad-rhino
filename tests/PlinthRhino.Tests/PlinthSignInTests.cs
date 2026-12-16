using System.Net;
using System.Web;
using PlinthRhino.Logic;
using Xunit;

namespace PlinthRhino.Tests;

public class PlinthSignInTests
{
    static readonly Uri Remote = new("https://plinth.example");

    static (PlinthSignIn SignIn, FakeServer Server) Make(Uri origin, Func<string, string, (HttpStatusCode, string)?> handler)
    {
        var server = new FakeServer { Handler = handler };
        return (new PlinthSignIn(new HttpClient(server), origin), server);
    }

    [Fact]
    public async Task NoSignInOnALocalStackMeansNoToken()
    {
        var (signIn, _) = Make(new Uri("http://localhost:8090"), (_, _) => null);
        Assert.Null(await signIn.GetTokenAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(1), CancellationToken.None));
    }

    [Fact]
    public async Task NoSignInOnARemoteServerIsAnError()
    {
        var (signIn, _) = Make(Remote, (_, _) => null);
        await Assert.ThrowsAsync<PlinthApiException>(() => signIn.GetTokenAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(1), CancellationToken.None));
    }

    [Fact]
    public async Task DiscoveryErrorIsReported()
    {
        var (signIn, _) = Make(Remote, (_, _) => (HttpStatusCode.BadGateway, "x"));
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => signIn.GetTokenAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(1), CancellationToken.None));
        Assert.Equal("HTTP_502", e.Code);
    }

    [Fact]
    public async Task RegistrationErrorIsReported()
    {
        var (signIn, _) = Make(Remote, (key, _) => key.Contains("well-known") ? (HttpStatusCode.OK, "{}") : (HttpStatusCode.BadRequest, "{\"error\":{\"code\":\"BAD\",\"message\":\"no\"}}"));
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => signIn.GetTokenAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(1), CancellationToken.None));
        Assert.Equal("BAD", e.Code);
    }

    (HttpStatusCode, string)? Flow(string key, string body) => key switch
    {
        _ when key.Contains("well-known") => (HttpStatusCode.OK, "{}"),
        "POST /oauth/register" => (HttpStatusCode.Created, "{\"client_id\":\"cid\"}"),
        "POST /oauth/token" => (HttpStatusCode.OK, "{\"access_token\":\"the-token\"}"),
        _ => null,
    };

    static async Task Approve(Uri authorize, string? error = null)
    {
        var q = HttpUtility.ParseQueryString(authorize.Query);
        var redirect = new Uri(q["redirect_uri"]!);
        var tail = error == null ? "code=abc" : "error=" + error;
        using var browser = new HttpClient();
        using var response = await browser.GetAsync($"{redirect}?{tail}&state={Uri.EscapeDataString(q["state"]!)}");
        Assert.Contains("close this tab", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CompletesTheAuthorizationCodeFlowWithPkce()
    {
        var (signIn, server) = Make(Remote, Flow);
        Uri? opened = null;
        var token = await signIn.GetTokenAsync(async url => { opened = url; _ = Task.Run(() => Approve(url)); await Task.CompletedTask; },
            TimeSpan.FromSeconds(10), CancellationToken.None);
        Assert.Equal("the-token", token);

        var q = HttpUtility.ParseQueryString(opened!.Query);
        Assert.Equal("S256", q["code_challenge_method"]);
        Assert.Equal("https://plinth.example/mcp", q["resource"]);
        Assert.Equal("cid", q["client_id"]);
        Assert.StartsWith("http://127.0.0.1:", q["redirect_uri"]);

        var form = HttpUtility.ParseQueryString(server.Calls.Single(c => c.Key == "POST /oauth/token").Body);
        Assert.Equal(q["code_challenge"], Pkce.Challenge(form["code_verifier"]!));
        Assert.Equal("abc", form["code"]);
        Assert.Equal(q["redirect_uri"], form["redirect_uri"]);
        Assert.Contains("127.0.0.1", server.Calls.Single(c => c.Key == "POST /oauth/register").Body);
    }

    [Fact]
    public async Task DeniedSignInIsReported()
    {
        var (signIn, _) = Make(Remote, Flow);
        var e = await Assert.ThrowsAsync<InvalidOperationException>(() => signIn.GetTokenAsync(
            url => { _ = Task.Run(() => Approve(url, "access_denied")); return Task.CompletedTask; }, TimeSpan.FromSeconds(10), CancellationToken.None));
        Assert.Contains("cancelled", e.Message);
    }

    [Fact]
    public async Task SignInThatNeverFinishesTimesOut()
    {
        var (signIn, _) = Make(Remote, Flow);
        await Assert.ThrowsAsync<TimeoutException>(() => signIn.GetTokenAsync(_ => Task.CompletedTask, TimeSpan.FromMilliseconds(200), CancellationToken.None));
    }

    [Fact]
    public async Task TokenErrorIsReported()
    {
        var (signIn, _) = Make(Remote, (key, body) => key == "POST /oauth/token" ? (HttpStatusCode.BadRequest, "{\"error\":{\"code\":\"INVALID\",\"message\":\"Invalid authorization code\"}}") : Flow(key, body));
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => signIn.GetTokenAsync(
            url => { _ = Task.Run(() => Approve(url)); return Task.CompletedTask; }, TimeSpan.FromSeconds(10), CancellationToken.None));
        Assert.Equal("INVALID", e.Code);
    }
}
