using MRX.Core.Common.ModelBinding;

namespace MRX.Core.Common.Errors;

/// <summary>Builds the errors by key carried by a coded errors response.</summary>
internal static class CodedErrorsGrouping
{
    /// <summary>Puts every error under the root key.</summary>
    public static Dictionary<string, CodedError[]> UnderRoot(IEnumerable<CodedError> errors) =>
        new() { [CodedErrorsProtocol.RootKey] = [.. errors] };

    /// <summary>Groups the errors sharing a key.</summary>
    public static Dictionary<string, CodedError[]> ByKey(IEnumerable<(string Key, CodedError Error)> errors) =>
        errors.GroupBy(e => e.Key).ToDictionary(g => g.Key, g => g.Select(e => e.Error).ToArray());
}