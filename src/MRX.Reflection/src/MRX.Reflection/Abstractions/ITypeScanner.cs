using System.Reflection;

namespace MRX.Reflection.Abstractions;

/// <summary>Scans an object graph for properties opted in with <see cref="Attributes.ScannedAttribute"/>.</summary>
public interface ITypeScanner
{
    /// <summary>Scans the object graph and lets <paramref name="selector"/> build the result.</summary>
    /// <param name="selector">Receives each scanned property, keyed by the object instance declaring it.</param>
    /// <returns>The result of <paramref name="selector"/>.</returns>
    TResult ScanObject<TResult>(Func<ReadOnlySpan<KeyValuePair<object, PropertyInfo>>, TResult> selector);
}