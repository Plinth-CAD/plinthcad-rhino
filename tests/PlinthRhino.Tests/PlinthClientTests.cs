using System.Net;
using PlinthRhino.Logic;
using Xunit;

namespace PlinthRhino.Tests;

public class PlinthClientTests : IDisposable
{
    readonly string _file = Path.Combine(Path.GetTempPath(), $"plinth-test-{Guid.NewGuid():N}.3dm");
    readonly FakeServer _server = new();
    static readonly Uri Origin = new("http://localhost:8090");

    public PlinthClientTests() => File.WriteAllBytes(_file, new byte[2000]);
    public void Dispose() => File.Delete(_file);

    PlinthClient Client() => new(new HttpClient(_server), Origin, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(200));

    void Server(string uploadUrl, string[] states, string? completeBody = null)
    {
        var poll = 0;
        _server.Handler = (key, _) => key switch
        {
            "POST /api/imports" or "POST /api/imports/x/upload/complete" => (HttpStatusCode.OK, "{}"),
            "PUT /api/imports/x/tmp" or "PUT /store" => (HttpStatusCode.OK, "{}"),
            "POST /api/imports/x/submit" => (HttpStatusCode.Accepted, "{}"),
            _ when key.StartsWith("POST /api/imports/") && key.EndsWith("/upload") =>
                (HttpStatusCode.OK, $"{{\"uploadUrl\":\"{uploadUrl}\",\"headers\":{{\"x-goog-meta\":\"1\"}}}}"),
            _ when key.StartsWith("GET /api/imports/") =>
                (HttpStatusCode.OK, $"{{\"state\":\"{states[Math.Min(poll++, states.Length - 1)]}\",\"error\":{{\"message\":\"bad geometry\"}}}}"),
            _ when key.EndsWith("/complete") => (HttpStatusCode.OK, completeBody ?? "{\"path\":\"/documents/d/e/x\"}"),
            _ => null,
        };
    }

    [Fact]
    public async Task SendsFileThroughTheImportApiAndReturnsTheDocumentUrl()
    {
        Server("/api/imports/x/tmp", new[] { "submitted", "converted" });
        var steps = new List<string>();
        var url = await Client().SendAsync(_file, "cyl.3dm", "tok", new Progress<string>(steps.Add), CancellationToken.None);
        Assert.Equal(new Uri("http://localhost:8090/documents/d/e/x"), url);
        Assert.All(_server.Calls, c => Assert.Equal("Bearer tok", c.Auth));
        var create = _server.Calls[0].Body;
        Assert.Contains("\"format\":\"3dm\"", create);
        Assert.Contains("\"sourceApplication\":\"rhino\"", create);
        Assert.Contains("\"size\":2000", create);
        Assert.Contains("\"name\":\"cyl.3dm\"", create);
        Assert.Contains("<2000 bytes>", _server.Calls.Single(c => c.Key.StartsWith("PUT")).Body);
        Assert.Contains("mode\":\"all-supported", _server.Calls.Single(c => c.Key.EndsWith("/submit")).Body);
    }

    [Fact]
    public async Task NeverSendsTheTokenToAnotherHost()
    {
        Server("https://storage.example/store", new[] { "converted" });
        await Client().SendAsync(_file, "a.3dm", "tok", null, CancellationToken.None);
        var put = _server.Calls.Single(c => c.Key.StartsWith("PUT"));
        Assert.Equal("storage.example", put.Host);
        Assert.Null(put.Auth);
    }

    [Fact]
    public async Task WorksWithoutATokenOnALocalStack()
    {
        Server("/api/imports/x/tmp", new[] { "ready" });
        await Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None);
        Assert.All(_server.Calls, c => Assert.Null(c.Auth));
    }

    [Theory]
    [InlineData("failed", "bad geometry")]
    [InlineData("cancelled", "bad geometry")]
    [InlineData("outcome-unknown", "Check your documents")]
    public async Task ReportsFailedConversions(string state, string expected)
    {
        Server("/api/imports/x/tmp", new[] { state });
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
        Assert.Contains(expected, e.Message);
    }

    [Fact]
    public async Task FailedConversionWithoutADetailGetsAGenericMessage()
    {
        _server.Handler = (key, _) => key.StartsWith("GET") ? (HttpStatusCode.OK, "{\"state\":\"failed\"}") : (HttpStatusCode.OK, "{\"uploadUrl\":\"/api/imports/x/tmp\"}");
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
        Assert.Contains("could not convert", e.Message);
    }

    [Fact]
    public async Task TimesOutWhenConversionNeverFinishes()
    {
        Server("/api/imports/x/tmp", new[] { "submitted" });
        await Assert.ThrowsAsync<TimeoutException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
    }

    [Fact]
    public async Task SurfacesPlanLimitsWithTheUpgradePath()
    {
        _server.Handler = (key, _) => key == "POST /api/imports" ? (HttpStatusCode.OK, "{}") :
            key.EndsWith("/upload") ? (HttpStatusCode.OK, "{\"uploadUrl\":\"/api/imports/x/tmp\"}") :
            key.StartsWith("PUT") || key.EndsWith("/complete") ? (HttpStatusCode.OK, "{}") :
            (HttpStatusCode.RequestEntityTooLarge, "{\"error\":{\"code\":\"RESOURCE_LIMIT_EXCEEDED\",\"message\":\"Workspace document limit reached (5)\",\"details\":{\"upgrade\":{\"url\":\"/plans\"}}}}");
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
        Assert.Equal(("RESOURCE_LIMIT_EXCEEDED", "/plans"), (e.Code, e.UpgradePath));
    }

    [Fact]
    public async Task RefusesAnEmptyOrMissingFile()
    {
        await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file + ".missing", "a.3dm", null, null, CancellationToken.None));
        Assert.Empty(_server.Calls);
    }

    [Fact]
    public async Task UploadRefusalIsReported()
    {
        _server.Handler = (key, _) => key.EndsWith("/upload") ? (HttpStatusCode.OK, "{\"uploadUrl\":\"/api/imports/x/tmp\"}") :
            key.StartsWith("PUT") ? (HttpStatusCode.Forbidden, "{\"error\":{\"code\":\"FORBIDDEN\",\"message\":\"no\"}}") : (HttpStatusCode.OK, "{}");
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
        Assert.Equal("FORBIDDEN", e.Code);
    }

    [Fact]
    public async Task PollErrorIsReported()
    {
        _server.Handler = (key, _) => key.StartsWith("GET") ? (HttpStatusCode.InternalServerError, "oops") :
            key.EndsWith("/upload") ? (HttpStatusCode.OK, "{\"uploadUrl\":\"/api/imports/x/tmp\"}") : (HttpStatusCode.OK, "{}");
        var e = await Assert.ThrowsAsync<PlinthApiException>(() => Client().SendAsync(_file, "a.3dm", null, null, CancellationToken.None));
        Assert.Equal("HTTP_500", e.Code);
    }
}
