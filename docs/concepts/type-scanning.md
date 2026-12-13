# Type Scanning

## What it is

`MRX.Reflection` finds the properties you have opted in on an object graph, and tells you which object
each one belongs to. `MRX.UI.ErrorsAutoWiring` uses it to place
[identity errors](identity-errors.md), and you can use it on its own:

```
dotnet add package MRX.Reflection
```

## Marking types

[`ScannedAttribute`](xref:MRX.Reflection.Attributes.ScannedAttribute) goes on both the type and the
properties to scan. Unmarked types and properties are ignored.

```csharp
[Scanned]
public class Order
{
    [Scanned]
    public string Reference { get; set; } = "";

    [Scanned]
    public Address ShippingAddress { get; set; } = new();

    public string InternalNote { get; set; } = "";
}

[Scanned]
public class Address
{
    [Scanned]
    public string City { get; set; } = "";
}
```

An attribute deriving from `ScannedAttribute` marks a property too, so you can attach your own data to
a scanned property without repeating `[Scanned]`:

```csharp
[AttributeUsage(AttributeTargets.Property)]
public sealed class LabelAttribute(string label) : ScannedAttribute
{
    public string Label { get; } = label;
}
```

## Scanning an object

[`TypeScanner.ScanObject`](xref:MRX.Reflection.TypeScanner) passes your selector a span of
`KeyValuePair<object, PropertyInfo>`, pairing each property with the instance it was found on:

```csharp
ITypeScanner scanner = scannerFactory.Create(order);

string[] names = scanner.ScanObject(finds =>
{
    List<string> result = [];

    foreach ((object instance, PropertyInfo property) in finds)
        result.Add($"{instance.GetType().Name}.{property.Name}");

    return result.ToArray();
});

// Order.Reference, Address.City
```

## What gets reported

| Property | Behaviour |
| --- | --- |
| Primitive, enum, string, number, date, `Guid`, `Uri` or `Version` | Reported, even when `null` |
| Collection | Reported, even when `null`. Its elements are not scanned |
| Any other type | Not reported itself: its value is scanned if its runtime type is marked |
| Declared as `object` or an interface, holding a simple value or collection | Reported |

- Each object is scanned once, so circular references are safe.
- Scanning deeper than 100 levels throws an `InvalidOperationException`.
- A property that can't be read, for example because its getter throws, causes a
  [`PropertyGetterException`](xref:MRX.Reflection.PropertyGetterException) holding the original
  exception.
- Indexers are ignored.

## Dependency injection

Register the factory, which also registers the cache it depends on with its default options:

```csharp
builder.Services.AddMrxTypeScannerFactory();
```

Then inject [`ITypeScannerFactory`](xref:MRX.Reflection.Abstractions.ITypeScannerFactory).
`AddErrorsAutoWiringServices` already makes this registration.

## Caching

The properties of each type are looked up once and kept in a thread-safe
[`TypeCache`](xref:MRX.Reflection.Caching.TypeCache), which holds 1024 types by default and evicts the
least recently used one when full. To change the capacity, or set it to `0` to disable eviction, call
`AddMrxReflectionCache` yourself, before or after the other registrations:

```csharp
builder.Services.AddMrxReflectionCache(options => options.Capacity = 4096);
```
