using System.Reflection;
using MRX.Reflection.Attributes;
using MRX.Reflection.Caching;

namespace MRX.Reflection.Tests;

[Scanned]
file class Person
{
    [Scanned] public required string Name { get; set; }
    [Scanned] public required Address Address { get; set; }
    [Scanned] public List<Address> PreviousAddresses { get; set; } = [];
    [Scanned] public int[] Scores { get; set; } = [];
    [Scanned] public object? Tag { get; set; }
    [Scanned] public Person? Friend { get; set; }
    [Scanned] public string? Nickname { get; set; }
    public string Unmarked { get; set; } = string.Empty;
}

[Scanned]
file class Address
{
    [Scanned] public string City { get; set; } = string.Empty;
}

file class UnmarkedAddress
{
    [Scanned] public string City { get; set; } = string.Empty;
}

[Scanned]
file class Holder
{
    [Scanned] public UnmarkedAddress Address { get; set; } = new();
    [Scanned] public Type Kind { get; set; } = typeof(string);
}

[Scanned]
file record Location([property: Scanned] string City);

[Scanned]
file class Shipment
{
    [Scanned] public required Location From { get; init; }
    [Scanned] public required Location To { get; init; }
}

[Scanned]
file class Throwing
{
    [Scanned] public string Ok { get; set; } = "ok";
    [Scanned] public Address Broken => throw new InvalidOperationException();
}

[Scanned]
file class SpanHolder
{
    private readonly byte[] _data = new byte[4];
    [Scanned] public Span<byte> Data => _data;
}

[Scanned]
file class Base
{
    [Scanned] public virtual string Value { get; set; } = string.Empty;
}

file class Derived : Base
{
    public override string Value { get; set; } = string.Empty;
}

[Scanned]
file class WithIndexer
{
    [Scanned] public string Ok { get; set; } = "ok";
    [Scanned] public Address this[int i] => throw new InvalidOperationException();
}

public class TypeScannerTests
{
    private static readonly TypeCache Cache = new();

    private static List<KeyValuePair<object, PropertyInfo>> Scan(object model) =>
        new TypeScanner(model, Cache).ScanObject(s => s.ToArray().ToList());

    [Fact]
    public void ScanObject_returns_marked_properties_of_nested_objects()
    {
        Person p = new() { Name = "John Doe", Address = new Address { City = "New York" } };

        var finds = Scan(p);

        Assert.Contains(finds, f => ReferenceEquals(f.Key, p) && f.Value.Name == nameof(Person.Name));
        Assert.Contains(finds, f => ReferenceEquals(f.Key, p.Address) && f.Value.Name == nameof(Address.City));
        Assert.DoesNotContain(finds, f => f.Value.Name == nameof(Person.Address));
    }

    [Fact]
    public void ScanObject_ignores_unmarked_properties()
    {
        Person p = new() { Name = "John", Address = new Address() };

        var finds = Scan(p);

        Assert.DoesNotContain(finds, f => f.Value.Name == nameof(Person.Unmarked));
    }

    [Fact]
    public void ScanObject_returns_nothing_for_unmarked_root()
    {
        Assert.Empty(Scan(new UnmarkedAddress { City = "Rome" }));
    }

    [Fact]
    public void ScanObject_does_not_scan_unmarked_types()
    {
        Holder h = new();

        var finds = Scan(h);

        // Neither the unmarked DTO nor framework types like Type are scanned or reported
        Assert.Empty(finds);
    }

    [Fact]
    public void ScanObject_reports_collections_without_scanning_elements()
    {
        Address previous = new() { City = "Boston" };
        Person p = new() { Name = "John", Address = new Address(), PreviousAddresses = [previous], Scores = [1, 2] };

        var finds = Scan(p);

        Assert.Contains(finds, f => f.Value.Name == nameof(Person.PreviousAddresses));
        Assert.Contains(finds, f => f.Value.Name == nameof(Person.Scores));
        Assert.DoesNotContain(finds, f => ReferenceEquals(f.Key, previous));
        Assert.DoesNotContain(finds, f => f.Value.Name is "Count" or "Capacity" or "Length");
    }

    [Fact]
    public void ScanObject_uses_runtime_type_for_object_properties()
    {
        Person p = new() { Name = "John", Address = new Address(), Tag = 42 };

        var finds = Scan(p);

        Assert.Contains(finds, f => ReferenceEquals(f.Key, p) && f.Value.Name == nameof(Person.Tag));
    }

    [Fact]
    public void ScanObject_reports_null_leaves_but_not_null_complex_properties()
    {
        Person p = new() { Name = "John", Address = new Address(), Nickname = null, Tag = null, Friend = null };

        var finds = Scan(p);

        Assert.Contains(finds, f => ReferenceEquals(f.Key, p) && f.Value.Name == nameof(Person.Nickname));
        Assert.DoesNotContain(finds, f => f.Value.Name == nameof(Person.Tag));
        Assert.DoesNotContain(finds, f => f.Value.Name == nameof(Person.Friend));
    }

    [Fact]
    public void ScanObject_scans_distinct_but_equal_instances()
    {
        Shipment s = new() { From = new Location("Rome"), To = new Location("Rome") };

        var finds = Scan(s);

        Assert.Contains(finds, f => ReferenceEquals(f.Key, s.From));
        Assert.Contains(finds, f => ReferenceEquals(f.Key, s.To));
    }

    [Fact]
    public void ScanObject_handles_cycles()
    {
        Person a = new() { Name = "A", Address = new Address() };
        Person b = new() { Name = "B", Address = new Address(), Friend = a };
        a.Friend = b;

        var finds = Scan(a);

        Assert.Single(finds, f => ReferenceEquals(f.Key, a) && f.Value.Name == nameof(Person.Name));
        Assert.Single(finds, f => ReferenceEquals(f.Key, b) && f.Value.Name == nameof(Person.Name));
    }

    [Fact]
    public void ScanObject_inherits_type_and_property_marks()
    {
        Derived d = new() { Value = "x" };

        var finds = Scan(d);

        Assert.Single(finds, f => ReferenceEquals(f.Key, d) && f.Value.Name == nameof(Base.Value));
    }

    [Fact]
    public void ScanObject_ignores_indexers()
    {
        var finds = Scan(new WithIndexer());

        Assert.Single(finds, f => f.Value.Name == nameof(WithIndexer.Ok));
    }

    [Fact]
    public void ScanObject_wraps_getter_exceptions()
    {
        Throwing t = new();

        var ex = Assert.Throws<PropertyGetterException>(() => Scan(t));

        Assert.Same(t, ex.Target);
        Assert.Equal(nameof(Throwing.Broken), ex.Property.Name);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    [Fact]
    public void ScanObject_wraps_ref_struct_property_failures()
    {
        SpanHolder h = new();

        var ex = Assert.Throws<PropertyGetterException>(() => Scan(h));

        Assert.Equal(nameof(SpanHolder.Data), ex.Property.Name);
        Assert.IsType<NotSupportedException>(ex.InnerException);
    }
}
