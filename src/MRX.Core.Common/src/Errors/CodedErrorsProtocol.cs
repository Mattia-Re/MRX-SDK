namespace MRX.Core.Common.Errors;

/// <summary>The names that MRX servers and clients must agree on to exchange coded errors.</summary>
public static class CodedErrorsProtocol
{
    /// <summary>The key of errors that belong to no specific field.</summary>
    public const string RootKey = "$";

    /// <summary>The problem details extension holding the errors by key.</summary>
    public const string ErrorsExtension = "errors";

    /// <summary>The response header telling whether error keys are prefixed with their binding source.</summary>
    public const string DisambiguatedHeader = "X-Disambiguated";
}