namespace MRX.Reflection;

/// <summary>Provides throw helpers for <see cref="InvalidOperationException"/>.</summary>
public static class InvalidOperationExceptionExtensions
{
    extension(InvalidOperationException)
    {
        /// <summary>Throws if <paramref name="depth"/> has reached <paramref name="maxDepth"/>.</summary>
        /// <exception cref="InvalidOperationException"><paramref name="depth"/> is at least <paramref name="maxDepth"/>.</exception>
        public static void ThrowIfTooDeep(int depth, int maxDepth)
        {
            if (depth >= maxDepth)
                throw new InvalidOperationException($"Maximum depth of {maxDepth} exceeded");
        }
    }
}