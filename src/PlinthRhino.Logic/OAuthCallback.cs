using System.Web;

namespace PlinthRhino.Logic;

public static class OAuthCallback
{
    /// <summary>Returns the authorization code from the redirect, or throws when it was denied, tampered with, or stale.</summary>
    public static string ParseCode(Uri callback, string expectedState)
    {
        var query = HttpUtility.ParseQueryString(callback.Query);
        if (query["state"] != expectedState) throw new InvalidOperationException("Sign-in response did not match this request.");
        if (query["error"] is { Length: > 0 } error)
            throw new InvalidOperationException(error == "access_denied" ? "Sign-in was cancelled." : $"Sign-in failed: {error}.");
        return query["code"] is { Length: > 0 } code ? code : throw new InvalidOperationException("Sign-in returned no code.");
    }
}
