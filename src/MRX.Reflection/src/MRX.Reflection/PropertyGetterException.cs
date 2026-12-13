using System.Reflection;

namespace MRX.Reflection;

/// <summary>
///     The exception thrown when reading a property value through reflection fails, either because the property's
///     getter threw or because the value cannot be read through reflection (e.g. a <see cref="Span{T}"/> property).
/// </summary>
/// <param name="target">The object the property was read from.</param>
/// <param name="property">The property whose value could not be read.</param>
/// <param name="innerException">The exception thrown by the getter or by reflection.</param>
public class PropertyGetterException(object target, PropertyInfo property, Exception innerException)
    : Exception(
        $"Reading property '{property.DeclaringType?.Name}.{property.Name}' threw {innerException.GetType().Name}: {innerException.Message}",
        innerException)
{
    /// <summary>The object the property was read from.</summary>
    public object Target { get; } = target;

    /// <summary>The property whose value could not be read.</summary>
    public PropertyInfo Property { get; } = property;
}
