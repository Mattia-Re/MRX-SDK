namespace MRX.Reflection.Caching;

/// <summary>
/// Options for <see cref="TypeCache"/>.
/// </summary>
public class TypeCacheOptions
{
    /// <summary>
    /// The default value of <see cref="Capacity"/>.
    /// </summary>
    public const int DefaultCapacity = 1024;

    /// <summary>
    /// The maximum number of types kept in the cache. When the cache is full, the least recently used type is evicted.
    /// Set to <c>0</c> to disable eviction. Defaults to <see cref="DefaultCapacity"/>.
    /// </summary>
    public int Capacity { get; set; } = DefaultCapacity;
}
