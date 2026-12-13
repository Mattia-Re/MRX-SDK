namespace MRX.Reflection;

/// <summary>Provides extension methods for <see cref="Nullable"/>.</summary>
public static class NullableExtensions
{
    extension(Nullable)
    {
        /// <summary>
        /// Unwraps a <see cref="Nullable{T}"/> type or returns the input if it's not nullable.
        /// </summary>
        /// <param name="type">The type to unwrap.</param>
        /// <returns>The underlying type or the input if it's not nullable.</returns>
        public static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;
    }
}