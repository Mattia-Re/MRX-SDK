using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MRX.Core.Common.ModelBinding;
using MRX.Reflection.Attributes;
using MRX.UI.ErrorsAutoWiring.Abstractions;
using MRX.UI.ErrorsAutoWiring.DependencyInjection;
using MRX.UI.ErrorsAutoWiring.Http;
using MRX.UI.ErrorsAutoWiring.Wiring;

namespace MRX.UI.ErrorsAutoWiring.Tests.Wiring;

[Scanned]
public record SimpleTestUser(
    [property: IdentityCode("DuplicateEmail"), Scanned] string Email
);

[Scanned]
public record ComplexTestUser(
    [property: Scanned] SimpleTestUser SimpleUser,
    [property: IdentityCode("DuplicateEmail"), Scanned] int Age
);

[Scanned]
public record PasswordTestUser(
    [property: IdentityCode("PasswordTooShort"), IdentityCode("PasswordRequiresDigit")] string Password
);

public class IdentityErrorMappingFactoryTests
{
    [Fact]
    public void CreateErrorFieldMap_returns_bound_properties_on_simple_type()
    {
        // Arrange
        ServiceProvider sp = BuildServiceProvider();
        using AsyncServiceScope scope = sp.CreateAsyncScope();
        
        IErrorMappingFactory mappingFactory =
            scope.ServiceProvider.GetRequiredKeyedService<IErrorMappingFactory>(
                ErrorsAutoWiringDependencyInjectionConstants.IdentityErrorsMappingFactoryKey);
        
        SimpleTestUser user = new("duplicate@example.com");
        EditContext editContext = new(new DataBindingSources
        {
            Body = user
        });
        Dictionary<string, CodedError[]> errors = new()
        {
            { "$", [new CodedError("DuplicateEmail", "The email is duplicate.")] }
        };
        
        // Act
        Dictionary<FieldIdentifier, List<CodedError>> map =
            mappingFactory.CreateErrorFieldMap(editContext, errors, disambiguated: false); // Fix disambiguated to false because all identity errors are added under the root key ($) so they are never disambiguated
        
        // Assert
        Assert.Equal(FieldIdentifier.Create(() => user.Email), map.Keys.ElementAtOrDefault(0));
    }

    [Fact]
    public void CreateErrorFieldMap_returns_bound_properties_on_complex_type()
    {
        // Arrange
        ServiceProvider sp = BuildServiceProvider();
        using AsyncServiceScope scope = sp.CreateAsyncScope();
        
        IErrorMappingFactory mappingFactory =
            scope.ServiceProvider.GetRequiredKeyedService<IErrorMappingFactory>(
                ErrorsAutoWiringDependencyInjectionConstants.IdentityErrorsMappingFactoryKey);
        
        ComplexTestUser user = new(new SimpleTestUser("duplicate@example.com"), 18);
        EditContext editContext = new(new DataBindingSources
        {
            Body = user
        });
        Dictionary<string, CodedError[]> errors = new()
        {
            { "$", [new CodedError("DuplicateEmail", "The email is duplicate.")] }
        };
        
        // Act
        Dictionary<FieldIdentifier, List<CodedError>> map =
            mappingFactory.CreateErrorFieldMap(editContext, errors, disambiguated: false);
        
        // Assert
        Assert.Equal(FieldIdentifier.Create(() => user.SimpleUser.Email),
            map.Keys.SingleOrDefault(fi => fi.FieldName == nameof(user.SimpleUser.Email)));
        Assert.Equal(FieldIdentifier.Create(() => user.Age),
            map.Keys.SingleOrDefault(fi => fi.FieldName == nameof(user.Age)));
    }

    [Theory]
    [InlineData("Body")]
    [InlineData("Query")]
    [InlineData("Path")]
    [InlineData("Header")]
    public void CreateErrorFieldMap_maps_claimed_errors_from_every_binding_source(string source)
    {
        SimpleTestUser user = new("duplicate@example.com");
        DataBindingSources sources = new();
        typeof(DataBindingSources).GetProperty(source)!.SetValue(sources, user);

        var map = Map(sources, new CodedError("DuplicateEmail", "The email is duplicate."));

        Assert.Equal(FieldIdentifier.Create(() => user.Email), Assert.Single(map).Key);
    }

    [Fact]
    public void CreateErrorFieldMap_attaches_every_claimed_code_to_the_property()
    {
        PasswordTestUser user = new("abc");
        CodedError tooShort = new("PasswordTooShort", "Too short.");
        CodedError noDigit = new("PasswordRequiresDigit", "No digit.");

        var map = Map(new DataBindingSources { Body = user }, tooShort, noDigit);

        var entry = Assert.Single(map);
        Assert.Equal(FieldIdentifier.Create(() => user.Password), entry.Key);
        Assert.Equal([tooShort, noDigit], entry.Value);
    }

    [Fact]
    public void CreateErrorFieldMap_puts_only_unclaimed_errors_on_RootError()
    {
        SimpleTestUser user = new("duplicate@example.com");
        DataBindingSources sources = new() { Body = user };
        CodedError claimed = new("DuplicateEmail", "The email is duplicate.");
        CodedError unclaimed = new("ConcurrencyFailure", "The user was modified.");

        var map = Map(sources, claimed, unclaimed);

        Assert.Equal(2, map.Count);
        Assert.Equal([claimed], map[FieldIdentifier.Create(() => user.Email)]);
        Assert.Equal([unclaimed], map[FieldIdentifier.Create(() => sources.RootError)]);
    }

    private static Dictionary<FieldIdentifier, List<CodedError>> Map(DataBindingSources sources,
        params CodedError[] errors)
    {
        using ServiceProvider sp = BuildServiceProvider();

        return sp.GetRequiredKeyedService<IErrorMappingFactory>(
                ErrorsAutoWiringDependencyInjectionConstants.IdentityErrorsMappingFactoryKey)
            .CreateErrorFieldMap(new EditContext(sources), new() { { "$", errors } }, disambiguated: false);
    }

    private static ServiceProvider BuildServiceProvider() =>
        new ServiceCollection()
            .AddErrorsAutoWiringServices()
            .BuildServiceProvider();
}