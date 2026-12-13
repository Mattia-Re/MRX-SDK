using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using MRX.Reflection.Abstractions;
using MRX.Reflection.Abstractions.Caching;
using MRX.Reflection.Attributes;
using MRX.Reflection.Caching;

namespace MRX.Reflection;

/// <summary>
/// Scans an object graph for properties opted in with <see cref="ScannedAttribute"/>.
/// </summary>
/// <param name="model">The root object to scan.</param>
/// <param name="cache">The cache of scannable properties per type, usually the shared singleton.</param>
public class TypeScanner(object model, ITypeCache? cache) : ITypeScanner
{
    private const int MaxScanDepth = 100;

    /// <summary>
    /// Scans an object for public instance properties and lets an arbitrary selector build the result.
    /// </summary>
    /// <remarks>
    /// Only objects whose type is marked with <see cref="ScannedAttribute"/>, starting from the root, are scanned, and
    /// only their properties marked with <see cref="ScannedAttribute"/> are considered:
    /// <list type="bullet">
    ///     <item><description>
    ///     Properties of simple types (primitives, enums, strings, dates, etc.) and collections are reported as leaves,
    ///     including when their value is null. Collection elements are not scanned.
    ///     </description></item>
    ///     <item><description>
    ///     Any other property is read, and its value is scanned recursively if its runtime type is marked. Null values and
    ///     values of unmarked types are skipped. A property declared as object or interface holding a leaf value at
    ///     runtime is reported as a leaf.
    ///     </description></item>
    /// </list>
    /// </remarks>
    /// <param name="selector">
    /// A selector function responsible for building the result of the operation. The selector is passed a span of
    /// KVPs keyed by the object instance where the property was found.
    /// </param>
    /// <returns>A result determined by the specified selector.</returns>
    public TResult ScanObject<TResult>(Func<ReadOnlySpan<KeyValuePair<object, PropertyInfo>>, TResult> selector)
    {
        List<KeyValuePair<object, PropertyInfo>> finds = [];
        ScanObject(finds, new HashSet<object>(ReferenceEqualityComparer.Instance), 0);
        return selector(CollectionsMarshal.AsSpan(finds));
    }

    private void ScanObject(List<KeyValuePair<object, PropertyInfo>> found, HashSet<object> visited, int depth)
    {
        InvalidOperationException.ThrowIfTooDeep(depth, MaxScanDepth);

        PropertyInfo[] properties = GetScannableProperties(model.GetType());
        if (properties.Length == 0) return;

        // Skip objects that were already scanned to avoid circular dependencies
        if (!visited.Add(model)) return;

        foreach (PropertyInfo p in properties)
        {
            // A simple type and collections are considered leaves, and they will not be scanned further
            if (IsLeaf(p.PropertyType))
            {
                found.Add(new KeyValuePair<object, PropertyInfo>(model, p));
                continue;
            }

            object? child = GetValue(p, model);
            if (child is null) continue;

            // A property declared as object/interface may hold a leaf value at runtime
            if (IsLeaf(child.GetType()))
            {
                found.Add(new KeyValuePair<object, PropertyInfo>(model, p));
                continue;
            }

            // Recursively scan complex types; unmarked types yield no properties
            new TypeScanner(child, cache).ScanObject(found, visited, depth + 1);
        }
    }

    /// <summary>
    /// Reads a property value.
    /// </summary>
    /// <exception cref="PropertyGetterException">
    /// The getter threw, or the value cannot be read through reflection. The original exception is the inner exception.
    /// </exception>
    private static object? GetValue(PropertyInfo p, object target)
    {
        try
        {
            return p.GetValue(target);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            // Unwrap so the inner exception is the one the getter actually threw
            throw new PropertyGetterException(target, p, ex.InnerException);
        }
        catch (Exception ex)
        {
            // Reflection failures, e.g. NotSupportedException for ref struct (Span<T>) properties
            throw new PropertyGetterException(target, p, ex);
        }
    }

    private PropertyInfo[] GetScannableProperties(Type type)
    {
        if (cache is not null)
            return cache.GetOrAdd(
                type,
                static t => GetScannablePropertiesCore(t));

        return GetScannablePropertiesCore(type);
    }

    /// <summary>
    /// Gets the readable, non-indexer public instance properties marked with <see cref="ScannedAttribute"/> on the
    /// specified type, or an empty array if the type itself is not marked.
    /// </summary>
    private static PropertyInfo[] GetScannablePropertiesCore(Type type)
        => !type.IsDefined(typeof(ScannedAttribute), true)
            ? []
            : type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanRead
                            && p.GetIndexParameters().Length == 0
                            && Attribute.IsDefined(p, typeof(ScannedAttribute), true))
                .ToArray();

    private static bool IsLeaf(Type type)
    {
        return IsSimple(type) || IsCollection(type);
    }

    private static bool IsCollection(Type type)
    {
        return typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static bool IsSimple(Type type)
    {
        Type t = Nullable.Unwrap(type);

        return t.IsPrimitive
               || t.IsEnum
               || t == typeof(string)
               || t == typeof(decimal)
               || t == typeof(Half)
               || t == typeof(Int128)
               || t == typeof(UInt128)
               || t == typeof(BigInteger)
               || t == typeof(DateTime)
               || t == typeof(DateTimeOffset)
               || t == typeof(DateOnly)
               || t == typeof(TimeOnly)
               || t == typeof(TimeSpan)
               || t == typeof(Guid)
               || t == typeof(Uri)
               || t == typeof(Version);
    }
}