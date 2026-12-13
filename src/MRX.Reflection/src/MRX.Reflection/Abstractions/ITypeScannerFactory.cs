namespace MRX.Reflection.Abstractions;

/// <summary>Creates <see cref="ITypeScanner"/> instances for the objects to scan.</summary>
public interface ITypeScannerFactory
{
    /// <summary>Creates a scanner over <paramref name="model"/>.</summary>
    /// <param name="model">The root object to scan.</param>
    ITypeScanner Create(object model);
}