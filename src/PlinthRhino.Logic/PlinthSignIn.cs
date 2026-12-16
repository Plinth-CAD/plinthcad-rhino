using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;

namespace PlinthRhino.Logic;

/// <summary>
/// Browser sign-in to Plinth: dynamic client registration, authorization code with PKCE, loopback redirect.
/// The token lives in memory only; nothing is written to disk.
/// </summary>
public sealed class PlinthSignIn
{
    readonly HttpClient _http;
    readonly Uri _origin;

    public PlinthSignIn(HttpClient http, Uri origin) { _http = http; _origin = origin; }

    public static bool IsLoopback(Uri uri) => uri.IsLoopback;

    public Uri AuthorizeUrl(string clientId, string redirect, string challenge, string state)
    {
        var query = string.Join("&", new Dictionary<string, string>
        {
            ["response_type"] = "code", ["client_id"] = clientId, ["redirect_uri"] = redirect,
            ["code_challenge"] = challenge, ["code_challenge_method"] = "S256", ["state"] = state,
            ["resource"] = new Uri(_origin, "/mcp").ToString(), ["scope"] = "formyra",
        }.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return new Uri(_origin, "/oauth/authorize?" + query);
    }

    /// <summary>
    /// Returns an access token, or null when the server has no sign-in and is on this machine (a local dev stack).
    /// A remote server without sign-in is an error: nothing is ever sent to it unauthenticated.
    /// </summary>
    public async Task<string?> GetTokenAsync(Func<Uri, Task> openBrowser, TimeSpan timeout, CancellationToken ct)
    {
        using (var probe = await _http.GetAsync(new Uri(_origin, "/.well-known/oauth-authorization-server"), ct))
        {
            if (probe.StatusCode == HttpStatusCode.NotFound)
                return IsLoopback(_origin) ? null : throw new PlinthApiException("NO_SIGN_IN", "This Plinth server offers no sign-in.");
            if (!probe.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)probe.StatusCode, await probe.Content.ReadAsStringAsync(ct));
        }

        var port = FreePort();
        var redirect = $"http://127.0.0.1:{port}/callback";
        var clientId = await RegisterAsync(redirect, ct);
        var verifier = Pkce.NewSecret();
        var state = Pkce.NewSecret();

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        await openBrowser(AuthorizeUrl(clientId, redirect, Pkce.Challenge(verifier), state));
        var code = await WaitForCodeAsync(listener, state, timeout, ct);
        return await ExchangeAsync(clientId, redirect, code, verifier, ct);
    }

    static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        try { return ((IPEndPoint)probe.LocalEndpoint).Port; } finally { probe.Stop(); }
    }

    async Task<string> RegisterAsync(string redirect, CancellationToken ct)
    {
        using var response = await _http.PostAsJsonAsync(new Uri(_origin, "/oauth/register"),
            new { redirect_uris = new[] { redirect }, client_name = PlinthInfo.Name }, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)response.StatusCode, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("client_id").GetString()!;
    }

    static async Task<string> WaitForCodeAsync(HttpListener listener, string state, TimeSpan timeout, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        using var stop = cts.Token.Register(listener.Stop);
        HttpListenerContext context;
        try { context = await listener.GetContextAsync(); }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            throw new TimeoutException("Sign-in was not finished in time.");
        }
        var page = "<html><body style=\"font-family:sans-serif\">You can close this tab and return to Rhino.</body></html>"u8.ToArray();
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = page.Length;
        await context.Response.OutputStream.WriteAsync(page, ct);
        context.Response.Close();
        return OAuthCallback.ParseCode(context.Request.Url!, state);
    }

    async Task<string> ExchangeAsync(string clientId, string redirect, string code, string verifier, CancellationToken ct)
    {
        using var response = await _http.PostAsync(new Uri(_origin, "/oauth/token"), new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code", ["code"] = code, ["code_verifier"] = verifier, ["client_id"] = clientId,
            ["redirect_uri"] = redirect, ["resource"] = new Uri(_origin, "/mcp").ToString(),
        }), ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw PlinthApiException.FromResponse((int)response.StatusCode, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString()!;
    }
}
