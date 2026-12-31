using MRX.Reflection.Attributes;

namespace MRX.UI.ErrorsAutoWiring.Wiring;

/// <summary>Claims the root (<c>$</c>) errors with a given code, including identity errors, for a property. Apply it more than once to claim several codes.</summary>
/// <remarks>The declaring class must be marked with <see cref="ScannedAttribute"/>.</remarks>
/// <param name="code">The error code, e.g. <c>DuplicateEmail</c>.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public class ErrorCodeAttribute(string code) : ScannedAttribute
{
    /// <summary>The claimed error code.</summary>
    public string Code { get; set; } = code;
}