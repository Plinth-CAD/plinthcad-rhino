using System.Text.Json;

namespace PlinthRhino.Logic;

/// <summary>A refusal from Plinth, in words a user can read. <see cref="UpgradePath"/> is set when a plan limit caused it.</summary>
public sealed class PlinthApiException : Exception
{
    public PlinthApiException(string code, string message, string? upgradePath = null) : base(message)
    {
        Code = code;
        UpgradePath = upgradePath;
    }

    public string Code { get; }
    public string? UpgradePath { get; }

    /// <summary>Reads Plinth's <c>{"error":{code,message,details}}</c> body; falls back to the HTTP status.</summary>
    public static PlinthApiException FromResponse(int status, string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var error = doc.RootElement.GetProperty("error");
            var code = error.TryGetProperty("code", out var c) ? c.GetString() ?? "ERROR" : "ERROR";
            var message = error.TryGetProperty("message", out var m) ? m.GetString() ?? $"HTTP {status}" : $"HTTP {status}";
            string? upgrade = null;
            if (error.TryGetProperty("details", out var d) && d.ValueKind == JsonValueKind.Object
                && d.TryGetProperty("upgrade", out var u) && u.TryGetProperty("url", out var url))
                upgrade = url.GetString();
            return new PlinthApiException(code, message, upgrade);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new PlinthApiException("HTTP_" + status, $"Plinth answered HTTP {status}.");
        }
    }
}
