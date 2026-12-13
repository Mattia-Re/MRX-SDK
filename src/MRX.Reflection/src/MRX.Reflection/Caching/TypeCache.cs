using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Options;
using MRX.Reflection.Abstractions.Caching;

namespace MRX.Reflection.Caching;

/// <summary>
/// A thread-safe cache of the scannable properties of each type, shared by <see cref="TypeScanner"/> instances.
/// </summary>
/// <remarks>
/// The cache holds at most <see cref="Capacity"/> types and evicts the least recently used type when full. A capacity
/// of <c>0</c> disables eviction, so the cache grows with every distinct type scanned.
/// </remarks>
/// <inheritdoc />
public class TypeCache : ITypeCache
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, LinkedListNode<KeyValuePair<Type, PropertyInfo[]>>> _entries = [];

    // Most recently used entries at the front, eviction candidates at the back
    private readonly LinkedList<KeyValuePair<Type, PropertyInfo[]>> _usage = [];

    /// <summary>
    /// Creates a cache with the specified capacity.
    /// </summary>
    /// <param name="capacity">The maximum number of cached types, or <c>0</c> to disable eviction.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is negative.</exception>
    public TypeCache(int capacity = TypeCacheOptions.DefaultCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        Capacity = capacity;
    }

    /// <summary>
    /// Creates a cache configured by <see cref="TypeCacheOptions"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The configured capacity is negative.</exception>
    public TypeCache(IOptions<TypeCacheOptions> options) : this(options.Value.Capacity) { }

    /// <inheritdoc />
    public int Capacity { get; }
    
    /// <inheritdoc />
    public int Count
    {
        get
        {
            lock (_lock) return _entries.Count;
        }
    }

    /// <inheritdoc />
    public PropertyInfo[] GetOrAdd(Type type, Func<Type, PropertyInfo[]> factory)
    {
        lock (_lock)
        {
            if (TryGetAndTouch(type, out PropertyInfo[]? cached)) return cached;
        }

        // Reflection runs outside the lock; if two threads race, the first one to store its result wins
        PropertyInfo[] value = factory(type);

        lock (_lock)
        {
            if (TryGetAndTouch(type, out PropertyInfo[]? cached)) return cached;

            if (Capacity > 0 && _entries.Count >= Capacity)
            {
                LinkedListNode<KeyValuePair<Type, PropertyInfo[]>> lru = _usage.Last!;
                _usage.RemoveLast();
                _entries.Remove(lru.Value.Key);
            }

            _entries[type] = _usage.AddFirst(new KeyValuePair<Type, PropertyInfo[]>(type, value));
            return value;
        }
    }

    /// <inheritdoc />
    public bool Contains(Type type)
    {
        lock (_lock) return _entries.ContainsKey(type);
    }
    
    /// <inheritdoc />
    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
            _usage.Clear();
        }
    }

    /// <summary>
    /// Get the value and move it to the front of the list.
    /// </summary>
    private bool TryGetAndTouch(Type type, [NotNullWhen(true)] out PropertyInfo[]? value)
    {
        if (!_entries.TryGetValue(type, out LinkedListNode<KeyValuePair<Type, PropertyInfo[]>>? node))
        {
            value = null;
            return false;
        }

        // Move to the front so it's evicted last
        if (node != _usage.First)
        {
            _usage.Remove(node);
            _usage.AddFirst(node);
        }

        value = node.Value.Value;
        return true;
    }
}
