using System.Net;
using System.Text;

namespace PlinthRhino.Tests;

/// <summary>An in-memory HTTP server: records each request as "METHOD path" with its body and Authorization header.</summary>
public sealed class FakeServer : HttpMessageHandler
{
    public readonly List<(string Key, string Body, string? Auth, string Host)> Calls = new();
    public Func<string, string, (HttpStatusCode, string)?> Handler = (_, _) => null;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content == null ? "" : request.Content.Headers.ContentType?.MediaType == "application/octet-stream" || request.Method == HttpMethod.Put
            ? $"<{(await request.Content.ReadAsByteArrayAsync(ct)).Length} bytes>" : await request.Content.ReadAsStringAsync(ct);
        var key = $"{request.Method} " + System.Text.RegularExpressions.Regex.Replace(request.RequestUri!.AbsolutePath, "[0-9a-f]{8}-[0-9a-f-]{27}", "x");
        Calls.Add((key, body, request.Headers.Authorization?.ToString(), request.RequestUri.Host));
        var (status, text) = Handler(key, body) ?? (HttpStatusCode.NotFound, "{}");
        return new HttpResponseMessage(status) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
    }
}
