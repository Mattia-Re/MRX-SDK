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
    : Exception("One or more errors occurred")
{
    /// <summary>Creates an exception carrying <paramref name="errors" /> under the root (<c>$</c>) key.</summary>
    /// <param name="errors">The coded errors.</param>
    public CodedErrorsException(params IEnumerable<CodedError> errors)
        : this(new Dictionary<string, CodedError[]> { ["$"] = [.. errors] })
    {
    }

    /// <summary>Creates an exception where each error is associated to the given key.</summary>
    /// <param name="errors">The errors, each paired with its key. Errors sharing a key are grouped.</param>
    public CodedErrorsException(params (string Key, CodedError Error)[] errors)
        : this(errors.GroupBy(e => e.Key).ToDictionary(g => g.Key, g => g.Select(e => e.Error).ToArray()))
    {
    }

    /// <summary>The errors by key.</summary>
    public IReadOnlyDictionary<string, CodedError[]> Errors { get; } = errors;

    /// <summary>The problem type; defaults to <see cref="ErrorTypes.InvalidRequest" />.</summary>
    public string Type { get; init; } = ErrorTypes.InvalidRequest;

    /// <summary>The HTTP status code; defaults to 400.</summary>
    public int StatusCode { get; init; } = 400;

    /// <summary>The problem title; defaults to "Bad request".</summary>
    public string Title { get; init; } = "Bad request";

    /// <summary>The problem detail; defaults to a generic message.</summary>
    public string Detail { get; init; } = "One or more errors occurred";
}
