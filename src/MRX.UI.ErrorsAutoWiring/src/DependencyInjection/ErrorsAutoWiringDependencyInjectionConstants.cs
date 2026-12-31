namespace MRX.UI.ErrorsAutoWiring.DependencyInjection;

/// <summary>The keys of the keyed services registered by errors auto-wiring.</summary>
public static class ErrorsAutoWiringDependencyInjectionConstants
{
    /// <summary>The key of the <see cref="Abstractions.IErrorMappingFactory"/> used for coded errors.</summary>
    public const string ErrorsMappingFactoryKey = "MRX.ErrorsMappingFactory";
    /// <summary>The key of the <see cref="Abstractions.IErrorMappingFactory"/> used for root (<c>$</c>) errors.</summary>
    public const string RootErrorsMappingFactoryKey = "MRX.RootErrorsMappingFactory";
}