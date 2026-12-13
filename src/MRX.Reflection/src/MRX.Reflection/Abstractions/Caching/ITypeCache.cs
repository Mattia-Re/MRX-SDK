using System.Reflection;

namespace MRX.Reflection.Abstractions.Caching;

/// <summary>A cache of the scannable properties of each type.</summary>
public interface ITypeCache
{
    /// <summary>
    /// The maximum number of cached types, or <c>0</c> if eviction is disabled.
    /// </summary>
    int Capacity { get; }
    
    /// <summary>
    /// The number of types currently cached.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// Gets the cached properties of a type, computing and caching them first if needed.
    /// </summary>
    /// <param name="type">The type to look up.</param>
    /// <param name="factory">Computes the properties of a type that isn't cached.</param>
    /// <returns>The cached properties of <paramref name="type"/>.</returns>
    PropertyInfo[] GetOrAdd(Type type, Func<Type, PropertyInfo[]> factory);
    
    /// <summary>
    /// Determines whether a type is currently cached, without affecting its eviction order.
    /// </summary>
    bool Contains(Type type);
    
    /// <summary>
    /// Removes all cached types.
    /// </summary>
    void Clear();
}