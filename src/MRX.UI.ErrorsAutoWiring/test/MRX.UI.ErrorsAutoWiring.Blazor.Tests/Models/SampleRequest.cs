using MRX.Reflection.Attributes;
using MRX.UI.ErrorsAutoWiring.Wiring;

namespace MRX.UI.ErrorsAutoWiring.Blazor.Tests.Models;

/// <summary>
///     A plain data model used to exercise nested-object (<c>obj.data</c>) and array-indexer
///     (<c>obj.cars[0].name</c>) JSON path keys against a real <c>EditForm</c>.
/// </summary>
[Scanned]
public class SampleRequest
{
    [Scanned]
    public SampleObj Obj { get; set; } = new();
}

[Scanned]
public class SampleObj
{
    [IdentityCode("DuplicateUserName")]
    public string? Data { get; set; }

    public List<SampleCar> Cars { get; set; } = [new()];
}

public class SampleCar
{
    public string? Name { get; set; }
}