namespace MRX.Core.Common.Errors;

/// <summary>
/// The problem types shared by MRX servers and clients.
/// </summary>
public static class ErrorTypes
{
    /// <summary>The request failed validation.</summary>
    public const string InvalidRequest = "/errors/invalid-request";
    /// <summary>ASP.NET Core Identity errors, carried only under the root (<c>$</c>) key.</summary>
    public const string IdentityErrors = "/errors/identity-errors";
}