using MRX.Reflection.Attributes;

namespace MRX.UI.ErrorsAutoWiring.Wiring;

/// <summary>Claims the identity errors with a given code for a property. Apply it more than once to claim several codes.</summary>
/// <remarks>The declaring class must be marked with <see cref="ScannedAttribute"/>.</remarks>
/// <param name="code">The <c>IdentityError</c> code, e.g. <c>DuplicateEmail</c>.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public class IdentityCodeAttribute(string code) : ScannedAttribute
{
    /// <summary>The claimed identity error code.</summary>
    public string Code { get; set; } = code;
}