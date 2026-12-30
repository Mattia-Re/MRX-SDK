using System.Text.Json;
using MRX.Core.DependencyInjection;
using MRX.Core.TestHost;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddMrxModelBindingValidation(options =>
{
    options.ModelBindingOptions = bindingOptions =>
    {
        bindingOptions.DefaultNamingPolicy = JsonNamingPolicy.SnakeCaseUpper;
    };
});

builder.Services.AddMrxExceptionHandler();
builder.Services.AddExceptionHandler<TimeoutExceptionHandler>();
builder.Services.AddExceptionHandler<CatchAllExceptionHandler>();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.MapControllers();

app.Run();

public partial class Program
{
}