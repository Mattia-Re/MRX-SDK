using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Components.Forms;
using MRX.Core.Common.ModelBinding;
using MRX.Reflection.Abstractions;
using MRX.UI.ErrorsAutoWiring.Abstractions;
using MRX.UI.ErrorsAutoWiring.Http;

namespace MRX.UI.ErrorsAutoWiring.Wiring;

/// <summary><see cref="IErrorMappingFactory"/> implementation which places each identity error on the properties claiming its code with
/// <see cref="IdentityCodeAttribute"/>, or on <see cref="DataBindingSources.RootError"/> if no property claims it.</summary>
/// <param name="scannerFactory">Creates the scanners used to find the claiming properties.</param>
public class IdentityErrorsMappingFactory(ITypeScannerFactory scannerFactory) : IErrorMappingFactory
{
    private readonly Dictionary<Type, Dictionary<FieldIdentifier, IdentityCodeAttribute[]>> _typeBindsCache = [];
    
    /// <inheritdoc />
    /// <remarks>Error keys and <paramref name="disambiguated"/> are ignored: only the error codes are used.</remarks>
    /// <exception cref="InvalidOperationException">The model of <paramref name="editContext"/> is not a <see cref="DataBindingSources"/>.</exception>
    public Dictionary<FieldIdentifier, List<CodedError>> CreateErrorFieldMap(EditContext editContext, Dictionary<string, CodedError[]> errors, bool disambiguated)
    {
        // We only know how to operate on a DataBindingSources object as it is the required EditContext model type
        // to hold request data
        if (editContext.Model is not DataBindingSources sources)
            throw new InvalidOperationException($"The EditContext model was not a DataBindingSources object");

        Dictionary<FieldIdentifier, List<CodedError>> map = [];
        ILookup<string, CodedError> errorsByCode = errors.Values
            .SelectMany(e => e)
            .ToLookup(e => e.Code);
        HashSet<string> claimedCodes = [];

        foreach (object src in sources.OfType<object>())
        {
            // Grab all properties that are bound to an identity error and create the map
            ITypeScanner sc = scannerFactory.Create(src);
            sc.ScanObject(infoSpan =>
            {
                foreach ((object instance, PropertyInfo info) in infoSpan)
                {
                    List<CodedError> matched = [];

                    foreach (IdentityCodeAttribute attr in info.GetCustomAttributes<IdentityCodeAttribute>())
                    {
                        matched.AddRange(errorsByCode[attr.Code]);
                        claimedCodes.Add(attr.Code);
                    }

                    if (matched.Count > 0)
                        map[new FieldIdentifier(instance, info.Name)] = matched;
                }

                return Task.CompletedTask;
            });
        }

        // Errors that no property claims are shown as root errors
        List<CodedError> unclaimed = errorsByCode
            .Where(g => !claimedCodes.Contains(g.Key))
            .SelectMany(g => g)
            .ToList();

        if (unclaimed.Count > 0)
            map[new FieldIdentifier(sources, nameof(DataBindingSources.RootError))] = unclaimed;

        return map;
    }
}