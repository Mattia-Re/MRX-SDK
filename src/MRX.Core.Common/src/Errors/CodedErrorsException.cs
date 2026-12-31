using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Common.Errors;

/// <summary>
///     Thrown to fail the current request with coded errors. It has no ASP.NET Core dependency, so any application layer
///     can throw it. Derive from it to give a failure its own type and defaults.
/// </summary>
/// <param name="errors">
///     The errors by key: a JSON path such as <c>address.street</c>, or <c>$</c> for errors that belong to no key.
/// </param>
public class CodedErrorsException(IReadOnlyDictionary<string, CodedError[]> errors)
    : Exception(DefaultDetail)
{
    private const string DefaultDetail = "One or more errors occurred";

    /// <summary>Creates an exception carrying <paramref name="errors" /> under the root (<c>$</c>) key.</summary>
    /// <param name="errors">The coded errors.</param>
    public CodedErrorsException(params IEnumerable<CodedError> errors)
        : this(CodedErrorsGrouping.UnderRoot(errors))
    {
    }

    /// <summary>Creates an exception where each error is associated to the given key.</summary>
    /// <param name="errors">The errors, each paired with its key. Errors sharing a key are grouped.</param>
    public CodedErrorsException(params (string Key, CodedError Error)[] errors)
        : this(CodedErrorsGrouping.ByKey(errors))
    {
    }

    /// <summary>Creates an exception with the given status code, carrying errors by key.</summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="errors">The errors by key.</param>
    public CodedErrorsException(int statusCode, IReadOnlyDictionary<string, CodedError[]> errors)
        : this(errors)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    ///     Creates an exception with the given status code, carrying <paramref name="errors" /> under the root
    ///     (<c>$</c>) key.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="errors">The coded errors.</param>
    public CodedErrorsException(int statusCode, params IEnumerable<CodedError> errors)
        : this(errors)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    ///     Creates an exception with the given status code, where each error is associated to the given key.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="errors">The errors, each paired with its key. Errors sharing a key are grouped.</param>
    public CodedErrorsException(int statusCode, params (string Key, CodedError Error)[] errors)
        : this(errors)
    {
        StatusCode = statusCode;
    }

    /// <summary>The errors by key.</summary>
    public IReadOnlyDictionary<string, CodedError[]> Errors { get; } = errors;

    /// <summary>The problem type; defaults to <see cref="ErrorTypes.InvalidRequest" />.</summary>
    public string Type { get; init; } = ErrorTypes.InvalidRequest;

    /// <summary>The HTTP status code; defaults to 400.</summary>
    public int StatusCode { get; init; } = 400;

    /// <summary>
    ///     The problem title, or <see langword="null" /> (the default) for the standard phrase of
    ///     <see cref="StatusCode" />, e.g. "Conflict" for 409.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>The problem detail; defaults to a generic message.</summary>
    public string Detail { get; init; } = DefaultDetail;
}