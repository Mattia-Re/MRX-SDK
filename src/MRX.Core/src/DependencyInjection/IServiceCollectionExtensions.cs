using Microsoft.Extensions.DependencyInjection;
using MRX.Core.Common.Errors;
using MRX.Core.Errors;

namespace MRX.Core.DependencyInjection;

/// <summary>
///     Provides extension methods for registering MRX services on an <see cref="IServiceCollection" />.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="CodedErrorsExceptionHandler" />, which turns a <see cref="CodedErrorsException" />
        ///     into a coded errors response. The app must also call <c>app.UseExceptionHandler()</c>.
        /// </summary>
        /// <remarks>
        ///     Handlers run in registration order. This one ignores every other exception, so it works alongside your
        ///     own, but a catch-all handler must be registered after it.
        /// </remarks>
        /// <returns>The same <see cref="IServiceCollection" /> so that calls can be chained.</returns>
        public IServiceCollection AddMrxExceptionHandler()
        {
            services.AddProblemDetails();
            services.AddExceptionHandler<CodedErrorsExceptionHandler>();

            return services;
        }
    }
}