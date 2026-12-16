using System.Security.Cryptography;
using System.Text;

namespace PlinthRhino.Logic;

/// <summary>OAuth PKCE (RFC 7636, S256) values for one sign-in.</summary>
public static class Pkce
{
    static string B64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string NewSecret() => B64Url(RandomNumberGenerator.GetBytes(32));

    public static string Challenge(string verifier) => B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
}
