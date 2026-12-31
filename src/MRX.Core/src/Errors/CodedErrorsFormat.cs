using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using MRX.Core.Common.ModelBinding;
using MRX.Core.ModelBinding;
using MRX.Core.ModelBinding.Attributes;
using JsonPathMatching = MRX.Json.Path.JsonPathMatching;

namespace MRX.Core.Errors;

/// <summary>The parts of the coded errors response format shared by controller results and exception handling.</summary>
internal static class CodedErrorsFormat
{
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
            .GroupBy(e => JsonPathMatching.JsonPathKeys()
                .Replace(e.Key, m => options.ErrorKeyNamingPolicy.ConvertName(m.Value)))
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Value).ToArray());
    }

    /// <summary>
    ///     Sets the "X-Disambiguated" header if absent. The client requires it to map keyed errors, and the validator
    ///     only sets it during model validation.
    /// </summary>
    public static void AddDisambiguatedHeader(HttpResponse response, IEnumerable<object>? endpointMetadata)
    {
        bool disambiguated = endpointMetadata?.OfType<DisambiguateAttribute>().Any() ?? false;
        response.Headers.TryAdd("X-Disambiguated", new StringValues(disambiguated.ToString().ToLowerInvariant()));
    }
}
