using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MRX.Core.DependencyInjection;

namespace MRX.Core.Tests.ModelBinding;

public class ModelBindingConfigurationExtensionsTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Uses_the_mrx_response_factory_in_any_registration_order(bool controllersFirst)
    {
        ServiceCollection services = new();
        if (controllersFirst) services.AddControllers();
        services.AddMrxModelBindingValidation();
        if (!controllersFirst) services.AddControllers();

        using ServiceProvider provider = services.BuildServiceProvider();
        ApiBehaviorOptions options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;

        Assert.Equal(typeof(ModelBindingConfigurationExtensions).Assembly,
            options.InvalidModelStateResponseFactory.Method.Module.Assembly);
    }
}