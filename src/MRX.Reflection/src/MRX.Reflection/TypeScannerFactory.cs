using MRX.Reflection.Abstractions;
using MRX.Reflection.Abstractions.Caching;
using MRX.Reflection.Caching;

namespace MRX.Reflection;

/// <summary>Creates <see cref="TypeScanner"/> instances which share the same <see cref="ITypeCache"/>.</summary>
/// <param name="cache">The cache passed to every scanner.</param>
public class TypeScannerFactory(ITypeCache cache) : ITypeScannerFactory
{
    /// <summary>
    /// Creates a <see cref="TypeScanner"/> with the configured <see cref="ITypeCache"/>.
    /// </summary>
    public ITypeScanner Create(object model) => new TypeScanner(model, cache);
}