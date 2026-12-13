namespace MRX.Reflection.Attributes;

/// <summary>
/// Opts a type or a property into scanning by <see cref="TypeScanner"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
///     <item>
///         <description>
///         On a class or struct: instances of the type (or of a derived type) will be scanned, including the root
///         object passed to <see cref="TypeScanner"/>. Instances of unmarked types are never scanned.
///         </description>
///     </item>
///     <item>
///         <description>
///         On a property: the property is considered by the scan. Unmarked properties are ignored.
///         </description>
///     </item>
/// </list>
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property)]
public class ScannedAttribute : Attribute;
