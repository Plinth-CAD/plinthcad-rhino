using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace PlinthRhino.Logic;

/// <summary>Sends one .3dm file through Plinth's import API and returns where the new document opens.</summary>
public sealed class PlinthClient
{
    readonly HttpClient _http;
    readonly Uri _origin;
    readonly TimeSpan _pollInterval;
    readonly TimeSpan _convertTimeout;

    public PlinthClient(HttpClient http, Uri origin, TimeSpan? pollInterval = null, TimeSpan? convertTimeout = null)
    {
        _http = http;
        _origin = origin;
        _pollInterval = pollInterval ?? TimeSpan.FromSeconds(1);
        _convertTimeout = convertTimeout ?? TimeSpan.FromMinutes(5);
    }

    public async Task<Uri> SendAsync(string filePath, string name, string? token, IProgress<string>? progress, CancellationToken ct)
    {
        var info = new FileInfo(filePath);
        if (!info.Exists || info.Length == 0) throw new PlinthApiException("EMPTY_FILE", "There is nothing to send.");
        string sha;
        await using (var hashing = File.OpenRead(filePath)) sha = Convert.ToHexString(await SHA256.HashDataAsync(hashing, ct)).ToLowerInvariant();

        var id = Guid.NewGuid().ToString();
        progress?.Report("Preparing upload");
        await Post($"/api/imports", new { attemptId = id, name, format = "3dm", sha256 = sha, size = info.Length, sourceApplication = "rhino" }, token, ct);
        var session = await Post($"/api/imports/{id}/upload", new { }, token, ct);
        var url = new Uri(_origin, session.GetProperty("uploadUrl").GetString()!);

        progress?.Report("Uploading");
        await using (var file = File.OpenRead(filePath))
        {
            using var put = new HttpRequestMessage(HttpMethod.Put, url) { Content = new StreamContent(file) };
            put.Content.Headers.ContentLength = info.Length;
            // Direct-to-storage links are pre-signed: only our own server gets the bearer token.
            if (url.Host == _origin.Host && url.Port == _origin.Port) Authorize(put, token);
            if (session.TryGetProperty("headers", out var headers) && headers.ValueKind == JsonValueKind.Object)
                foreach (var h in headers.EnumerateObject()) put.Headers.TryAddWithoutValidation(h.Name, h.Value.GetString());
            using var response = await _http.SendAsync(put, ct);
            if (!response.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
        }

        await Post($"/api/imports/{id}/upload/complete", new { }, token, ct);
        progress?.Report("Converting");
        await Post($"/api/imports/{id}/submit", new { mode = "all-supported" }, token, ct);
        await WaitConverted(id, token, ct);
        var done = await Post($"/api/imports/{id}/complete", new { }, token, ct);
        return new Uri(_origin, done.GetProperty("path").GetString()!);
    }

    async Task WaitConverted(string id, string? token, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + _convertTimeout;
        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_origin, $"/api/imports/{id}"));
            Authorize(request, token);
            using var response = await _http.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)response.StatusCode, body);
            using var doc = JsonDocument.Parse(body);
            var state = doc.RootElement.GetProperty("state").GetString();
            if (state is "converted" or "ready") return;
            if (state is "failed" or "cancelled")
                throw new PlinthApiException("IMPORT_FAILED", doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m)
                    ? m.GetString()! : "Plinth could not convert this model.");
            if (state == "outcome-unknown")
                throw new PlinthApiException("OUTCOME_UNKNOWN", "Plinth did not confirm the import. Check your documents before sending again.");
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Plinth is still converting; check your documents in a few minutes.");
            await Task.Delay(_pollInterval, ct);
        }
    }

    async Task<JsonElement> Post(string path, object body, string? token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_origin, path)) { Content = JsonContent.Create(body) };
        Authorize(request, token);
        using var response = await _http.SendAsync(request, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)response.StatusCode, text);
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    static void Authorize(HttpRequestMessage request, string? token)
    {
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
