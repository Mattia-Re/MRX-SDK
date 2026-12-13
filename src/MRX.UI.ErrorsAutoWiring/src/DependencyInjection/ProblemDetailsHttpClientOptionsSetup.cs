using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MRX.UI.ErrorsAutoWiring.Abstractions;
using MRX.UI.ErrorsAutoWiring.Http;

namespace MRX.UI.ErrorsAutoWiring.DependencyInjection;

/// <summary>
/// Configures <see cref="ProblemDetailsHttpClientOptions"/> to use the registered <see cref="IErrorMappingFactory"/>
/// implementations.
/// </summary>
/// <param name="errorMappingFactory">The factory used to map coded errors.</param>
/// <param name="identityErrorMappingFactory">The factory used to map identity errors.</param>
public class ProblemDetailsHttpClientOptionsSetup([FromKeyedServices(ErrorsAutoWiringDependencyInjectionConstants.ErrorsMappingFactoryKey)] IErrorMappingFactory errorMappingFactory,
    [FromKeyedServices(ErrorsAutoWiringDependencyInjectionConstants.IdentityErrorsMappingFactoryKey)] IErrorMappingFactory identityErrorMappingFactory)
    : IConfigureOptions<ProblemDetailsHttpClientOptions>
{
    /// <summary>
    /// Sets <see cref="ProblemDetailsHttpClientOptions.ErrorMappingFactory"/> and
    /// <see cref="ProblemDetailsHttpClientOptions.IdentityErrorMappingFactory"/> to the registered factories'
    /// <see cref="IErrorMappingFactory.CreateErrorFieldMap"/> methods.
    /// </summary>
    /// <param name="options">The options instance to configure.</param>
    public void Configure(ProblemDetailsHttpClientOptions options)
    {
        options.ErrorMappingFactory = errorMappingFactory.CreateErrorFieldMap;
        options.IdentityErrorMappingFactory = identityErrorMappingFactory.CreateErrorFieldMap;
    }
}