using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using MRX.Core.Common.Errors;
using MRX.Core.Common.ModelBinding;
using MRX.Core.ModelBinding;
using MRX.Core.ModelBinding.Attributes;
using JsonPathMatching = MRX.Json.Path.JsonPathMatching;

namespace MRX.Core.Errors;

/// <summary>The parts of the coded errors response format shared by controller results and exception handling.</summary>
internal static class CodedErrorsFormat
{
    /// <summary>The default detail of validation errors.</summary>
    public const string ValidationDetail = "One or more validation errors occurred";

    /// <summary>The standard phrase of a status code, or <see langword="null" /> if it has none.</summary>
    public static string? DefaultTitle(int statusCode) =>
        ReasonPhrases.GetReasonPhrase(statusCode) is { Length: > 0 } phrase ? phrase : null;

    /// <summary>
    ///     Applies the <see cref="ModelBindingOptions.ErrorKeyNamingPolicy" /> configured in the SDK options to every
    ///     JSON path token of the error keys, so they match the casing of model binding validation errors (ADR-001).
    ///     Keys that collapse to the same value are merged. The root key (<c>$</c>) has no word tokens and is untouched.
    /// </summary>
    public static Dictionary<string, CodedError[]> NormalizeKeys(HttpContext? httpContext,
        IEnumerable<KeyValuePair<string, CodedError[]>> errors)
    {
        ModelBindingOptions? options = httpContext?.RequestServices
            .GetService<IOptions<ModelBindingOptions>>()?.Value;

        if (options is null)
            return errors.ToDictionary();

        return errors
            .GroupBy(e => FormatKey(e.Key, options))
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Value).ToArray());
    }

    /// <summary>Applies the <see cref="ModelBindingOptions.ErrorKeyNamingPolicy" /> to every token of a key.</summary>
    public static string FormatKey(string key, ModelBindingOptions options) =>
        JsonPathMatching.JsonPathKeys().Replace(key, m => options.ErrorKeyNamingPolicy.ConvertName(m.Value));

    /// <summary>Whether the endpoint prefixes error keys with their binding source.</summary>
    public static bool IsDisambiguated(IEnumerable<object>? endpointMetadata) =>
        endpointMetadata?.OfType<DisambiguateAttribute>().Any() ?? false;

    /// <summary>
    ///     Sets the "X-Disambiguated" header if absent. The client requires it to map keyed errors.
    /// </summary>
    public static void AddDisambiguatedHeader(HttpResponse response, IEnumerable<object>? endpointMetadata)
    {
        response.Headers.TryAdd(CodedErrorsProtocol.DisambiguatedHeader,
            new StringValues(IsDisambiguated(endpointMetadata) ? "true" : "false"));
    }
}